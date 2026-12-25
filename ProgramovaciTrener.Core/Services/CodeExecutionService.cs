using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace ProgramovaciTrener.Services;

/// <summary>Výsledok jedného spustenia programu.</summary>
public record ExecutionOutcome(bool CompilationSucceeded, string? CompilationError, string StdOut, bool TimedOut);

/// <summary>
/// Modul spúšťania: skompiluje (C#, C, C++) alebo interpretuje (Python) kód používateľa
/// a spustí ho ako samostatný proces (Process.Start) s presmerovaním stdin/stdout
/// a ochranou proti prekročeniu časového limitu.
/// </summary>
public class CodeExecutionService
{
    private static readonly TimeSpan DefaultTimeout = TimeSpan.FromSeconds(5);

    public async Task<ExecutionOutcome> CompileAndRunAsync(
        string userCode,
        string stdin,
        string language = "C#",
        CancellationToken ct = default)
    {
        string normalizedLang = (language ?? "C#").Trim().ToUpperInvariant();

        return normalizedLang switch
        {
            "C#" or "CSHARP" => await RunCSharpAsync(userCode, stdin, ct),
            "C" => await RunCOrCppAsync(userCode, stdin, isCpp: false, ct),
            "C++" or "CPP" => await RunCOrCppAsync(userCode, stdin, isCpp: true, ct),
            "PYTHON" or "PY" => await RunPythonAsync(userCode, stdin, ct),
            _ => new ExecutionOutcome(false, $"Nepodporovaný programovací jazyk: {language}", string.Empty, false)
        };
    }

    private async Task<ExecutionOutcome> RunCSharpAsync(string userCode, string stdin, CancellationToken ct)
    {
        string workDir = CreateTempWorkDir();
        try
        {
            await File.WriteAllTextAsync(Path.Combine(workDir, "Program.cs"), userCode, ct);
            await File.WriteAllTextAsync(Path.Combine(workDir, "TempApp.csproj"), ProjectTemplate, ct);

            string outDir = Path.Combine(workDir, "out");
            var buildResult = await RunProcessAsync("dotnet",
                $"build \"{workDir}\" -c Release -o \"{outDir}\" --nologo -v quiet",
                stdin: null, timeout: TimeSpan.FromSeconds(30), ct);

            if (buildResult.StartFailed)
                return new ExecutionOutcome(false, buildResult.StdErr, string.Empty, false);

            if (buildResult.ExitCode != 0)
                return new ExecutionOutcome(false, CleanBuildError(buildResult.StdOut + "\n" + buildResult.StdErr), string.Empty, false);

            string dllPath = Path.Combine(outDir, "TempApp.dll");
            var runResult = await RunProcessAsync("dotnet", $"\"{dllPath}\"", stdin, DefaultTimeout, ct);

            return new ExecutionOutcome(true, null, runResult.StdOut, runResult.TimedOut);
        }
        finally
        {
            TryDeleteDirectory(workDir);
        }
    }

    private async Task<ExecutionOutcome> RunCOrCppAsync(string userCode, string stdin, bool isCpp, CancellationToken ct)
    {
        string workDir = CreateTempWorkDir();
        try
        {
            string sourceFile = Path.Combine(workDir, isCpp ? "solution.cpp" : "solution.c");
            string exeName = RuntimeInformation.IsOSPlatform(OSPlatform.Windows) ? "solution.exe" : "solution";
            string exePath = Path.Combine(workDir, exeName);

            await File.WriteAllTextAsync(sourceFile, userCode, ct);

            string compiler = isCpp ? "g++" : "gcc";
            string stdFlag = isCpp ? "-std=c++17" : "-std=c11";
            var buildResult = await RunProcessAsync(compiler,
                $"\"{sourceFile}\" {stdFlag} -O2 -o \"{exePath}\"",
                stdin: null, timeout: TimeSpan.FromSeconds(20), ct);

            if (buildResult.StartFailed)
            {
                string hint = isCpp
                    ? "Kompilátor g++ nebol nájdený v systémovej ceste PATH."
                    : "Kompilátor gcc nebol nájdený v systémovej ceste PATH.";
                return new ExecutionOutcome(false, hint, string.Empty, false);
            }

            if (buildResult.ExitCode != 0)
            {
                string err = CleanNativeError(buildResult.StdErr + "\n" + buildResult.StdOut, workDir);
                return new ExecutionOutcome(false, err, string.Empty, false);
            }

            var runResult = await RunProcessAsync(exePath, string.Empty, stdin, DefaultTimeout, ct);
            return new ExecutionOutcome(true, null, runResult.StdOut, runResult.TimedOut);
        }
        finally
        {
            TryDeleteDirectory(workDir);
        }
    }

    private async Task<ExecutionOutcome> RunPythonAsync(string userCode, string stdin, CancellationToken ct)
    {
        string workDir = CreateTempWorkDir();
        try
        {
            string scriptPath = Path.Combine(workDir, "solution.py");
            await File.WriteAllTextAsync(scriptPath, userCode, ct);

            var runResult = await RunProcessAsync("python3", $"-B \"{scriptPath}\"", stdin, DefaultTimeout, ct);
            if (runResult.StartFailed)
                runResult = await RunProcessAsync("python", $"-B \"{scriptPath}\"", stdin, DefaultTimeout, ct);

            if (runResult.StartFailed)
                return new ExecutionOutcome(false, "Interpreter Python (python3 / python) nebol nájdený v PATH.", string.Empty, false);

            if (!runResult.TimedOut && runResult.ExitCode != 0)
            {
                string err = CleanNativeError(runResult.StdErr, workDir);
                return new ExecutionOutcome(false, string.IsNullOrWhiteSpace(err) ? "Chyba behu Python skriptu." : err, string.Empty, false);
            }

            return new ExecutionOutcome(true, null, runResult.StdOut, runResult.TimedOut);
        }
        finally
        {
            TryDeleteDirectory(workDir);
        }
    }

    private static string CreateTempWorkDir()
    {
        string workDir = Path.Combine(Path.GetTempPath(), "ProgTrener_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(workDir);
        return workDir;
    }

    private const string ProjectTemplate = """
        <Project Sdk="Microsoft.NET.Sdk">
          <PropertyGroup>
            <OutputType>Exe</OutputType>
            <TargetFramework>net8.0</TargetFramework>
            <Nullable>enable</Nullable>
            <ImplicitUsings>enable</ImplicitUsings>
            <InvariantGlobalization>true</InvariantGlobalization>
          </PropertyGroup>
        </Project>
        """;

    private record ProcessResult(int ExitCode, string StdOut, string StdErr, bool TimedOut, bool StartFailed = false);

    private static async Task<ProcessResult> RunProcessAsync(string fileName, string arguments, string? stdin, TimeSpan timeout, CancellationToken ct)
    {
        using var process = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = fileName,
                Arguments = arguments,
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            }
        };

        var stdOutBuilder = new StringBuilder();
        var stdErrBuilder = new StringBuilder();

        process.OutputDataReceived += (_, e) => { if (e.Data != null) stdOutBuilder.AppendLine(e.Data); };
        process.ErrorDataReceived += (_, e) => { if (e.Data != null) stdErrBuilder.AppendLine(e.Data); };

        try
        {
            process.Start();
        }
        catch (Exception ex)
        {
            return new ProcessResult(-1, string.Empty, $"Nepodarilo sa spustiť '{fileName}': {ex.Message}", TimedOut: false, StartFailed: true);
        }

        process.BeginOutputReadLine();
        process.BeginErrorReadLine();

        try
        {
            if (!string.IsNullOrEmpty(stdin))
                await process.StandardInput.WriteAsync(stdin);
            process.StandardInput.Close();
        }
        catch (IOException) { }

        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeoutCts.CancelAfter(timeout);

        bool timedOut = false;
        try
        {
            await process.WaitForExitAsync(timeoutCts.Token);
        }
        catch (OperationCanceledException)
        {
            timedOut = true;
            try { process.Kill(entireProcessTree: true); } catch { }
        }

        return new ProcessResult(timedOut ? -1 : process.ExitCode, stdOutBuilder.ToString(), stdErrBuilder.ToString(), timedOut);
    }

    private static string CleanBuildError(string raw)
    {
        var lines = raw.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        var relevant = Array.FindAll(lines, l => l.Contains("error", StringComparison.OrdinalIgnoreCase));
        return relevant.Length > 0 ? string.Join('\n', relevant).Trim() : raw.Trim();
    }

    private static string CleanNativeError(string raw, string workDir)
    {
        return raw.Replace(workDir + Path.DirectorySeparatorChar, string.Empty)
                  .Replace(workDir, string.Empty)
                  .Trim();
    }

    private static void TryDeleteDirectory(string path)
    {
        try { Directory.Delete(path, recursive: true); } catch { }
    }
}
