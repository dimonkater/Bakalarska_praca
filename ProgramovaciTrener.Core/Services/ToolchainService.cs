using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;

namespace ProgramovaciTrener.Services;

public class ToolchainService
{
    public async Task<bool> IsAvailableAsync(string language, CancellationToken ct = default)
    {
        return (language ?? "C#").Trim().ToUpperInvariant() switch
        {
            "C#" or "CSHARP" => await CommandExistsAsync("dotnet", "--version", ct),
            "C" => await CommandExistsAsync("gcc", "--version", ct),
            "C++" or "CPP" => await CommandExistsAsync("g++", "--version", ct),
            "PYTHON" or "PY" => await CommandExistsAsync("python3", "--version", ct)
                             || await CommandExistsAsync("python", "--version", ct),
            _ => false
        };
    }

    public async Task<(bool Ok, string Message)> EnsureInstalledAsync(
        string language,
        IProgress<string>? progress = null,
        CancellationToken ct = default)
    {
        if (await IsAvailableAsync(language, ct))
            return (true, $"Kompilátor pre {language} bol nájdený.");

        string normalized = (language ?? "C#").Trim().ToUpperInvariant();
        progress?.Report($"Sťahujem a inštalujem {language}...");

        bool ok = false;
        if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
        {
            if (!await CommandExistsAsync("brew", "--version", ct))
                return (false, "Homebrew sa nenašiel. Nainštalujte brew alebo kompilátor ručne.");

            ok = normalized switch
            {
                "C#" or "CSHARP" => await RunInstallAsync("brew", "install --cask dotnet-sdk", ct),
                "C" or "C++" or "CPP" => await RunInstallAsync("brew", "install gcc", ct),
                "PYTHON" or "PY" => await RunInstallAsync("brew", "install python", ct),
                _ => false
            };
        }
        else if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
        {
            ok = normalized switch
            {
                "C#" or "CSHARP" => await RunInstallAsync("sh", "-c \"sudo apt-get update && sudo apt-get install -y dotnet-sdk-8.0\"", ct),
                "C" or "C++" or "CPP" => await RunInstallAsync("sh", "-c \"sudo apt-get update && sudo apt-get install -y build-essential\"", ct),
                "PYTHON" or "PY" => await RunInstallAsync("sh", "-c \"sudo apt-get update && sudo apt-get install -y python3\"", ct),
                _ => false
            };
        }
        else if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            ok = normalized switch
            {
                "C#" or "CSHARP" => await RunInstallAsync("winget", "install -e --id Microsoft.DotNet.SDK.8 --silent", ct),
                "C" or "C++" or "CPP" => await RunInstallAsync("winget", "install -e --id BrechtSanders.WinLibs.POSIX.UCRT --silent", ct),
                "PYTHON" or "PY" => await RunInstallAsync("winget", "install -e --id Python.Python.3.12 --silent", ct),
                _ => false
            };
        }

        if (ok && await IsAvailableAsync(language, ct))
            return (true, $"Kompilátor pre {language} je nainštalovaný.");

        return (false, $"Nepodarilo sa automaticky nainštalovať {language}.");
    }

    private static async Task<bool> CommandExistsAsync(string fileName, string args, CancellationToken ct)
    {
        try
        {
            using var p = Process.Start(new ProcessStartInfo
            {
                FileName = fileName,
                Arguments = args,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            });
            if (p == null) return false;
            await p.WaitForExitAsync(ct);
            return p.ExitCode == 0;
        }
        catch
        {
            return false;
        }
    }

    private static async Task<bool> RunInstallAsync(string fileName, string args, CancellationToken ct)
    {
        try
        {
            using var p = Process.Start(new ProcessStartInfo
            {
                FileName = fileName,
                Arguments = args,
                UseShellExecute = false,
                CreateNoWindow = true
            });
            if (p == null) return false;
            await p.WaitForExitAsync(ct);
            return p.ExitCode == 0;
        }
        catch
        {
            return false;
        }
    }
}
