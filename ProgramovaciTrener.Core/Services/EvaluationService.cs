using System.Threading.Tasks;
using ProgramovaciTrener.Models;

namespace ProgramovaciTrener.Services;

public class EvaluationService
{
    private readonly CodeExecutionService _executionService;
    private readonly OutputComparisonService _comparisonService;
    private readonly TaskRepository _repository;

    public EvaluationService(
        CodeExecutionService executionService,
        OutputComparisonService comparisonService,
        TaskRepository repository)
    {
        _executionService = executionService;
        _comparisonService = comparisonService;
        _repository = repository;
    }

    public async Task<VerificationResult> EvaluateAsync(ProgrammingTask task, string sourceCode)
    {
        var solution = await _repository.SaveSolutionAsync(task.Id, sourceCode);
        var testCases = await _repository.GetTestCasesAsync(task.Id);

        var result = new VerificationResult { SolutionId = solution.Id, Total = testCases.Count };

        bool compilationChecked = false;
        int testIndex = 0;

        foreach (var testCase in testCases)
        {
            testIndex++;
            var outcome = await _executionService.CompileAndRunAsync(sourceCode, testCase.InputData, task.Language);

            if (!compilationChecked)
            {
                compilationChecked = true;
                if (!outcome.CompilationSucceeded)
                {
                    result.CompilationSucceeded = false;
                    result.CompilationError = outcome.CompilationError;
                    break;
                }
            }

            bool passed = !outcome.TimedOut && _comparisonService.Compare(outcome.StdOut, testCase.ExpectedOutput);
            if (passed) result.Passed++;

            result.Details.Add(new TestCaseResult
            {
                TestCaseId = testIndex,
                Passed = passed,
                InputData = testCase.IsHidden ? "(skrytý test)" : testCase.InputData.TrimEnd(),
                ActualOutput = outcome.TimedOut ? "(časový limit prekročený)" : outcome.StdOut.TrimEnd(),
                ExpectedOutput = testCase.IsHidden ? "(skrytý test)" : testCase.ExpectedOutput.TrimEnd(),
                ErrorMessage = outcome.TimedOut ? "Program prekročil časový limit 5 s." : null
            });
        }

        await _repository.SaveResultAsync(solution.Id, result.Passed, result.Total, result.CompilationSucceeded, result.CompilationError);
        return result;
    }
}
