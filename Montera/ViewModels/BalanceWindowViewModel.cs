using System;
using System.Threading.Tasks;
using System.Windows.Input;
using Avalonia.Controls;
using Avalonia.Threading;
using LiteDB;
using Montera.Data;
using Montera.Models;
using ReactiveUI;

namespace Montera.ViewModels;

public class BalanceWindowViewModel : ReactiveObject
{
    private Window? _window;
    private decimal _amount;
    private string _description;
    private string _errorMessage = string.Empty;
    private readonly LiteDbData _db = new LiteDbData();
    private string _amountString = string.Empty;
    private ObjectId _currentUserId;
    public string AmountString
    {
        get => _amountString;
        set => this.RaiseAndSetIfChanged(ref _amountString, value);
    }

    public string ErrorMessage
    {
        get => _errorMessage;
        set => this.RaiseAndSetIfChanged(ref _errorMessage, value);
    }

    public event Action? BalanceUpdated;
    public decimal Amount
    {
        get => _amount;
        set => this.RaiseAndSetIfChanged(ref _amount, value);
    }

    public string Description
    {
        get => _description;
        set => this.RaiseAndSetIfChanged(ref _description, value);
    }

    public ICommand AddCommand { get; }
    public ICommand SubtractCommand { get; }

    public void SetWindow(Window window)
    {
        _window = window;
    }

    private void CloseWindow()
    {
        _window?.Close();
    }
    
    public BalanceWindowViewModel(ObjectId? userId)
    {
        AddCommand = ReactiveCommand.CreateFromTask(
            async () => await AddToBalanceAsync(),
            this.WhenAnyValue(vm => vm.AmountString, str => 
                decimal.TryParse(str, out var d) && d > 0),
            outputScheduler: RxApp.TaskpoolScheduler
        );
        
        _currentUserId = userId;

        SubtractCommand = ReactiveCommand.CreateFromTask(
            async () => await SubtractFromBalanceAsync(),
            this.WhenAnyValue(vm => vm.AmountString, str => 
                decimal.TryParse(str, out var d) && d > 0),
            outputScheduler: RxApp.TaskpoolScheduler
        );
    }

    

    private async Task AddToBalanceAsync()
{
    if (!decimal.TryParse(AmountString, out var valueToAdd) || valueToAdd <= 0)
    {
        await Dispatcher.UIThread.InvokeAsync(() =>
        {
            ErrorMessage = "Некорректная сумма";
            this.RaisePropertyChanged(nameof(ErrorMessage));
        });
        return;
    }

    var currentBalance = _db.GetCurrentBalance(_currentUserId);
        var newBalance = currentBalance + valueToAdd;
        SaveBalanceToDatabase(newBalance);

        await Dispatcher.UIThread.InvokeAsync(() =>
        {
            Amount = newBalance;
            ErrorMessage = string.Empty;
            this.RaisePropertyChanged(nameof(ErrorMessage));
            this.RaisePropertyChanged(nameof(Amount));
            AddTransactionLog(Description, valueToAdd);
        });
    
        BalanceUpdated?.Invoke();
        CloseWindow();
    }

    private async Task SubtractFromBalanceAsync()
    {
        if (!decimal.TryParse(AmountString, out var valueToSubtract) || valueToSubtract <= 0)
        {
            await Dispatcher.UIThread.InvokeAsync(() =>
            {
                ErrorMessage = "Некорректная сумма";
                this.RaisePropertyChanged(nameof(ErrorMessage));
            });
            return;
        }
    
        var currentBalance = _db.GetCurrentBalance(_currentUserId);
        if (currentBalance < valueToSubtract)
        {
            await Dispatcher.UIThread.InvokeAsync(() =>
            {
                ErrorMessage = "Недостаточно средств для вычитания";
                this.RaisePropertyChanged(nameof(ErrorMessage));
            });
            return;
        }
    
        var newBalance = currentBalance - valueToSubtract;
        SaveBalanceToDatabase(newBalance);
    
        await Dispatcher.UIThread.InvokeAsync(() =>
        {
            Amount = newBalance;
            ErrorMessage = string.Empty;
            this.RaisePropertyChanged(nameof(ErrorMessage));
            this.RaisePropertyChanged(nameof(Amount));
            AddTransactionLog(Description, -1 * valueToSubtract);
        });
    
        BalanceUpdated?.Invoke();
        CloseWindow();
    }

    private void SaveBalanceToDatabase(decimal newBalance)
    {
        _db.UpdateBalance(newBalance, _currentUserId);
    }

    private void AddTransactionLog(string description, decimal amount)
    {
        var type = amount >= 0 ? "Доход" : "Расход";
        
        _db.InsertTransaction(new DataModel.Transaction
        {
            UserId      = _currentUserId,
            Description = description,
            Amount      = Math.Abs(amount),
            Type        = type,
            Category    = "Корректировка баланса",
            Date        = DateTime.Now
        });
    }
}