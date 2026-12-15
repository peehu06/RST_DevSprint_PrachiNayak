using ExamSphere.Api.DTOs;
using ExamSphere.Api.Models;
using ExamSphere.Api.Services;
using Microsoft.AspNetCore.Identity;

namespace ExamSphere.Api.Tests;

public sealed class McqQuestionRulesTests
{
    [Fact]
    public void AcceptsExactlyFourDistinctOptionsWithOneCorrectAnswer()
    {
        McqQuestionRules.Validate(ValidQuestion());
    }

    [Theory]
    [InlineData(3)]
    [InlineData(5)]
    public void RejectsOptionCountsOtherThanFour(int count)
    {
        var options = ValidOptions();
        if (count > options.Count) options.Add(Option("Epsilon", false));
        var request = ValidQuestion(options.Take(count).ToList());

        var exception = Assert.Throws<DomainException>(() => McqQuestionRules.Validate(request));
        Assert.Equal(400, exception.StatusCode);
    }

    [Fact]
    public void RejectsNoCorrectOption()
    {
        var request = ValidQuestion(
        [
            Option("Alpha", false), Option("Beta", false), Option("Gamma", false), Option("Delta", false)
        ]);

        Assert.Throws<DomainException>(() => McqQuestionRules.Validate(request));
    }

    [Fact]
    public void RejectsMoreThanOneCorrectOption()
    {
        var request = ValidQuestion(
        [
            Option("Alpha", true), Option("Beta", true), Option("Gamma", false), Option("Delta", false)
        ]);

        Assert.Throws<DomainException>(() => McqQuestionRules.Validate(request));
    }

    [Fact]
    public void RejectsDuplicateOptionTextIgnoringCase()
    {
        var request = ValidQuestion(
        [
            Option("Alpha", true), Option(" ALPHA ", false), Option("Gamma", false), Option("Delta", false)
        ]);

        Assert.Throws<DomainException>(() => McqQuestionRules.Validate(request));
    }

    private static QuestionRequest ValidQuestion(List<QuestionOptionRequest>? options = null) => new()
    {
        SubjectId = 1,
        Text = "Which option is correct?",
        Marks = 2,
        Difficulty = Difficulty.Easy,
        Options = options ?? ValidOptions()
    };

    private static List<QuestionOptionRequest> ValidOptions() =>
    [
        Option("Alpha", true), Option("Beta", false), Option("Gamma", false), Option("Delta", false)
    ];

    private static QuestionOptionRequest Option(string text, bool isCorrect) => new() { Text = text, IsCorrect = isCorrect };
}

public sealed class PasswordHashingTests
{
    [Fact]
    public void PasswordHasherVerifiesOnlyTheOriginalPassword()
    {
        var user = new User { Email = "student@example.test" };
        var hasher = new PasswordHasher<User>();
        const string password = "local-only-test-password";

        var hash = hasher.HashPassword(user, password);

        Assert.NotEqual(password, hash);
        Assert.Equal(PasswordVerificationResult.Success, hasher.VerifyHashedPassword(user, hash, password));
        Assert.Equal(PasswordVerificationResult.Failed, hasher.VerifyHashedPassword(user, hash, "wrong-password"));
    }
}
