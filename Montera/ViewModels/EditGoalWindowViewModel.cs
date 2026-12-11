using System;
using Avalonia.Controls;
using LiteDB;
using Montera.Data;
using Montera.Models;

namespace Montera.ViewModels;

public class EditGoalWindowViewModel(LiteDbData db, DataModel.Goal goal, Action? updateGoalsList, ObjectId currentUser) : ViewModelBase
{
    private Window? _window;
    private string _name = goal.Name;
    private string _amount = string.Empty;

    public void SetWindow(Window window)
    {
        _window = window;
    }

    public string Name
    {
        get => _name;
        set
        {
            if (SetProperty(ref _name, value))
                NotifyAmountCommands();
        }
    }

    public string Amount
    {
        get => _amount;
        set
        {
            if (SetProperty(ref _amount, value))
                NotifyAmountCommands();
        }
    }

    public bool CanAdd => TryGetAmount(out var amount)
                          && (goal.Balance <= 0 || amount <= decimal.MaxValue - goal.Balance);
    public bool CanSubtract => TryGetAmount(out var amount) && amount <= goal.Balance;

    private bool TryGetAmount(out decimal amount) =>
        decimal.TryParse(Amount, out amount)
        && !string.IsNullOrWhiteSpace(Name)
        && (amount > 0 || (amount == 0 && Name != goal.Name));

    private void NotifyAmountCommands()
    {
        OnPropertyChanged(nameof(CanAdd));
        OnPropertyChanged(nameof(CanSubtract));
    }

    public void DeleteGoal()
    {
        db.DeleteGoal(goal.Id);
        db.InsertTransaction(new DataModel.Transaction
        {
            UserId = currentUser,
            Date = DateTime.Now,
            Category = goal.Name,
            Type = "Цель",
            Description = "Цель удалена"
        });

        updateGoalsList?.Invoke();
        _window?.Close();
    }

    public void SumUpChanges()
    {
        if (CanAdd && TryGetAmount(out var amount))
            SaveChanges(amount);
    }

    public void SubtractChanges()
    {
        if (CanSubtract && TryGetAmount(out var amount))
            SaveChanges(-amount);
    }

    private void SaveChanges(decimal amount)
    {
        goal.Balance += amount;
        goal.Name = Name;
        db.UpdateGoal(goal);
        db.InsertTransaction(new DataModel.Transaction
        {
            UserId = currentUser,
            Date = DateTime.Now,
            Amount = amount,
            Category = goal.Name,
            Type = "Цель",
            Description = "Цель обновлена"
        });

        updateGoalsList?.Invoke();
        _window?.Close();
    }
}
