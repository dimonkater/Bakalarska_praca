using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using ProgramovaciTrener.Data;
using ProgramovaciTrener.Models;

namespace ProgramovaciTrener.Services;

public class TaskRepository
{
    private readonly AppDbContext _db;

    public TaskRepository(AppDbContext db) => _db = db;

    public Task<List<string>> GetTopicsAsync(string language) =>
        _db.Tasks.Where(t => t.Language == language)
            .Select(t => t.Topic)
            .Distinct()
            .OrderBy(t => t)
            .ToListAsync();

    public async Task<ProgrammingTask?> GetRandomTaskAsync(string language, string? topic, int? difficulty)
    {
        var query = _db.Tasks.Include(t => t.TestCases).Where(t => t.Language == language);

        if (!string.IsNullOrWhiteSpace(topic))
            query = query.Where(t => t.Topic == topic);

        if (difficulty.HasValue)
            query = query.Where(t => t.Difficulty == difficulty.Value);

        var candidates = await query.ToListAsync();
        if (candidates.Count == 0) return null;

        var random = new Random();
        return candidates[random.Next(candidates.Count)];
    }

    public Task<List<ProgrammingTask>> GetAllTasksAsync(string language) =>
        _db.Tasks.Where(t => t.Language == language).OrderBy(t => t.Difficulty).ToListAsync();

    public Task<List<TestCase>> GetTestCasesAsync(int taskId) =>
        _db.TestCases.Where(tc => tc.TaskId == taskId).ToListAsync();

    public async Task<Solution> SaveSolutionAsync(int taskId, string sourceCode)
    {
        var solution = new Solution
        {
            TaskId = taskId,
            SourceCode = sourceCode,
            SubmittedAt = DateTime.UtcNow
        };
        _db.Solutions.Add(solution);
        try
        {
            await _db.SaveChangesAsync();
        }
        catch
        {
            _db.Entry(solution).State = EntityState.Detached;
            throw;
        }
        return solution;
    }

    public async Task SaveResultAsync(int solutionId, int passed, int total, bool compiled, string? compileError)
    {
        var result = new VerificationResult
        {
            SolutionId = solutionId,
            Passed = passed,
            Total = total,
            CompilationSucceeded = compiled,
            CompilationError = compileError
        };
        _db.Results.Add(result);
        try
        {
            await _db.SaveChangesAsync();
        }
        catch
        {
            _db.Entry(result).State = EntityState.Detached;
            throw;
        }
    }

    public async Task EnsureDatabaseCreatedAsync()
    {
        await _db.Database.EnsureCreatedAsync();
        await DbSeeder.SeedIfEmptyAsync(_db);
    }

    public Task<List<Solution>> GetSolutionsAsync() =>
        _db.Solutions
            .Include(s => s.Task)
            .Include(s => s.Result)
            .OrderByDescending(s => s.SubmittedAt)
            .ToListAsync();

    public Task<List<VerificationResult>> GetResultsAsync() =>
        _db.Results
            .Include(r => r.Solution!)
                .ThenInclude(s => s.Task)
            .OrderByDescending(r => r.Id)
            .ToListAsync();
}
