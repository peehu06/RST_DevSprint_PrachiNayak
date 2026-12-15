using System.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace ExamSphere.Api.Data;

public static class PostgresRowLock
{
    public static Task<bool> LockExaminationAsync(DbContext db, int examId, CancellationToken cancellationToken) =>
        LockRowAsync(db,
            "SELECT \"Id\" FROM \"Examinations\" WHERE \"Id\" = @id FOR UPDATE",
            cancellationToken,
            ("id", examId));

    public static Task<bool> LockQuestionAsync(DbContext db, int questionId, CancellationToken cancellationToken) =>
        LockRowAsync(db,
            "SELECT \"Id\" FROM \"Questions\" WHERE \"Id\" = @id FOR UPDATE",
            cancellationToken,
            ("id", questionId));

    public static Task<bool> LockAttemptAsync(DbContext db, int attemptId, CancellationToken cancellationToken) =>
        LockRowAsync(db,
            "SELECT \"Id\" FROM \"ExamAttempts\" WHERE \"Id\" = @id FOR UPDATE",
            cancellationToken,
            ("id", attemptId));

    public static async Task<int?> LockAttemptForStudentAsync(
        DbContext db, int examId, int studentId, CancellationToken cancellationToken)
    {
        var found = await ExecuteScalarAsync(db,
            "SELECT \"Id\" FROM \"ExamAttempts\" WHERE \"ExaminationId\" = @examId AND \"StudentId\" = @studentId FOR UPDATE",
            cancellationToken,
            ("examId", examId),
            ("studentId", studentId));
        return found is null or DBNull ? null : Convert.ToInt32(found);
    }

    private static async Task<bool> LockRowAsync(
        DbContext db, string commandText, CancellationToken cancellationToken, params (string Name, object Value)[] parameters)
    {
        return await ExecuteScalarAsync(db, commandText, cancellationToken, parameters) is not null and not DBNull;
    }

    private static async Task<object?> ExecuteScalarAsync(
        DbContext db, string commandText, CancellationToken cancellationToken, params (string Name, object Value)[] parameters)
    {
        var transaction = db.Database.CurrentTransaction
            ?? throw new InvalidOperationException("Acquire PostgreSQL row locks inside a database transaction.");
        await using var command = db.Database.GetDbConnection().CreateCommand();
        command.Transaction = transaction.GetDbTransaction();
        command.CommandText = commandText;
        foreach (var (name, value) in parameters)
        {
            var parameter = command.CreateParameter();
            parameter.ParameterName = name;
            parameter.DbType = DbType.Int32;
            parameter.Value = value;
            command.Parameters.Add(parameter);
        }

        return await command.ExecuteScalarAsync(cancellationToken);
    }
}
