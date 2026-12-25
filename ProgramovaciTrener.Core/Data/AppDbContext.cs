using System;
using Microsoft.EntityFrameworkCore;
using ProgramovaciTrener.Models;

namespace ProgramovaciTrener.Data;

public class AppDbContext : DbContext
{
    public DbSet<ProgrammingTask> Tasks => Set<ProgrammingTask>();
    public DbSet<TestCase> TestCases => Set<TestCase>();
    public DbSet<Solution> Solutions => Set<Solution>();
    public DbSet<VerificationResult> Results => Set<VerificationResult>();

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        if (!optionsBuilder.IsConfigured)
        {
            optionsBuilder.UseNpgsql(AppConfig.ConnectionString);
        }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ProgrammingTask>(e =>
        {
            e.ToTable("Tasks");
            e.HasKey(t => t.Id);
            e.Property(t => t.Title).IsRequired().HasMaxLength(200);
            e.Property(t => t.Topic).IsRequired().HasMaxLength(100);
            e.Property(t => t.Language).IsRequired().HasMaxLength(50);
            e.HasMany(t => t.TestCases)
                .WithOne(tc => tc.Task)
                .HasForeignKey(tc => tc.TaskId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasMany(t => t.Solutions)
                .WithOne(s => s.Task)
                .HasForeignKey(s => s.TaskId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<TestCase>(e =>
        {
            e.ToTable("TestCases");
            e.HasKey(tc => tc.Id);
        });

        modelBuilder.Entity<Solution>(e =>
        {
            e.ToTable("Solutions");
            e.HasKey(s => s.Id);
            e.HasOne(s => s.Result)
                .WithOne(r => r.Solution!)
                .HasForeignKey<VerificationResult>(r => r.SolutionId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<VerificationResult>(e =>
        {
            e.ToTable("Results");
            e.HasKey(r => r.Id);
            e.Ignore(r => r.SuccessRate);
            e.Ignore(r => r.Details);
        });
    }
}

public static class AppConfig
{
    public static string ConnectionString
    {
        get
        {
            var env = Environment.GetEnvironmentVariable("PROGTREENER_DB");
            return string.IsNullOrWhiteSpace(env)
                ? "Host=127.0.0.1;Port=5432;Database=programovaci_trener;Username=postgres;Password=katerok"
                : env;
        }
    }
}
