using ExamSphere.Api.DTOs;

namespace ExamSphere.Api.Services;

public static class McqQuestionRules
{
    public static void Validate(QuestionRequest request)
    {
        if (request.SubjectId <= 0) throw DomainException.BadRequest("A subject is required.");
        if (string.IsNullOrWhiteSpace(request.Text)) throw DomainException.BadRequest("Question text is required.");
        if (request.Marks <= 0) throw DomainException.BadRequest("Marks must be greater than zero.");
        if (!Enum.IsDefined(request.Difficulty)) throw DomainException.BadRequest("Difficulty is not valid.");
        if (request.Options is null || request.Options.Count != 4 || request.Options.Any(option => option is null))
        {
            throw DomainException.BadRequest("Each MCQ must contain exactly four options.");
        }

        if (request.Options.Count(option => option.IsCorrect) != 1)
        {
            throw DomainException.BadRequest("Each MCQ must have exactly one correct option.");
        }

        var texts = request.Options.Select(option => option.Text?.Trim() ?? string.Empty).ToList();
        if (texts.Any(string.IsNullOrWhiteSpace)) throw DomainException.BadRequest("Option text is required.");
        if (texts.Distinct(StringComparer.OrdinalIgnoreCase).Count() != 4)
        {
            throw DomainException.BadRequest("Option text must be unique within a question.");
        }
    }
}
