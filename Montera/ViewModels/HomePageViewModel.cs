using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using LiteDB;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using Montera.Data;
using Montera.Models;
using Montera.Views;
using SkiaSharp;


namespace Montera.ViewModels;

public class HomePageViewModel : ViewModelBase
{
    private readonly LiteDbData _db;

    public string? UserName { get; }
    public ObjectId? CurrentUserId { get; }
    public string Today => CultureInfo.CurrentCulture.TextInfo.ToTitleCase(DateTime.Today.ToString("dddd")) + DateTime.Today.ToString(", d MMMM yyyy");
    public decimal Balance { get; private set; }
    public decimal TotalExpenses { get; private set; }
    public decimal TotalIncomes { get; private set; }
    public IReadOnlyList<DataModel.Goal> Goals { get; private set; } = [];
    public IReadOnlyList<Operation> Recent { get; private set; } = [];
    public IReadOnlyList<Scheduled> Schedule { get; private set; } = [];
    public IReadOnlyList<Breakdown> Groups { get; private set; } = [];
    public PieSeries<decimal>[] Series { get; private set; } = [];
    public decimal Total => ShowIncome ? TotalIncomes : TotalExpenses;
    private bool _showIncome;
    public bool ShowIncome
    {
        get => _showIncome;
        set
        {
            if (SetProperty(ref _showIncome, value))
                UpdateChart();
        }
    }

    public HomePageViewModel(LiteDbData db)
    {
        _db = db;
        var user = AppSettingsManager.ResolveCurrentUser(db);
        CurrentUserId = user?.Id;
        UserName = user?.Name;
        if (CurrentUserId is not null)
            ProcessDeadlines(CurrentUserId);
        Refresh();
    }

    private void ProcessDeadlines(ObjectId userId)
    {
        var today = DateTime.Today;
        var expenses = _db.GetAllExpenses()
            .Where(e => e.UserId == userId && e.Deadline.HasValue && e.Deadline.Value.Date < today)
            .ToList();
        foreach (var exp in expenses)
        {
            var bal = _db.GetCurrentBalance(userId);
            _db.UpdateBalance(bal - exp.Amount, userId);
            _db.InsertTransaction(new DataModel.Transaction
            {
                UserId = userId,
                Date = DateTime.Now,
                Amount = exp.Amount,
                Category = exp.Category,
                Type = "Расход",
                Description = $"Автосписание: {exp.Name}"
            });

            if (exp.IsRegularMonthly) exp.Deadline = exp.Deadline?.AddMonths(1);
            else if (exp.IsRegularWeekly) exp.Deadline = exp.Deadline?.AddDays(7);
            else exp.Deadline = null;
            _db.UpdateExpense(exp);
        }

        var incomes = _db.GetAllIncomes()
            .Where(i => i.UserId == userId && i.Deadline.HasValue && i.Deadline.Value.Date < today)
            .ToList();
        foreach (var inc in incomes)
        {
            var bal = _db.GetCurrentBalance(userId);
            _db.UpdateBalance(bal + inc.Amount, userId);
            _db.InsertTransaction(new DataModel.Transaction
            {
                UserId = userId,
                Date = DateTime.Now,
                Amount = inc.Amount,
                Category = inc.Category,
                Type = "Доход",
                Description = $"Автоначисление: {inc.Name}"
            });
            if (inc.IsRegularMonthly) inc.Deadline = inc.Deadline?.AddMonths(1);
            else if (inc.IsRegularWeekly) inc.Deadline = inc.Deadline?.AddDays(7);
            else inc.Deadline = null;
            _db.UpdateIncome(inc);
        }
    }

    private record Entry(string Name, string Category, string Color, decimal Amount, bool Income,
        DateTimeOffset? Deadline, bool Monthly, bool Weekly);
    private Entry[] _entries = [];

    private void Refresh()
    {
        if (CurrentUserId is null) return;
        Balance = _db.GetUserById(CurrentUserId)?.Balance ?? 0;
        Goals = _db.GetAllGoals().Where(g => g.UserId == CurrentUserId)
            .OrderBy(g => g.IsGoalReached).Take(3).ToArray();
        Recent = _db.GetAllTransactions().Where(t => t.UserId == CurrentUserId)
            .OrderByDescending(t => t.Date).Take(3).Select(t => new Operation(t)).ToArray();
        _entries = _db.GetAllExpenses().Where(e => e.UserId == CurrentUserId)
            .Select(e => new Entry(e.Name, e.Category, e.ColorHex, e.Amount, false, e.Deadline, e.IsRegularMonthly, e.IsRegularWeekly))
            .Concat(_db.GetAllIncomes().Where(e => e.UserId == CurrentUserId)
            .Select(e => new Entry(e.Name, e.Category, e.ColorHex, e.Amount, true, e.Deadline, e.IsRegularMonthly, e.IsRegularWeekly)))
            .ToArray();
        TotalExpenses = _entries.Where(e => !e.Income).Sum(e => e.Amount);
        TotalIncomes = _entries.Where(e => e.Income).Sum(e => e.Amount);
        var today = DateTime.Today;
        Schedule = _entries.Where(e => e.Deadline.HasValue)
            .Select(e => new Scheduled(e.Name, e.Category, e.Amount, e.Income,
                DeadlineDisplay.GetDaysLeft(e.Deadline, e.Monthly, e.Weekly, today)!.Value,
                e.Monthly ? "Ежемесячно" : e.Weekly ? "Еженедельно" : e.Category))
            .OrderBy(s => s.Days).ToArray();
        UpdateChart();
        OnPropertyChanged(nameof(Balance));
        OnPropertyChanged(nameof(TotalExpenses));
        OnPropertyChanged(nameof(TotalIncomes));
        OnPropertyChanged(nameof(Goals));
        OnPropertyChanged(nameof(Recent));
        OnPropertyChanged(nameof(Schedule));
    }

    private void UpdateChart()
    {
        Groups = _entries.Where(e => e.Income == ShowIncome)
            .GroupBy(e => (e.Category, e.Color))
            .Select(g => new Breakdown(g.Key.Category, g.Key.Color, g.Sum(e => e.Amount),
                string.Join(Environment.NewLine, g.Select(e => $"{e.Name}  {e.Amount:C}"))))
            .OrderByDescending(g => g.Amount).ToArray();
        Series = Groups.Select(g => new PieSeries<decimal>
        {
            Name = g.Name,
            Values = [g.Amount],
            Fill = new SolidColorPaint(SKColor.TryParse(g.Color, out var color) ? color : SKColors.Gray),
            Stroke = new SolidColorPaint(SKColors.White, 3),
            MaxRadialColumnWidth = 25,
            ToolTipLabelFormatter = _ => g.Details
        }).ToArray();
        OnPropertyChanged(nameof(Series));
        OnPropertyChanged(nameof(Groups));
        OnPropertyChanged(nameof(Total));
    }

    public void EditBalance()
    {
        var balanceWindow = new BalanceWindow();
        var viewModel = new BalanceWindowViewModel(CurrentUserId);

        viewModel.SetWindow(balanceWindow);

        viewModel.BalanceUpdated += Refresh;

        balanceWindow.DataContext = viewModel;
        balanceWindow.ShowDialog(
            (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop 
                ? desktop.MainWindow 
                : null)!
        );
    }

    public void AddExpense()
    {
        var expenseWindow = new AddExpenseWindow();
        var viewModel = new AddExpenseWindowViewModel(_db, Refresh, CurrentUserId);
        
        viewModel.SetWindow(expenseWindow);
        expenseWindow.DataContext = viewModel;
        
        expenseWindow.ShowDialog(
            (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop 
                ? desktop.MainWindow 
                : null)!
        );
    }

    public void AddIncome()
    {
        var incomeWindow = new AddIncomeWindow();
        var viewModel = new AddIncomeWindowViewModel(_db, Refresh, CurrentUserId);
        
        viewModel.SetWindow(incomeWindow);
        incomeWindow.DataContext = viewModel;
        
        incomeWindow.ShowDialog(
            (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop 
                ? desktop.MainWindow 
                : null)!
        );
    }

}

public record Operation(DataModel.Transaction Transaction)
{
    private bool Income => Transaction.Type == "Доход";
    private bool Neutral => Transaction.Type == "Баланс" || Transaction.Amount == 0;
    public string Label => string.IsNullOrEmpty(Transaction.Category) ? Transaction.Type : Transaction.Category;
    public string Description => Transaction.Description;
    public DateTime Date => Transaction.Date;
    public string Sum => (Neutral ? "" : Income ? "+ " : "− ") + Transaction.Amount.ToString("#,0.## ₽");
    public string Ink => Income && !Neutral ? "#08775E" : "#233934";
    public string Tint => Neutral ? "#EEF2F4" : Income ? "#DDF6EA" : "#FFEDE2";
    public string Arrow => Neutral ? "M5 9H19M5 15H19" : Income ? "M6 6L18 18M7 18H18V7" : "M6 18L18 6M7 6H18V17";
}

public record Breakdown(string Name, string Color, decimal Amount, string Details);

public record Scheduled(string Name, string Category, decimal Amount, bool Income, int Days, string Frequency)
{
    public string Details => $"{Name} · {Category}\n{DateTime.Today.AddDays(Days):d MMMM yyyy} · {DeadlineDisplay.Format(Days)}";
    public string Day => DateTime.Today.AddDays(Days).ToString("dd");
    public string Month => DateTime.Today.AddDays(Days).ToString("MMM").TrimEnd('.');
    public string Caption => Days < 0 ? "Просрочено" : Days == 0 ? "Сегодня" : Frequency;
    public string Sum => (Income ? "+ " : "− ") + Amount.ToString("#,0.## ₽");
    public string Ink => Income ? "#08775E" : "#233934";
    public string Tint => Days < 0 ? "#FFE2DB" : "#F0F5F3";
}

internal static class DeadlineDisplay
{
    internal static int? GetDaysLeft(DateTimeOffset? deadline, bool monthly, bool weekly, DateTime today)
    {
        if (deadline is null)
            return null;

        var date = deadline.Value.Date;
        if (date < today && monthly)
        {
            var months = (today.Year - date.Year) * 12 + today.Month - date.Month;
            var occurrence = date.AddMonths(months);
            date = occurrence < today ? date.AddMonths(months + 1) : occurrence;
        }
        else if (date < today && weekly)
        {
            var daysElapsed = (today - date).Days;
            var daysUntilNextOccurrence = (7 - daysElapsed % 7) % 7;
            return daysUntilNextOccurrence;
        }

        return (date - today).Days;
    }

    internal static string Format(int? daysLeft) => daysLeft switch
    {
        null => "Нет дедлайна",
        > 0 => $"До события {daysLeft} дн.",
        0 => "Сегодня",
        _ => $"Просрочено на {-daysLeft} дн."
    };
}
