using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using ExamSphere.Api.DTOs;
using OpenCvSharp;

namespace ExamSphere.Api.IntegrationTests;

[Collection("PostgreSQL integration")]
public sealed class PostgresWebcamMonitoringTests
{
    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task WebcamIsDisabledByDefaultAndBrowserActivityCannotForgeDetection()
    {
        await using var fixture = await PostgresApiTestFixture.CreateAsync();
        using var student = await fixture.LoginAsync(fixture.Scenario.StudentOneEmail);
        var attemptId = await fixture.StartAttemptAsync(student);

        var availability = await student.GetFromJsonAsync<WebcamAvailability>("/api/webcam-monitoring", CancellationToken);
        Assert.False(Assert.IsType<WebcamAvailability>(availability).Enabled);
        using var disconnected = await student.PostAsync($"/api/attempts/{attemptId}/webcam/disconnected", null, CancellationToken);
        Assert.Equal(HttpStatusCode.NotFound, disconnected.StatusCode);
        using var forged = await student.PostAsJsonAsync($"/api/attempts/{attemptId}/activity", new
        {
            eventType = "WebcamMultipleFaces",
            warningShown = false
        }, CancellationToken);
        Assert.Equal(HttpStatusCode.BadRequest, forged.StatusCode);
        Assert.Equal(0, await fixture.Factory.CountForAttemptAsync("ExamActivityLogs", attemptId));
    }

    [Fact]
    public async Task RealYuNetFramesPersistOnlyStateChangesForTheExaminer()
    {
        await using var fixture = await PostgresApiTestFixture.CreateAsync(enableWebcamMonitoring: true);
        using var student = await fixture.LoginAsync(fixture.Scenario.StudentOneEmail);
        using var otherStudent = await fixture.LoginAsync(fixture.Scenario.StudentTwoEmail);
        using var examiner = await fixture.LoginAsync(fixture.Scenario.ExaminerOneEmail);
        var attemptId = await fixture.StartAttemptAsync(student);
        var path = $"/api/attempts/{attemptId}/webcam";

        var availability = await student.GetFromJsonAsync<WebcamAvailability>("/api/webcam-monitoring", CancellationToken);
        Assert.True(Assert.IsType<WebcamAvailability>(availability).Enabled);
        using var invalidFrame = Jpeg([1, 2, 3]);
        using var malformed = await student.PostAsync($"{path}/frame", invalidFrame, CancellationToken);
        Assert.Equal(HttpStatusCode.BadRequest, malformed.StatusCode);
        using var oversizedFrame = Jpeg(new byte[96 * 1024 + 1]);
        using var oversized = await student.PostAsync($"{path}/frame", oversizedFrame, CancellationToken);
        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, oversized.StatusCode);
        using var anotherStudentsFrame = Jpeg([1, 2, 3]);
        using var forbidden = await otherStudent.PostAsync($"{path}/frame", anotherStudentsFrame, CancellationToken);
        Assert.Equal(HttpStatusCode.NotFound, forbidden.StatusCode);
        using var wrongRole = await examiner.PostAsync($"{path}/disconnected", null, CancellationToken);
        Assert.Equal(HttpStatusCode.Forbidden, wrongRole.StatusCode);

        await AssertDetectionAsync(student, path, 0, "WebcamNoFace");
        await AssertDetectionAsync(student, path, 0, "WebcamNoFace");
        await AssertDetectionAsync(student, path, 1, "WebcamFacePresent");
        await AssertDetectionAsync(student, path, 2, "WebcamMultipleFaces");

        using var disconnected = await student.PostAsync($"{path}/disconnected", null, CancellationToken);
        Assert.Equal(HttpStatusCode.NoContent, disconnected.StatusCode);
        using var duplicate = await student.PostAsync($"{path}/disconnected", null, CancellationToken);
        Assert.Equal(HttpStatusCode.NoContent, duplicate.StatusCode);
        await AssertDetectionAsync(student, path, 1, "WebcamFacePresent");

        var activity = await examiner.GetFromJsonAsync<ActivityLogResponse[]>(
            $"/api/exams/{fixture.Scenario.ExamOneId}/activity", CancellationToken);
        Assert.NotNull(activity);
        Assert.Equal(
            ["WebcamFacePresent", "WebcamDisconnected", "WebcamMultipleFaces", "WebcamFacePresent", "WebcamNoFace"],
            activity.OrderByDescending(row => row.Id).Select(row => row.EventType));
        Assert.All(activity, row => Assert.Equal(attemptId, row.AttemptId));

        using var submitted = await student.PostAsJsonAsync($"/api/attempts/{attemptId}/submit", new { }, CancellationToken);
        submitted.EnsureSuccessStatusCode();
        using var closed = await student.PostAsync($"{path}/disconnected", null, CancellationToken);
        Assert.Equal(HttpStatusCode.Conflict, closed.StatusCode);
        Assert.Equal(5, await fixture.Factory.CountForAttemptAsync("ExamActivityLogs", attemptId));
    }

    private static async Task AssertDetectionAsync(HttpClient client, string path, int expected, string state)
    {
        using var frame = new Mat(240, 320, MatType.CV_8UC3, Scalar.Black);
        if (expected > 0)
        {
            using var portrait = Cv2.ImRead(Path.Combine(AppContext.BaseDirectory, "Fixtures", "astronaut.png"));
            using var crop = new Mat(portrait, new Rect(138, 28, 180, 200));
            using var resized = new Mat();
            Cv2.Resize(crop, resized, new Size(120, 133));
            for (var index = 0; index < expected; index++)
            {
                using var region = new Mat(frame, new Rect(20 + index * 160, 45, resized.Width, resized.Height));
                resized.CopyTo(region);
            }
        }

        using var body = Jpeg(frame.ImEncode(".jpg"));
        using var response = await client.PostAsync($"{path}/frame", body, CancellationToken);
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync(CancellationToken));
        Assert.Equal(new WebcamDetection(state, expected), await response.Content.ReadFromJsonAsync<WebcamDetection>(CancellationToken));
    }

    private static ByteArrayContent Jpeg(byte[] bytes)
    {
        var body = new ByteArrayContent(bytes);
        body.Headers.ContentType = new MediaTypeHeaderValue("image/jpeg");
        return body;
    }

    public sealed record WebcamAvailability(bool Enabled);
    public sealed record WebcamDetection(string State, int FaceCount);
}
