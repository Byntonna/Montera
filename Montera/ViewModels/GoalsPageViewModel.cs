using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows.Input;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using CommunityToolkit.Mvvm.Input;
using LiteDB;
using Montera.Data;
using Montera.Models;
using Montera.Views;

namespace Montera.ViewModels;

public class GoalsPageViewModel : ViewModelBase
{
    private readonly LiteDbData _db;
    private bool _isNothingToShow;
    private ObjectId? CurrentUserId { get; set; }

    public bool IsNothingToShow
    {
        get => _isNothingToShow;
        set
        {
            _isNothingToShow = value;
            OnPropertyChanged();
        }
    }
    
    public ICommand EditGoalCommand => new RelayCommand<DataModel.Goal>(ExecuteEditGoal);

    public GoalsPageViewModel(LiteDbData db)
    {
        _db = db;
        CurrentUserId = AppSettingsManager.ResolveCurrentUser(db)?.Id;
        UpdateGoalsList();
    }

    private ObservableCollection<DataModel.Goal> _goals;
    public ObservableCollection<DataModel.Goal> Goals
    {
        get => _goals;
        set
        {
            _goals = value;
            OnPropertyChanged();
        }
    }
    
    public void AddGoal()
    {
        if (CurrentUserId is null) return;

        var goalWindow = new AddGoalWindow();
        var viewModel = new AddGoalWindowViewModel(_db, UpdateGoalsList, CurrentUserId);

        viewModel.SetWindow(goalWindow);
        goalWindow.DataContext = viewModel;

        goalWindow.ShowDialog(
            (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop 
                ? desktop.MainWindow 
                : null)!
        );
    }

    private void UpdateGoalsList()
    {
        Goals = new ObservableCollection<DataModel.Goal>(_db.GetAllGoals()
            .Where(g => CurrentUserId is not null && g.UserId == CurrentUserId));
        IsNothingToShow = Goals.Count == 0;
        
        OnPropertyChanged(nameof(DataModel.Goal.IsGoalReached));
    }
    
    private void ExecuteEditGoal(DataModel.Goal? goal)
    {
        if (goal == null) return;
        
        var goalWindow = new EditGoalWindow();
        var viewModel = new EditGoalWindowViewModel(_db, goal, UpdateGoalsList, CurrentUserId ?? ObjectId.Empty);
    
        viewModel.SetWindow(goalWindow);
        goalWindow.DataContext = viewModel;

        goalWindow.ShowDialog(
            (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop 
                ? desktop.MainWindow 
                : null)!
        );
    }
}
