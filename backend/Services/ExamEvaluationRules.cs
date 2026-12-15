namespace ExamSphere.Api.Services;

public sealed record ExamScoringQuestion(decimal Marks, int? CorrectOptionId, int? SelectedOptionId);

public sealed record ExamScore(
    decimal TotalMarks,
    decimal ObtainedMarks,
    decimal Percentage,
    int CorrectAnswers,
    int IncorrectAnswers,
    int UnansweredQuestions,
    bool IsPassed);

public static class ExamEvaluationRules
{
    public static void EnsureOptionBelongsToQuestion(int questionId, int optionQuestionId)
    {
        if (questionId != optionQuestionId)
        {
            throw DomainException.BadRequest("The selected option does not belong to this examination question.");
        }
    }

    public static ExamScore Calculate(IEnumerable<ExamScoringQuestion> questions, decimal passingMarks)
    {
        var items = questions.ToList();
        if (items.Count == 0) throw DomainException.Conflict("An examination with no questions cannot be scored.");
        if (items.Any(item => item.CorrectOptionId is null || item.Marks <= 0))
        {
            throw DomainException.Conflict("Every scored question must have marks and exactly one correct option.");
        }

        var totalMarks = items.Sum(item => item.Marks);
        if (totalMarks <= 0 || totalMarks > 999999.99m || passingMarks < 0 || passingMarks > totalMarks)
        {
            throw DomainException.Conflict("Examination marks are outside the supported scoring range.");
        }

        var correct = 0;
        var incorrect = 0;
        var unanswered = 0;
        var obtained = 0m;
        foreach (var item in items)
        {
            if (item.SelectedOptionId == item.CorrectOptionId)
            {
                correct++;
                obtained += item.Marks;
            }
            else if (item.SelectedOptionId is null)
            {
                unanswered++;
            }
            else
            {
                incorrect++;
            }
        }

        var percentage = decimal.Round(obtained / totalMarks * 100m, 2, MidpointRounding.AwayFromZero);
        return new ExamScore(
            totalMarks,
            obtained,
            percentage,
            correct,
            incorrect,
            unanswered,
            obtained >= passingMarks);
    }
}
