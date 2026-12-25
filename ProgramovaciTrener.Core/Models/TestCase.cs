namespace ProgramovaciTrener.Models;

/// <summary>
/// Jeden testovací prípad (vstup/výstup) patriaci k úlohe (tabuľka "TestCases").
/// </summary>
public class TestCase
{
    public int Id { get; set; }
    public int TaskId { get; set; }
    public ProgrammingTask? Task { get; set; }

    public string InputData { get; set; } = string.Empty;   // posiela sa na stdin
    public string ExpectedOutput { get; set; } = string.Empty; // porovnáva sa so stdout

    /// <summary>Ak true, test sa nezobrazuje používateľovi vopred (skrytý test).</summary>
    public bool IsHidden { get; set; }
}
