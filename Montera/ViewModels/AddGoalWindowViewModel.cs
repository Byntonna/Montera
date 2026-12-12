using System;
using Avalonia.Controls;
using Montera.Data;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using LiteDB;
using Montera.Models;

namespace Montera.ViewModels;

public class AddGoalWindowViewModel(LiteDbData db, Action updateChart, ObjectId? currentUserId)
{
    private Window? _window;

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    private bool _errorMessage;
    public bool ErrorMessage
    {
        get => _errorMessage;
        set
        {
            if (_errorMessage == value) return;
            _errorMessage = value;
            OnPropertyChanged();
        }
    }

    public void SetWindow(Window window)
    {
        _window = window;
    }

    public void SaveOnClick(string goalName, string goalAmount)
    {
        ErrorMessage = false; 
        
        if (string.IsNullOrWhiteSpace(goalName) || string.IsNullOrWhiteSpace(goalAmount))
        {
            ErrorMessage = true;
            Debug.WriteLine(ErrorMessage);
            return;
        }
        
        if (!decimal.TryParse(goalAmount, out var amount) || amount <= 0)
        {
            ErrorMessage = true;
            return;
        }
        
        var goal = new DataModel.Goal
        {
            UserId = currentUserId,
            Name = goalName,
            Amount = amount,
            Balance = 0,
            IconDestination = "avares://Montera/Assets/goal_icon.png",
        };
        db.InsertGoal(goal);

        updateChart();
        _window?.Close();
    }

}