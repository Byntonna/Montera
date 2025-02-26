using System;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Windows.Input;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Data.Converters;
using Avalonia.Media;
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
        LoadCurrentUserId();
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
    
    private void LoadCurrentUserId()
    {
        var settings = AppSettingsManager.LoadSettings();
        ObjectId? userId = null;
        try
        {
            userId = new ObjectId(settings.SelectedUserId);
        }
        catch { /* ignored */ }

        CurrentUserId = userId ?? _db.GetAllUsers().FirstOrDefault()?.Id; 
    }

    public void AddGoal()
    {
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
            .Where(g => g.UserId == CurrentUserId ));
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


public class GoalReachedToTextConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return (bool)value! ? "Цель достигнута" : "Осталось";
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}

public class GoalReachedToColorConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return (bool)value! ? Brushes.PaleGreen : Brushes.White;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}

public class BorderGoalReachedToColorConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return (bool)value! ? Brushes.PaleGreen : Brushes.MediumPurple;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}

public class GoalReachedToGradientConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var lightGreen = Color.Parse("#90EE90");
        var darkGreen = Color.Parse("#71BE59");
        var lightPurple = Color.Parse("#977DE9");
        var darkPurple = Color.Parse("#7159BE");
        if ((bool)value!)
        {
            return new LinearGradientBrush
            {
                GradientStops =
                [
                    new GradientStop { Color = lightGreen, Offset = 0.0 },
                    new GradientStop { Color = darkGreen, Offset = 1.0 }
                ]
            };
        }
        return new LinearGradientBrush
            {
                GradientStops =
                [
                    new GradientStop { Color = lightPurple, Offset = 0.0 },
                    new GradientStop { Color = darkPurple, Offset = 1.0 }
                ]
            };
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}