using System;
using System.ComponentModel;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using ProgramovaciTrener.Models;
using ProgramovaciTrener.ViewModels;

namespace ProgramovaciTrener.Avalonia;

public partial class MainWindow : Window
{
    private MainViewModel? _vm;
    private bool _isDrawerOpen;
    private string? _modalCode;

    public MainWindow()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;

        if (this.FindControl<Canvas>("ProgressTrack") is { } track)
            track.SizeChanged += (_, _) => UpdateProgressBar();
    }

    private void OnDataContextChanged(object? sender, EventArgs e)
    {
        if (_vm != null)
            _vm.PropertyChanged -= OnViewModelPropertyChanged;

        _vm = DataContext as MainViewModel;
        if (_vm != null)
            _vm.PropertyChanged += OnViewModelPropertyChanged;

        UpdateProgressBar();
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(MainViewModel.SuccessRatePercent)
            or nameof(MainViewModel.TestResults)
            or nameof(MainViewModel.IsTestsExpanded))
        {
            UpdateProgressBar();
        }
    }

    private void UpdateProgressBar()
    {
        global::Avalonia.Threading.Dispatcher.UIThread.Post(() =>
        {
            var track = this.FindControl<Canvas>("ProgressTrack");
            var fill = this.FindControl<Border>("ProgressFill");
            if (track == null || fill == null || _vm == null) return;

            var totalWidth = track.Bounds.Width;
            if (totalWidth <= 0) return;

            fill.Width = totalWidth * Math.Clamp(_vm.SuccessRatePercent / 100.0, 0.0, 1.0);
        });
    }

    private void SetDrawerOpen(bool open)
    {
        _isDrawerOpen = open;
        var overlay = this.FindControl<Grid>("DrawerOverlay");
        var panel = this.FindControl<Border>("DrawerPanel");
        if (overlay == null || panel == null) return;

        if (open)
        {
            overlay.IsVisible = true;
            if (panel.RenderTransform is TranslateTransform t) t.X = 0;
        }
        else
        {
            if (panel.RenderTransform is TranslateTransform t) t.X = -300;
            overlay.IsVisible = false;
        }
    }

    private void OnToggleBurgerMenuClick(object? sender, RoutedEventArgs e) => SetDrawerOpen(!_isDrawerOpen);
    private void OnDrawerBackdropPressed(object? sender, global::Avalonia.Input.PointerPressedEventArgs e) => SetDrawerOpen(false);

    private void OnMenuTasksClick(object? sender, RoutedEventArgs e)
    {
        _vm?.NavigateCommand.Execute("Tasks");
        SetDrawerOpen(false);
    }

    private void OnMenuSolutionsResultsClick(object? sender, RoutedEventArgs e)
    {
        _vm?.NavigateCommand.Execute("Solutions");
        SetDrawerOpen(false);
    }

    private void OnMenuSettingsClick(object? sender, RoutedEventArgs e)
    {
        _vm?.NavigateCommand.Execute("Settings");
        SetDrawerOpen(false);
    }

    private string BuildTestSummary(Solution solution)
    {
        if (solution.Result is { Total: > 0 } res)
            return $"{res.Passed} / {res.Total} testov ({res.SuccessRate:F0}%)";

        var match = _vm?.HistoryResults.FirstOrDefault(r => r.SolutionId == solution.Id)
                    ?? _vm?.HistoryResults.FirstOrDefault(r => r.Solution?.TaskId == solution.TaskId);
        return match is { Total: > 0 }
            ? $"{match.Passed} / {match.Total} testov ({match.SuccessRate:F0}%)"
            : "Výsledok testov nedostupný";
    }

    private void OnInspectSolutionClick(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button { DataContext: Solution solution }) return;

        var lang = solution.Task?.Language ?? "";
        _modalCode = solution.SourceCode;

        if (this.FindControl<TextBlock>("ModalTitle") is { } tTitle)
            tTitle.Text = string.IsNullOrEmpty(lang) ? solution.TaskTitle : $"{solution.TaskTitle} ({lang})";
        if (this.FindControl<TextBlock>("ModalSummary") is { } tSummary)
            tSummary.Text = BuildTestSummary(solution);
        if (this.FindControl<TextBlock>("ModalTaskDescription") is { } tDesc)
            tDesc.Text = !string.IsNullOrWhiteSpace(solution.Task?.Description)
                ? solution.Task!.Description
                : _vm?.TaskDescriptionText ?? "Popis zadania nie je uložený pri riešení.";
        if (this.FindControl<TextBlock>("ModalCodeText") is { } tCode)
            tCode.Text = solution.SourceCode;

        if (this.FindControl<Grid>("SolutionModalOverlay") is { } overlay)
            overlay.IsVisible = true;
    }

    private void CloseModal()
    {
        if (this.FindControl<Grid>("SolutionModalOverlay") is { } overlay)
            overlay.IsVisible = false;
    }

    private void OnCloseModalClick(object? sender, RoutedEventArgs e) => CloseModal();

    private void OnModalBackdropPressed(object? sender, global::Avalonia.Input.PointerPressedEventArgs e) => CloseModal();

    private void OnModalLoadToEditorClick(object? sender, RoutedEventArgs e)
    {
        if (_vm != null && _modalCode != null)
        {
            _vm.UserCode = _modalCode;
            _vm.NavigateCommand.Execute("Tasks");
        }
        CloseModal();
    }
}
