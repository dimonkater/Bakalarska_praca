using System;

namespace ProgramovaciTrener.Models;

public class Solution
{
    public int Id { get; set; }
    public int TaskId { get; set; }
    public ProgrammingTask? Task { get; set; }

    public string SourceCode { get; set; } = string.Empty;
    public DateTime SubmittedAt { get; set; } = DateTime.UtcNow;
    public DateTime SubmittedAtLocal => SubmittedAt.ToLocalTime();

    public VerificationResult? Result { get; set; }

    public string TaskTitle =>
        !string.IsNullOrWhiteSpace(Task?.Title) ? Task!.Title : $"Úloha #{TaskId}";

    public string TaskDescription =>
        Task?.Description ?? "Popis zadania nie je dostupný.";

    public int PassedCount => Result?.Passed ?? 0;
    public int TotalCount => Result?.Total ?? 0;

    public string ResultSummary =>
        Result is null || Result.Total <= 0
            ? "Testy: —"
            : $"{Result.Passed} / {Result.Total} testov ({Result.SuccessRate:F0}%)";
}
