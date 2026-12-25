using System;

namespace ProgramovaciTrener.Services;

/// <summary>
/// Modul overovania: porovnáva reálny výstup programu (stdout) s očakávaným výstupom.
/// Ignoruje rozdiely v koncových bielych znakoch a type konca riadku, aby drobné
/// formátovacie odlišnosti neboli vyhodnotené ako chyba.
/// </summary>
public class OutputComparisonService
{
    public bool Compare(string actual, string expected)
    {
        return Normalize(actual) == Normalize(expected);
    }

    private static string Normalize(string text)
    {
        return text
            .Replace("\r\n", "\n")
            .Trim()
            .Split('\n', StringSplitOptions.None)
            is var lines
            ? string.Join('\n', Array.ConvertAll(lines, l => l.TrimEnd()))
            : text;
    }
}
