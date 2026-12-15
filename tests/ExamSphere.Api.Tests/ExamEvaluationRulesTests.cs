using ExamSphere.Api.DTOs;
using ExamSphere.Api.Services;

namespace ExamSphere.Api.Tests;

public sealed class ExamEvaluationRulesTests
{
    [Fact]
    public void EvaluatesCorrectIncorrectAndUnansweredWithZeroUnansweredMarks()
    {
        var result = ExamEvaluationRules.Calculate(
        [
            new ExamScoringQuestion(2m, CorrectOptionId: 10, SelectedOptionId: 10),
            new ExamScoringQuestion(1m, CorrectOptionId: 20, SelectedOptionId: 21),
            new ExamScoringQuestion(3m, CorrectOptionId: 30, SelectedOptionId: null)
        ],
        passingMarks: 2.5m);

        Assert.Equal(6m, result.TotalMarks);
        Assert.Equal(2m, result.ObtainedMarks);
        Assert.Equal(33.33m, result.Percentage);
        Assert.Equal(1, result.CorrectAnswers);
        Assert.Equal(1, result.IncorrectAnswers);
        Assert.Equal(1, result.UnansweredQuestions);
        Assert.False(result.IsPassed);
    }

    [Fact]
    public void PassesAtTheConfiguredPassingMark()
    {
        var result = ExamEvaluationRules.Calculate(
        [
            new ExamScoringQuestion(2m, CorrectOptionId: 10, SelectedOptionId: 10),
            new ExamScoringQuestion(1m, CorrectOptionId: 20, SelectedOptionId: 21)
        ],
        passingMarks: 2m);

        Assert.True(result.IsPassed);
    }

    [Fact]
    public void RejectsAnOptionBelongingToAnotherQuestion()
    {
        var exception = Assert.Throws<DomainException>(() =>
            ExamEvaluationRules.EnsureOptionBelongsToQuestion(questionId: 10, optionQuestionId: 11));

        Assert.Equal(400, exception.StatusCode);
    }

    [Fact]
    public void StudentOptionDtoDoesNotExposeCorrectAnswerMetadata()
    {
        var propertyNames = typeof(StudentOptionResponse).GetProperties().Select(property => property.Name);

        Assert.DoesNotContain(propertyNames, name => name.Contains("Correct", StringComparison.OrdinalIgnoreCase));
    }
}
