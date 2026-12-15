using ExamSphere.Api.Services;

namespace ExamSphere.Api.Tests;

public sealed class DemoSeedDataTests
{
    [Fact]
    public void DemoQuestionBankContainsTenValidFourOptionQuestions()
    {
        Assert.Equal(10, DemoSeedData.Questions.Count);

        foreach (var question in DemoSeedData.Questions)
        {
            Assert.False(string.IsNullOrWhiteSpace(question.Text));
            Assert.Equal(4, question.Options.Count);
            Assert.Equal(4, question.Options.Select(option => option.Text).Distinct(StringComparer.OrdinalIgnoreCase).Count());
            Assert.Single(question.Options, option => option.IsCorrect);
        }
    }
}
