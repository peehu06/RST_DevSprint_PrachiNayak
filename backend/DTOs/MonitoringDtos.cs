using System.ComponentModel.DataAnnotations;
using ExamSphere.Api.Models;

namespace ExamSphere.Api.DTOs;

public sealed class ActivityRequest
{
    [EnumDataType(typeof(BrowserActivityType))]
    public BrowserActivityType EventType { get; init; }

    public bool WarningShown { get; init; }
}

public sealed record ActivityLogResponse(
    int Id,
    int ExamId,
    int AttemptId,
    int StudentId,
    string StudentFullName,
    string EventType,
    DateTime ReceivedAtUtc,
    bool WarningShown);
