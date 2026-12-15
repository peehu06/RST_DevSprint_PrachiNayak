using ExamSphere.Api.Models;

namespace ExamSphere.Api.Services;

public sealed record DemoOptionSeed(string Text, bool IsCorrect);

public sealed record DemoQuestionSeed(
    string Text,
    Difficulty Difficulty,
    IReadOnlyList<DemoOptionSeed> Options);

public static class DemoSeedData
{
    public static IReadOnlyList<DemoQuestionSeed> Questions { get; } =
    [
        new("Which number is the identity element for addition?", Difficulty.Easy,
        [new("0", true), new("1", false), new("-1", false), new("10", false)]),
        new("What is 3 multiplied by 3?", Difficulty.Easy,
        [new("6", false), new("9", true), new("12", false), new("18", false)]),
        new("Solve 2x + 3 = 11. What is x?", Difficulty.Easy,
        [new("3", false), new("4", true), new("5", false), new("7", false)]),
        new("What is the positive square root of 81?", Difficulty.Easy,
        [new("7", false), new("8", false), new("9", true), new("11", false)]),
        new("What is 5 squared?", Difficulty.Easy,
        [new("10", false), new("15", false), new("20", false), new("25", true)]),
        new("What is 7/14 in simplest form?", Difficulty.Medium,
        [new("1/2", true), new("1/7", false), new("2/7", false), new("7/2", false)]),
        new("What is 25% of 80?", Difficulty.Medium,
        [new("15", false), new("20", true), new("25", false), new("40", false)]),
        new("A square has side length 4. What is its perimeter?", Difficulty.Easy,
        [new("8", false), new("12", false), new("16", true), new("20", false)]),
        new("What is 3/4 + 1/4?", Difficulty.Medium,
        [new("1", true), new("1/2", false), new("3/4", false), new("5/4", false)]),
        new("What is 2 raised to the power of 3?", Difficulty.Easy,
        [new("6", false), new("8", true), new("9", false), new("12", false)])
    ];
}
