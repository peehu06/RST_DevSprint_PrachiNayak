using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using ExamSphere.Api.BackgroundServices;
using ExamSphere.Api.Data;
using ExamSphere.Api.Interfaces;
using ExamSphere.Api.Middleware;
using ExamSphere.Api.Models;
using ExamSphere.Api.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);
LocalEnvironmentConfiguration.Load(builder.Configuration, builder.Environment.ContentRootPath);

builder.Services.AddControllers()
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()))
    .ConfigureApiBehaviorOptions(options =>
    {
        options.InvalidModelStateResponseFactory = context =>
        {
            var problem = new ValidationProblemDetails(context.ModelState)
            {
                Type = "about:blank",
                Title = "Request validation failed",
                Status = StatusCodes.Status400BadRequest,
                Instance = context.HttpContext.Request.Path
            };
            problem.Extensions["traceId"] = context.HttpContext.TraceIdentifier;
            return new BadRequestObjectResult(problem);
        };
    });
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Description = "Paste the access token returned by /api/auth/login."
    });
    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", document)] = []
    });
});
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ApiExceptionHandler>();

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? string.Empty;
builder.Services.AddDbContext<ApplicationDbContext>(options => options.UseNpgsql(connectionString));
builder.Services.AddSingleton<TimeProvider>(TimeProvider.System);
builder.Services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();
builder.Services.AddScoped<JwtTokenService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<ISubjectService, SubjectService>();
builder.Services.AddScoped<IQuestionService, QuestionService>();
builder.Services.AddScoped<IExamService, ExamService>();
builder.Services.AddScoped<IExamAttemptService, ExamAttemptService>();
builder.Services.AddScoped<IResultService, ResultService>();
builder.Services.AddScoped<MonitoringService>();
builder.Services.AddScoped<IMonitoringService>(services => services.GetRequiredService<MonitoringService>());
builder.Services.AddSingleton<YuNetFaceDetector>();
builder.Services.AddScoped<IDashboardService, DashboardService>();
builder.Services.AddScoped<DemoDataSeeder>();
builder.Services.AddHostedService<AttemptFinalizationWorker>();

var signingKey = builder.Configuration["Jwt:SigningKey"];
if (string.IsNullOrWhiteSpace(signingKey) && builder.Environment.IsDevelopment())
{
    signingKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
    builder.Configuration["Jwt:SigningKey"] = signingKey;
}

if (string.IsNullOrWhiteSpace(signingKey) || Encoding.UTF8.GetByteCount(signingKey) < 32)
{
    throw new InvalidOperationException("Configure Jwt:SigningKey with at least 32 characters before starting the API.");
}

var issuer = builder.Configuration["Jwt:Issuer"] ?? "ExamSphere";
var audience = builder.Configuration["Jwt:Audience"] ?? "ExamSphereClient";
var signingKeyBytes = Encoding.UTF8.GetBytes(signingKey);
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = true;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = issuer,
            ValidateAudience = true,
            ValidAudience = audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(signingKeyBytes),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30),
            NameClaimType = ClaimTypes.Name,
            RoleClaimType = ClaimTypes.Role
        };
        options.Events = new JwtBearerEvents
        {
            OnChallenge = async context =>
            {
                context.HandleResponse();
                if (!context.Response.HasStarted)
                {
                    await ProblemDetailsResponse.WriteAsync(
                        context.HttpContext,
                        StatusCodes.Status401Unauthorized,
                        "Authentication required",
                        "A valid bearer token is required.",
                        context.HttpContext.RequestAborted);
                }
            },
            OnForbidden = async context =>
            {
                if (!context.Response.HasStarted)
                {
                    await ProblemDetailsResponse.WriteAsync(
                        context.HttpContext,
                        StatusCodes.Status403Forbidden,
                        "Access denied",
                        "The authenticated account does not have permission for this operation.",
                        context.HttpContext.RequestAborted);
                }
            },
            OnTokenValidated = async context =>
            {
                var idValue = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
                if (!int.TryParse(idValue, out var userId))
                {
                    context.Fail("Invalid account claim.");
                    return;
                }

                var db = context.HttpContext.RequestServices.GetRequiredService<ApplicationDbContext>();
                var roleClaim = context.Principal?.FindFirstValue(ClaimTypes.Role);
                if (!Enum.TryParse<UserRole>(roleClaim, out var role))
                {
                    context.Fail("Invalid role claim.");
                    return;
                }

                var isActive = await db.Users.AsNoTracking()
                    .AnyAsync(user => user.Id == userId && user.IsActive && user.Role == role,
                        context.HttpContext.RequestAborted);
                if (!isActive) context.Fail("Account is inactive or its role has changed.");
            }
        };
    });
builder.Services.AddAuthorization();

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = (context, cancellationToken) =>
    {
        context.HttpContext.Response.Headers["Retry-After"] = "60";
        return new ValueTask(ProblemDetailsResponse.WriteAsync(
            context.HttpContext,
            StatusCodes.Status429TooManyRequests,
            "Too many requests",
            "Wait before retrying this operation.",
            cancellationToken));
    };
    options.AddPolicy("login", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 5,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0,
            AutoReplenishment = true
        }));
    options.AddPolicy("webcam", context => RateLimitPartition.GetFixedWindowLimiter(
        context.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "anonymous",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 20,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0,
            AutoReplenishment = true
        }));
    options.AddPolicy("monitoring", context =>
    {
        var userId = context.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "anonymous";
        var attemptId = context.Request.RouteValues["attemptId"]?.ToString() ?? "unknown";
        return RateLimitPartition.GetFixedWindowLimiter(
            $"{userId}:{attemptId}",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 60,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            });
    });
});

builder.Services.AddCors(options =>
{
    var origins = builder.Configuration.GetSection("AllowedOrigins").Get<string[]>()
        ?? ["http://localhost:5173"];
    options.AddPolicy("Frontend", policy => policy.WithOrigins(origins).AllowAnyHeader().AllowAnyMethod());
});

builder.Services.AddDataProtection()
    .PersistKeysToFileSystem(new DirectoryInfo(Path.Combine(
        builder.Environment.ContentRootPath,
        ".local",
        "data-protection-keys")))
    .SetApplicationName("ExamSphere");

var app = builder.Build();

if (builder.Configuration.GetValue<bool>("Seed:Enabled"))
{
    if (!app.Environment.IsDevelopment())
    {
        throw new InvalidOperationException("Seed:Enabled can only be used in the Development environment.");
    }

    await using var seedScope = app.Services.CreateAsyncScope();
    await seedScope.ServiceProvider.GetRequiredService<DemoDataSeeder>().SeedAsync();
}

app.UseExceptionHandler();
app.UseCors("Frontend");
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseRouting();
app.UseAuthentication();
app.UseRateLimiter();
app.UseAuthorization();

app.MapGet("/api/health", (IConfiguration configuration) => Results.Ok(new
{
    service = "ExamSphere API",
    status = "ok",
    databaseConfigured = !string.IsNullOrWhiteSpace(configuration.GetConnectionString("DefaultConnection"))
})).AllowAnonymous();

app.MapGet("/api/health/ready", async (
    ApplicationDbContext db,
    ILogger<Program> logger,
    CancellationToken cancellationToken) =>
{
    try
    {
        await db.Database.SqlQueryRaw<int>("SELECT 1 AS \"Value\"")
            .SingleAsync(cancellationToken);
        return Results.Ok(new { service = "ExamSphere API", status = "ready", database = "ready" });
    }
    catch (Exception exception) when (exception is not OperationCanceledException)
    {
        logger.LogWarning(exception, "PostgreSQL readiness check failed.");
        return Results.Problem(
            statusCode: StatusCodes.Status503ServiceUnavailable,
            title: "Service not ready",
            detail: "The PostgreSQL database is unavailable.");
    }
}).AllowAnonymous();

app.MapControllers();
app.MapFallback("/api/{*path}", (HttpContext context) =>
    ProblemDetailsResponse.WriteAsync(
        context,
        StatusCodes.Status404NotFound,
        "Resource not found",
        "No API route matches this path.",
        context.RequestAborted));
app.Run();

public partial class Program { }
