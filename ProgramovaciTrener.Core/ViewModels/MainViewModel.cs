using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using ProgramovaciTrener.Data;
using ProgramovaciTrener.Models;
using ProgramovaciTrener.Services;

namespace ProgramovaciTrener.ViewModels;

public enum AppPage
{
    Tasks,
    Solutions,
    Results,
    Settings
}

public class MainViewModel : INotifyPropertyChanged
{
    private readonly TaskRepository _repository;
    private readonly ToolchainService _toolchain;
    private readonly EvaluationService _evaluationService;
    private readonly RelayCommand _verifyCommand;

    public MainViewModel()
    {
        var db = new AppDbContext();
        _repository = new TaskRepository(db);
        _toolchain = new ToolchainService();
        _evaluationService = new EvaluationService(new CodeExecutionService(), new OutputComparisonService(), _repository);

        LoadTaskCommand = new RelayCommand(LoadRandomTaskAsync);
        _verifyCommand = new RelayCommand(VerifySolutionAsync, () => CurrentTask != null && !string.IsNullOrWhiteSpace(UserCode) && !IsBusy);
        VerifyCommand = _verifyCommand;
        NavigateCommand = new RelayCommand<string>(NavigateTo);
        RefreshHistoryCommand = new RelayCommand(RefreshHistoryAsync);
        ToggleTestsCommand = new RelayCommand(() => IsTestsExpanded = !IsTestsExpanded, () => HasResults);

        Difficulties = new ObservableCollection<string> { "Ľahká", "Stredná", "Ťažká" };
        Topics = new ObservableCollection<string> { "Všetky", "Polia", "Reťazce", "Cykly" };
        Languages = new ObservableCollection<string> { "C#", "C", "C++", "Python" };

        SelectedDifficulty = "Ľahká";
        SelectedTopic = "Všetky";
        SelectedLanguage = "C#";

        CurrentPage = AppPage.Tasks;
    }

    public async Task InitializeAsync(CancellationToken ct = default)
    {
        IsBusy = true;
        StatusText = "Kontrolujem databázu a nástroje...";
        string dbMsg;
        try
        {
            await _repository.EnsureDatabaseCreatedAsync();
            dbMsg = "PostgreSQL pripojený.";
        }
        catch (Exception ex)
        {
            dbMsg = $"DB nedostupná: {ex.GetBaseException().Message}";
        }

        try
        {
            var progress = new Progress<string>(msg => StatusText = msg);
            var (_, toolMsg) = await _toolchain.EnsureInstalledAsync(SelectedLanguage, progress, ct);
            StatusText = $"{dbMsg} {toolMsg}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private AppPage _currentPage = AppPage.Tasks;
    public AppPage CurrentPage
    {
        get => _currentPage;
        set
        {
            if (_currentPage == value) return;
            _currentPage = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(IsTasksPage));
            OnPropertyChanged(nameof(IsSolutionsPage));
            OnPropertyChanged(nameof(IsResultsPage));
            OnPropertyChanged(nameof(IsSettingsPage));
            OnPropertyChanged(nameof(Breadcrumb));
            if (value is AppPage.Solutions or AppPage.Results)
                _ = RefreshHistoryAsync();
        }
    }

    public bool IsTasksPage => CurrentPage == AppPage.Tasks;
    public bool IsSolutionsPage => CurrentPage == AppPage.Solutions;
    public bool IsResultsPage => CurrentPage == AppPage.Results;
    public bool IsSettingsPage => CurrentPage == AppPage.Settings;

    public ICommand NavigateCommand { get; }
    public ICommand RefreshHistoryCommand { get; }
    public ICommand ToggleTestsCommand { get; }

    private void NavigateTo(string? page)
    {
        CurrentPage = page switch
        {
            "Tasks" => AppPage.Tasks,
            "Solutions" => AppPage.Solutions,
            "Results" => AppPage.Results,
            "Settings" => AppPage.Settings,
            _ => AppPage.Tasks
        };
    }

    private ObservableCollection<Solution> _solutions = new();
    public ObservableCollection<Solution> Solutions
    {
        get => _solutions;
        set { _solutions = value; OnPropertyChanged(); OnPropertyChanged(nameof(HasSolutions)); }
    }
    public bool HasSolutions => Solutions.Count > 0;

    private ObservableCollection<VerificationResult> _historyResults = new();
    public ObservableCollection<VerificationResult> HistoryResults
    {
        get => _historyResults;
        set
        {
            _historyResults = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(HasHistoryResults));
            OnPropertyChanged(nameof(TotalSolutionsCount));
            OnPropertyChanged(nameof(TotalPassedCount));
            OnPropertyChanged(nameof(AverageSuccessRateText));
        }
    }
    public bool HasHistoryResults => HistoryResults.Count > 0;
    private readonly SemaphoreSlim _historyLock = new(1, 1);
    public int TotalSolutionsCount => HistoryResults.Count;
    public int TotalPassedCount => HistoryResults.Count(r => r.Passed == r.Total && r.Total > 0);
    public string AverageSuccessRateText =>
        HistoryResults.Count == 0 ? "—" : $"{HistoryResults.Average(r => r.SuccessRate):F0}%";

    private async Task RefreshHistoryAsync()
    {
        await _historyLock.WaitAsync();
        try
        {
            await _repository.EnsureDatabaseCreatedAsync();
            var solutions = await _repository.GetSolutionsAsync();
            var results = await _repository.GetResultsAsync();

            Solutions = new ObservableCollection<Solution>(solutions);
            HistoryResults = new ObservableCollection<VerificationResult>(results);
        }
        catch (Exception ex)
        {
            StatusText = $"Chyba načítania histórie: {ex.GetBaseException().Message}";
        }
        finally
        {
            _historyLock.Release();
        }
    }

    public ObservableCollection<string> Languages { get; }
    public ObservableCollection<string> Topics { get; }
    public ObservableCollection<string> Difficulties { get; }

    private string _selectedLanguage = "C#";
    public string SelectedLanguage
    {
        get => _selectedLanguage;
        set
        {
            if (_selectedLanguage == value) return;
            _selectedLanguage = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(ActiveLanguage));
            OnPropertyChanged(nameof(EditorHeaderFileText));
            OnPropertyChanged(nameof(EditorStatusRightText));

            if (CurrentTask == null)
                UserCode = GetDefaultTemplate(value);

            _ = EnsureLanguageToolchainAsync(value);
        }
    }

    private async Task EnsureLanguageToolchainAsync(string language)
    {
        var progress = new Progress<string>(msg => StatusText = msg);
        var (_, msg) = await _toolchain.EnsureInstalledAsync(language, progress);
        StatusText = msg;
    }

    public string ActiveLanguage => CurrentTask?.Language ?? SelectedLanguage;

    public string EditorHeaderFileText => ActiveLanguage switch
    {
        "C" => "$ nano solution.c",
        "C++" => "$ nano solution.cpp",
        "Python" => "$ nano solution.py",
        _ => "$ nano Program.cs"
    };

    public string EditorStatusRightText => $"{ActiveLanguage} | UTF-8 | LF";

    private static string GetDefaultTemplate(string language) => language switch
    {
        "C" => "#include <stdio.h>\n\nint main(void) {\n    \n    return 0;\n}\n",
        "C++" => "#include <iostream>\nusing namespace std;\n\nint main() {\n    \n    return 0;\n}\n",
        "Python" => "# Napíšte svoje riešenie v jazyku Python\n",
        _ => "using System;\n\nclass Program\n{\n    static void Main()\n    {\n        \n    }\n}\n"
    };

    private string _selectedTopic = "Všetky";
    public string SelectedTopic { get => _selectedTopic; set { _selectedTopic = value; OnPropertyChanged(); } }

    private string _selectedDifficulty = "Ľahká";
    public string SelectedDifficulty { get => _selectedDifficulty; set { _selectedDifficulty = value; OnPropertyChanged(); } }

    private int DifficultyToInt() => SelectedDifficulty switch
    {
        "Ľahká" => 1,
        "Stredná" => 2,
        "Ťažká" => 3,
        _ => 1
    };

    private ProgrammingTask? _currentTask;
    public ProgrammingTask? CurrentTask
    {
        get => _currentTask;
        private set
        {
            _currentTask = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(TaskTitle));
            OnPropertyChanged(nameof(TaskDescriptionText));
            OnPropertyChanged(nameof(TaskTopic));
            OnPropertyChanged(nameof(TaskDifficultyLabel));
            OnPropertyChanged(nameof(TaskIdLabel));
            OnPropertyChanged(nameof(ExampleInput));
            OnPropertyChanged(nameof(ExampleOutput));
            OnPropertyChanged(nameof(HasTask));
            OnPropertyChanged(nameof(Breadcrumb));
            OnPropertyChanged(nameof(ActiveLanguage));
            OnPropertyChanged(nameof(EditorHeaderFileText));
            OnPropertyChanged(nameof(EditorStatusRightText));
            _verifyCommand.RaiseCanExecuteChanged();
        }
    }

    public bool HasTask => CurrentTask != null;
    public string TaskTitle => CurrentTask?.Title ?? "Vyberte úlohu";
    public string TaskDescriptionText => CurrentTask?.Description ?? "Kliknite na „Nová úloha“ pre načítanie zadania.";
    public string TaskTopic => CurrentTask?.Topic ?? "—";
    public string TaskDifficultyLabel => CurrentTask == null ? "—" : CurrentTask.Difficulty switch
    {
        1 => "ĽAHKÁ",
        2 => "STREDNÁ",
        3 => "ŤAŽKÁ",
        _ => "—"
    };
    public string TaskIdLabel => CurrentTask == null ? "" : $"Úloha #{CurrentTask.Id} ({CurrentTask.Language})";
    public string Breadcrumb => CurrentPage switch
    {
        AppPage.Tasks => CurrentTask == null
            ? "Zadania"
            : $"Zadania / {CurrentTask.Language} / {CurrentTask.Topic} / {CurrentTask.Title}",
        AppPage.Solutions => "Moje riešenia",
        AppPage.Results => "Výsledky",
        AppPage.Settings => "Nastavenia",
        _ => "CodeTrainer"
    };

    public string ExampleInput
    {
        get
        {
            var tc = CurrentTask?.TestCases.FirstOrDefault(t => !t.IsHidden);
            return tc?.InputData.TrimEnd() ?? "";
        }
    }

    public string ExampleOutput
    {
        get
        {
            var tc = CurrentTask?.TestCases.FirstOrDefault(t => !t.IsHidden);
            return tc?.ExpectedOutput.TrimEnd() ?? "";
        }
    }

    private string _userCode = GetDefaultTemplate("C#");
    public string UserCode { get => _userCode; set { _userCode = value; OnPropertyChanged(); _verifyCommand.RaiseCanExecuteChanged(); } }

    private string _statusText = "Systém pripravený";
    public string StatusText { get => _statusText; set { _statusText = value; OnPropertyChanged(); } }

    private bool _isTestsExpanded;
    public bool IsTestsExpanded
    {
        get => _isTestsExpanded;
        set
        {
            if (_isTestsExpanded == value) return;
            _isTestsExpanded = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(IsTaskCardVisible));
            OnPropertyChanged(nameof(ToggleTestsButtonText));
        }
    }

    public bool IsTaskCardVisible => !IsTestsExpanded;
    public string ToggleTestsButtonText => IsTestsExpanded ? "[ ← Zadanie ]" : "[ Testy ▾ ]";

    private ObservableCollection<TestCaseResult> _testResults = new();
    public ObservableCollection<TestCaseResult> TestResults
    {
        get => _testResults;
        set
        {
            _testResults = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(PassedCount));
            OnPropertyChanged(nameof(TotalCount));
            OnPropertyChanged(nameof(SuccessRateText));
            OnPropertyChanged(nameof(SuccessRatePercent));
            OnPropertyChanged(nameof(ResultTitle));
            OnPropertyChanged(nameof(TestCountLabel));
            OnPropertyChanged(nameof(HasResults));
            if (ToggleTestsCommand is RelayCommand rc) rc.RaiseCanExecuteChanged();
            if (!HasResults) IsTestsExpanded = false;
        }
    }

    public bool HasResults => TestResults.Count > 0;
    public int PassedCount => TestResults.Count(t => t.Passed);
    public int TotalCount => TestResults.Count;
    public string SuccessRateText => TotalCount == 0 ? "—" : $"{(int)Math.Round(100.0 * PassedCount / TotalCount)}%";
    public double SuccessRatePercent => TotalCount == 0 ? 0 : 100.0 * PassedCount / TotalCount;

    public string ResultTitle => TotalCount == 0
        ? "Zatiaľ neoverené"
        : PassedCount == TotalCount
            ? "Riešenie je správne"
            : PassedCount == 0
                ? "Riešenie je nesprávne"
                : "Čiastočne správne";

    public string TestCountLabel => TotalCount == 0 ? "0 / 0" : $"{PassedCount} / {TotalCount}";

    private bool _isBusy;
    public bool IsBusy { get => _isBusy; set { _isBusy = value; OnPropertyChanged(); _verifyCommand.RaiseCanExecuteChanged(); } }

    public string ConnectionStringDisplay => AppConfig.ConnectionString;
    public string AppVersion => "1.2.0";
    public string PlatformInfo => $"{Environment.OSVersion} · .NET {Environment.Version}";

    public ICommand LoadTaskCommand { get; }
    public ICommand VerifyCommand { get; }

    private async Task LoadRandomTaskAsync()
    {
        IsBusy = true;
        StatusText = "Načítavam úlohu...";
        try
        {
            await _repository.EnsureDatabaseCreatedAsync();

            string? topic = SelectedTopic == "Všetky" ? null : SelectedTopic;
            var task = await _repository.GetRandomTaskAsync(SelectedLanguage, topic, DifficultyToInt());
            if (task == null)
            {
                StatusText = $"Pre jazyk {SelectedLanguage} a zvolené filtre sa nenašla žiadna úloha.";
                return;
            }

            CurrentTask = task;
            UserCode = string.IsNullOrWhiteSpace(task.StarterCode) ? GetDefaultTemplate(task.Language) : task.StarterCode;
            TestResults = new ObservableCollection<TestCaseResult>();
            IsTestsExpanded = false;
            StatusText = $"Úloha ({task.Language}) načítaná.";
            CurrentPage = AppPage.Tasks;
        }
        catch (Exception ex)
        {
            StatusText = $"Chyba pri načítaní úlohy: {ex.GetBaseException().Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task VerifySolutionAsync()
    {
        if (CurrentTask == null) return;

        IsBusy = true;
        try
        {
            await _repository.EnsureDatabaseCreatedAsync();

            var progress = new Progress<string>(msg => StatusText = msg);
            var (toolOk, toolMsg) = await _toolchain.EnsureInstalledAsync(CurrentTask.Language, progress);
            if (!toolOk) { StatusText = toolMsg; return; }

            StatusText = $"Kompilujem a spúšťam riešenie ({CurrentTask.Language})...";
            var result = await _evaluationService.EvaluateAsync(CurrentTask, UserCode);

            if (!result.CompilationSucceeded)
            {
                StatusText = $"Chyba kompilácie / spustenia: {result.CompilationError}";
                TestResults = new ObservableCollection<TestCaseResult>();
                IsTestsExpanded = false;
                return;
            }

            TestResults = new ObservableCollection<TestCaseResult>(result.Details);
            IsTestsExpanded = true;
            StatusText = result.Passed == result.Total
                ? $"Všetky testy prešli ({result.SuccessRate}%)."
                : result.Passed == 0
                    ? "Žiadny test neprešiel."
                    : $"Čiastočne správne: {result.Passed}/{result.Total} testov ({result.SuccessRate}%).";
        }
        catch (Exception ex)
        {
            StatusText = $"Chyba pri overení: {ex.GetBaseException().Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
