using System.Collections.Generic;

namespace ProgramovaciTrener.Models;

/// <summary>
/// Šablóna programovacej úlohy (tabuľka "Tasks").
/// </summary>
public class ProgrammingTask
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Topic { get; set; } = string.Empty;      // napr. "Polia", "Reťazce", ...
    public int Difficulty { get; set; }                    // 1 = ľahká, 2 = stredná, 3 = ťažká
    public string Language { get; set; } = "C#";
    public string StarterCode { get; set; } = string.Empty; // predvyplnená šablóna kódu v editore

    public List<TestCase> TestCases { get; set; } = new();
    public List<Solution> Solutions { get; set; } = new();
}
