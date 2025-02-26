using System;
using System.Globalization;
using Avalonia.Controls;
using LiteDB;
using Montera.Data;
using Montera.Models;

namespace Montera.ViewModels;

public class EditGoalWindowViewModel(LiteDbData db, DataModel.Goal goal, Action? updateGoalsList, ObjectId currentUser) : ViewModelBase
{
    private Window _window;
    private string _name = goal.Name;
    private decimal _balance = goal.Balance;
    private ObjectId _currentUser = currentUser;

    public void SetWindow(Window window)
    {
        _window = window;
    }
    
    public string Name
    {
        get => _name;
        set => SetProperty(ref _name, value);
    }

    public string Balance
    {
        get => _balance.ToString(CultureInfo.InvariantCulture);
        set
        {
            if (decimal.TryParse(value, out var parsedBalance))
            {
                SetProperty(ref _balance, parsedBalance);
            }
            else if (string.IsNullOrWhiteSpace(value))
            {
                SetProperty(ref _balance, 0);
            }
        }
    }

    
    public void DeleteGoal()
    {
        db.DeleteGoal(goal.Id);
        db.UpdateGoal(goal);
        db.InsertTransaction(new DataModel.Transaction
        {
            UserId = _currentUser,
            Date = DateTime.Now,
            Category = goal.Name,
            Type = "Цель",
            Description = "Цель удалена"
        });
        
        updateGoalsList?.Invoke();
        _window.Close();
    }

    public void SumUpChanges()
    {
        goal.Balance += _balance;
        goal.Name = _name;
        db.UpdateGoal(goal);
        updateGoalsList?.Invoke();
        db.InsertTransaction(new DataModel.Transaction
        {
            UserId = _currentUser,
            Date = DateTime.Now,
            Amount = _balance,
            Category = goal.Name,
            Type = "Цель",
            Description = "Цель обновлена"
        });
        
        _window.Close();
        
    }

    public void SubtractChanges()
    {
        goal.Balance -= _balance;
        goal.Name = _name;
        db.UpdateGoal(goal);
        updateGoalsList?.Invoke();
        db.InsertTransaction(new DataModel.Transaction
        {
            UserId = _currentUser,
            Date = DateTime.Now,
            Amount = -1 * _balance,
            Category = goal.Name,
            Type = "Цель",
            Description = "Цель обновлена"
        });
        
        _window.Close();
    }
}
