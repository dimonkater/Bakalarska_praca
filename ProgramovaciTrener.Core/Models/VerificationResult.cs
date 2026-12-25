using System.Collections.Generic;

namespace ProgramovaciTrener.Models;

/// <summary>
/// Výsledok overenia riešenia (tabuľka "Results").
/// </summary>
public class VerificationResult
{
    public int Id { get; set; }
    public int SolutionId { get; set; }
    public Solution? Solution { get; set; }

    public int Passed { get; set; }
    public int Total { get; set; }

    /// <summary>Percento úspešnosti (0-100), počítané z Passed/Total.</summary>
    public double SuccessRate => Total == 0 ? 0 : System.Math.Round(100.0 * Passed / Total, 1);

    public bool CompilationSucceeded { get; set; } = true;
    public string? CompilationError { get; set; }

    /// <summary>Detail jednotlivých testov (nepersistuje sa priamo, slúži pre UI).</summary>
    public List<TestCaseResult> Details { get; set; } = new();
}

/// <summary>Výsledok jedného konkrétneho testu — používa sa len v UI, neukladá sa do DB samostatne.</summary>
public class TestCaseResult
{
    public int TestCaseId { get; set; }
    public bool Passed { get; set; }
    public string InputData { get; set; } = string.Empty;
    public string ActualOutput { get; set; } = string.Empty;
    public string ExpectedOutput { get; set; } = string.Empty;
    public string? ErrorMessage { get; set; }

    public string StatusLabel => Passed ? "PREŠLO" : "NEPREŠLO";
    public string StatusColor => Passed ? "#5CE68A" : "#FF6B6B";
    public string CardBorderColor => Passed ? "#183826" : "#5A2222";
}
