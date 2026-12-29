namespace ElkortihYassine_MVC.Entities;

public class QuizAttemptAnswer
{
    public int Id { get; set; }

    public int QuizAttemptId { get; set; }

    public int AnswerId { get; set; }

    public QuizAttempt Attempt { get; set; } = null!;
    public Answer Answer { get; set; } = null!;
}
