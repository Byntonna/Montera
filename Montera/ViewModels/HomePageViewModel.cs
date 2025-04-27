using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Data.Converters;
using Avalonia.Media;
using Avalonia.Threading;
using LiteDB;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using LiveChartsCore.SkiaSharpView.Painting.ImageFilters;
using Montera.Data;
using Montera.Models;
using Montera.Views;
using SkiaSharp;


namespace Montera.ViewModels;

public class HomePageViewModel : ViewModelBase
{
    private readonly LiteDbData _db;

    private string? _userName;

    public ObservableCollection<PieSeries<decimal>> Expenses { get; set; } = [];
    public ObservableCollection<PieSeries<decimal>> Incomes { get; set; } = [];
    private ObservableCollection<DataModel.Goal> Goals { get; } = [];
    public ObjectId? CurrentUserId { get; private set; }
    private string _isDeadlineRefresh;
    

    private bool _isVisibleExpenses;
    public bool IsVisibleExpenses
    {
        get => _isVisibleExpenses;
        set
        {
            if (SetProperty(ref _isVisibleExpenses, value))
                OnPropertyChanged();
        }
    }
    
    public string IsDeadlineRefresh
    {
        get => _isDeadlineRefresh;
        set
        {
            _isDeadlineRefresh = value;
            OnPropertyChanged();
        }
    }
    
    private ObservableCollection<DeadlineViewModel> _deadlines;
    public ObservableCollection<DeadlineViewModel> Deadlines
    {
        get => _deadlines;
        set
        {
            _deadlines = value;
            OnPropertyChanged();
        }
    }

    private bool _isVisibleNoExpenses;
    public bool IsVisibleNoExpenses
    {
        get => _isVisibleNoExpenses;
        set
        {
            if (SetProperty(ref _isVisibleNoExpenses, value))
                OnPropertyChanged();
        }
    }

    private bool _isVisibleIncomes;
    public bool IsVisibleIncomes
    {
        get => _isVisibleIncomes;
        set
        {
            if (SetProperty(ref _isVisibleIncomes, value))
                OnPropertyChanged();
        }
    }

    private bool _isVisibleNoIncomes;
    public bool IsVisibleNoIncomes
    {
        get => _isVisibleNoIncomes;
        set
        {
            if (SetProperty(ref _isVisibleNoIncomes, value))
                OnPropertyChanged();
        }
    }

    private bool _isVisibleNoDeadlines;
    public bool IsVisibleNoDeadlines
    {
        get => _isVisibleNoDeadlines;
        set
        {
            if(SetProperty(ref _isVisibleNoDeadlines, value))
                OnPropertyChanged();
        }
    }
    
    private ObservableCollection<DeadlineIncomeViewModel> _incomeDeadlines;
    
    public ObservableCollection<DeadlineIncomeViewModel> IncomeDeadlines
    {
        get => _incomeDeadlines;
        set
        {
            _incomeDeadlines = value;
            OnPropertyChanged();
        }
    }

    private bool _isVisibleNoIncomeDeadlines;
    public bool IsVisibleNoIncomeDeadlines
    {
        get => _isVisibleNoIncomeDeadlines;
        set
        {
            if (SetProperty(ref _isVisibleNoIncomeDeadlines, value))
                OnPropertyChanged();
        }
    }
    
    public string? UserName
    {
        get => _userName;
        set => SetProperty(ref _userName, value);
    }

    private decimal? _balance;
    public decimal? Balance
    {
        get => _balance;
        set => SetProperty(ref _balance, value);
    }
    
    private decimal _totalExpenses;
    public decimal TotalExpenses
    {
        get => _totalExpenses;
        set => SetProperty(ref _totalExpenses, value);
    }
    
    private decimal _totalIncomes;
    public decimal TotalIncomes
    {
        get => _totalIncomes;
        set => SetProperty(ref _totalIncomes, value);
    }

    public void EditBalance()
    {
        var balanceWindow = new BalanceWindow();
        var viewModel = new BalanceWindowViewModel(CurrentUserId);

        viewModel.SetWindow(balanceWindow);

        viewModel.BalanceUpdated += LoadBalance;

        balanceWindow.DataContext = viewModel;
        balanceWindow.ShowDialog(
            (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop 
                ? desktop.MainWindow 
                : null)!
        );
    }

    public HomePageViewModel(LiteDbData db)
    {
        _db = db;
        LoadUserNameAndBalance();
        LoadExpenses();
        LoadIncomes();
        LoadGoals();
        LoadDeadlines();
        LoadIncomeDeadlines();
        
        ProcessDeadlines(0);
        ProcessDeadlines(1);
    }
    
    private void LoadUserNameAndBalance()
    {
        var settings = AppSettingsManager.LoadSettings();

        DataModel.User? currentUser = null;

        // 2) Если там есть SelectedUserId, пытаемся найти такого пользователя в базе:
        if (!string.IsNullOrWhiteSpace(settings.SelectedUserId))
        {
            try
            {
                var userIdFromSettings = new ObjectId(settings.SelectedUserId);
                currentUser = _db.GetAllUsers().FirstOrDefault(u => u.Id == userIdFromSettings);
            }
            catch (Exception)
            {
                // ignored
            }
        }

        // 3) Если всё ещё null (не найден или не было сохранено), берём первого
        currentUser ??= _db.GetAllUsers().FirstOrDefault();

        // 4) Присваиваем данные
        if (currentUser != null)
        {
            UserName = currentUser.Name;
            Balance = currentUser.Balance;
            CurrentUserId = currentUser.Id; // Чтобы дальше фильтровать записи именно для этого пользователя
        }
        else
        {
            UserName = "Null";
            Balance = 0;
            // _currentUserId = default(ObjectId); // Можно проставить Empty
        }
    }


    private void LoadDeadlines()
    {
        Deadlines = new ObservableCollection<DeadlineViewModel>(
            _db.GetAllExpenses()
                .Where(e => e.UserId == CurrentUserId && e.Deadline.HasValue)
                .Select(e => new DeadlineViewModel(e, _db))
        );

        _isVisibleNoDeadlines = Deadlines.Count <= 0;

        OnPropertyChanged(nameof(IsVisibleNoDeadlines));
    }

    private void LoadBalance()
    {
        if (CurrentUserId == null) return;
        var user = _db.GetUserById(CurrentUserId);
        Balance = user?.Balance ?? 0;
    }
    
    private void ProcessDeadlines(int number)
    {
        if (CurrentUserId == null) return;
        var userId = CurrentUserId;
        var today  = DateTime.Today;

        if (number == 0)
        {
            var due = _db.GetAllExpenses()
                .Where(e => e.UserId == userId && e.Deadline.HasValue && e.Deadline.Value.Date < today)
                .ToList();
            foreach (var exp in due)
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
                
                if (exp.IsRegularMonthly) exp.Deadline = exp.Deadline.Value.AddMonths(1);
                else if (exp.IsRegularWeekly) exp.Deadline = exp.Deadline.Value.AddDays(7);
                else exp.Deadline = null;
                _db.UpdateExpense(exp);
            }
        }
        else
        {
            var due = _db.GetAllIncomes()
                .Where(i => i.UserId == userId && i.Deadline.HasValue && i.Deadline.Value.Date < today)
                .ToList();
            foreach (var inc in due)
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
                if (inc.IsRegularMonthly) inc.Deadline = inc.Deadline.Value.AddMonths(1);
                else if (inc.IsRegularWeekly) inc.Deadline = inc.Deadline.Value.AddDays(7);
                else inc.Deadline = null;
                _db.UpdateIncome(inc);
            }
        }

        LoadBalance();
        LoadExpenses();
        LoadIncomes();
        LoadDeadlines();
        LoadIncomeDeadlines();
    }

    public void AddExpense()
    {
        var expenseWindow = new AddExpenseWindow();
        var viewModel = new AddExpenseWindowViewModel(_db, LoadExpenses, LoadDeadlines, CurrentUserId);
        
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
        var viewModel = new AddIncomeWindowViewModel(_db, LoadIncomes, LoadIncomeDeadlines, CurrentUserId);
        
        viewModel.SetWindow(incomeWindow);
        incomeWindow.DataContext = viewModel;
        
        incomeWindow.ShowDialog(
            (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop 
                ? desktop.MainWindow 
                : null)!
        );
    }

    private void LoadExpenses()
    {
        Expenses.Clear();

        var expenses = _db.GetAllExpenses()
            .Where(e => e.UserId == CurrentUserId)
            .ToList();
        TotalExpenses = expenses.Sum(e => e.Amount);
        
        Dispatcher.UIThread.InvokeAsync(() =>
        {
            if (expenses.Count > 0)
            {
                IsVisibleExpenses = true;
                IsVisibleNoExpenses = false;
            }
            else
            {
                IsVisibleExpenses = false;
                IsVisibleNoExpenses = true;
            }

            OnPropertyChanged(nameof(IsVisibleExpenses));
            OnPropertyChanged(nameof(IsVisibleNoExpenses));
            OnPropertyChanged(nameof(TotalExpenses));
        });

        var groupedExpenses = expenses
            .Where(e => e.UserId == CurrentUserId)
            .GroupBy(e => new { e.Category, e.ColorHex })
            .Select(group => new
            {
                group.Key.Category,
                group.Key.ColorHex,
                TotalAmount = group.Sum(e => e.Amount),
                Expenses = group.Select(e => e.Name + ": " + e.Amount.ToString("C")).ToList()
            });

        foreach (var group in groupedExpenses)
        {
            Expenses.Add(new PieSeries<decimal>
            {
                Name = group.Category,
                Values = [group.TotalAmount],
                MaxRadialColumnWidth = 40,
                Fill = new SolidColorPaint(ConvertHexToSkColor(group.ColorHex)),
                InnerRadius = 20,

                ToolTipLabelFormatter = _ =>
                {
                    var displayedExpenses = group.Expenses.Take(5).ToList();
                    var tooltip = string.Join(Environment.NewLine, displayedExpenses);
                    if (group.Expenses.Count > 5)
                        tooltip += Environment.NewLine + "...";
                    return tooltip;
                }
            });
        }
        OnPropertyChanged(nameof(Expenses));
    }
    
    private void LoadIncomeDeadlines()
    {
        IncomeDeadlines = new ObservableCollection<DeadlineIncomeViewModel>(
            _db.GetAllIncomes()
                .Where(income => income.Deadline.HasValue && income.UserId == CurrentUserId)
                .Select(income => new DeadlineIncomeViewModel(income, _db))
        );
        IsVisibleNoIncomeDeadlines = IncomeDeadlines.Count <= 0;
        OnPropertyChanged(nameof(IsVisibleNoIncomeDeadlines));
    }
    
    private void LoadIncomes()
    {
        Incomes.Clear();

        var incomes = _db.GetAllIncomes()
            .Where(e => e.UserId == CurrentUserId)
            .ToList();
        TotalIncomes = incomes.Sum(e => e.Amount);

        Dispatcher.UIThread.InvokeAsync(() =>
        {
            if (incomes.Count > 0)
            {
                IsVisibleIncomes = true;
                IsVisibleNoIncomes = false;
            }
            else
            {
                IsVisibleIncomes = false;
                IsVisibleNoIncomes = true;
            }

            OnPropertyChanged(nameof(IsVisibleIncomes));
            OnPropertyChanged(nameof(IsVisibleNoIncomes));
            OnPropertyChanged(nameof(TotalIncomes));
        });

        var groupedIncomes = incomes
            .GroupBy(e => new { e.Category, e.ColorHex })
            .Select(group => new
            {
                group.Key.Category,
                group.Key.ColorHex,
                TotalAmount = group.Sum(e => e.Amount),
                Incomes = group.Select(e => e.Name + ": " + e.Amount.ToString("C")).ToList()
            });

        foreach (var group in groupedIncomes)
        {
            Incomes.Add(new PieSeries<decimal>
            {
                Name = group.Category,
                Values = [group.TotalAmount],
                MaxRadialColumnWidth = 40,
                Fill = new SolidColorPaint(ConvertHexToSkColor(group.ColorHex)),
                InnerRadius = 20,

                ToolTipLabelFormatter = _ =>
                {
                    var displayedIncomes = group.Incomes.Take(5).ToList();
                    var tooltip = string.Join(Environment.NewLine, displayedIncomes);
                    if (group.Incomes.Count > 5)
                        tooltip += Environment.NewLine + "...";
                    return tooltip;
                }
            });
        }

        OnPropertyChanged(nameof(Incomes));
    }

    
    public SolidColorPaint LegendTextPaint { get; set; } = 
        new SolidColorPaint 
        { 
            Color = new SKColor(255, 255, 255), 
        }; 

    private SKColor ConvertHexToSkColor(string hex)
    {
        if (string.IsNullOrWhiteSpace(hex))
            return SKColors.Gray;

        if (hex.StartsWith("#"))
            hex = hex.Substring(1);

        if (hex.Length == 6)
            hex = "FF" + hex;

        return SKColor.Parse(hex);
    }
    
    public SolidColorPaint TooltipTextPaint { get; set; } = 
        new SolidColorPaint
        { 
            Color = new SKColor(255, 255, 255)
        }; 

    
    public SolidColorPaint TooltipBackgroundPaint { get; set; } = new SolidColorPaint
    {
        Color = new SKColor(45, 45, 45, 255),
        IsAntialias = true,
        ImageFilter = new DropShadow(
            dx: 4,
            dy: 4,
            sigmaX: 5,
            sigmaY: 5,
            color: new SKColor(0, 0, 0, 128))
    };

    private void LoadGoals()
    {
        var allGoals = _db.GetAllGoals()
            .Where(e => e.UserId == CurrentUserId);
        Goals.Clear();

        foreach (var goal in allGoals)
        {
            Goals.Add(goal);
        }
    }
    
    /*public void AddGoal(string name, decimal amount, string destination)
    {
        var newGoal = new DataModel.Goal
        {
            Id       = ObjectId.NewObjectId(),
            Name     = name,
            Amount   = amount,
            IconDestination = destination,
        };

        _db.InsertGoal(newGoal);
        Goals.Add(newGoal);
    }*/
    
    public void DeleteGoal(DataModel.Goal goal)
    {
        _db.DeleteGoal(goal.Id);
        Goals.Remove(goal);
    }
}

public class DeadlineViewModel : INotifyPropertyChanged
{
    private readonly LiteDbData _db;
    private DataModel.Expense Expense { get; }
    public bool IsDeadlineExpired
    {
        get
        {
            if (Expense.Deadline == null || Expense.IsRegularMonthly || Expense.IsRegularWeekly) return false;
            
            var daysLeft = (Expense.Deadline.Value.Date - DateTime.Today).Days;
            return daysLeft < 0;
        }
    }

    private string _isDeadlineRefresh;
    public string IsDeadlineRefresh
    {
        get => _isDeadlineRefresh;
        set
        {
            _isDeadlineRefresh = value;
            OnPropertyChanged(nameof(IsDeadlineRefresh));
        }
    }

    public DeadlineViewModel(DataModel.Expense expense, LiteDbData db)
    {
        Expense = expense;
        _db = db;
    }

    public string DeadlineInfo
    {
        get
        {
            if (!Expense.Deadline.HasValue)
                return "Нет дедлайна";

            DateTimeOffset deadline = Expense.Deadline.Value;
            if (Expense.IsRegularMonthly)
            {
                while (deadline.Date < DateTime.Today)
                {
                    deadline = deadline.AddMonths(1);
                }
                IsDeadlineRefresh = "• Ежемесячный расход";
            }
            else if (Expense.IsRegularWeekly)
            {
                while (deadline.Date < DateTime.Today)
                {
                    deadline = deadline.AddDays(7);
                }
                IsDeadlineRefresh = "• Еженедельный расход";
            }

            var daysLeft = (deadline.Date - DateTime.Today).Days;
            return daysLeft switch
            {
                > 0 => $"Осталось {daysLeft} дней",
                0 => "Дедлайн сегодня",
                _ => $"Просрочено на {-daysLeft} дней"
            };
        }
    }


    public decimal DeadlineSum => Expense.Amount;

    public string DeadlineName => Expense.Name + " • " + Expense.Category;

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged(string propertyName)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}

public class BorderExpenseExpiredToColorConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return (bool)value! ? Brushes.PaleVioletRed : Brushes.Transparent;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}

public class BackgroundExpenseExpiredToGradientConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var lightRed = Color.Parse("#EC5656");
        var darkRed = Color.Parse("#C03F3F");
        var lightPurple = Color.Parse("#9E80C7");
        var darkBlue = Color.Parse("#517DD8");
        if ((bool)(value ?? throw new ArgumentNullException(nameof(value))))
        {
            return new LinearGradientBrush
            {
                GradientStops =
                [
                    new GradientStop { Color = lightRed, Offset = 0.0 },
                    new GradientStop { Color = darkRed, Offset = 1.0 }
                ]
            };
        }
        return new LinearGradientBrush
        {
            GradientStops =
            [
                new GradientStop { Color = lightPurple, Offset = 0.0 },
                new GradientStop { Color = darkBlue, Offset = 1.0 }
            ]
        };
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}

public class DeadlineIncomeViewModel : INotifyPropertyChanged
    {
        private readonly LiteDbData _db;
        private DataModel.Income Income { get; }

        public DeadlineIncomeViewModel(DataModel.Income income, LiteDbData db)
        {
            Income = income;
            _db = db;
        }

        public bool IsDeadlineExpired
        {
            get
            {
                if (Income.Deadline == null || Income.IsRegularMonthly || Income.IsRegularWeekly) return false;
                var daysLeft = (Income.Deadline.Value.Date - DateTime.Today).Days;
                return daysLeft < 0;
            }
        }

        public string DeadlineInfo
        {
            get
            {
                if (!Income.Deadline.HasValue)
                    return "Нет дедлайна";

                DateTimeOffset deadline = Income.Deadline.Value;

                if (Income.IsRegularMonthly)
                {
                    while (deadline.Date < DateTime.Today)
                    {
                        deadline = deadline.AddMonths(1);
                    }
                }
                else if (Income.IsRegularWeekly)
                {
                    while (deadline.Date < DateTime.Today)
                    {
                        deadline = deadline.AddDays(7);
                    }
                }

                var daysLeft = (deadline.Date - DateTime.Today).Days;
                return daysLeft switch
                {
                    > 0 => $"Осталось {daysLeft} дней",
                    0 => "Дедлайн сегодня",
                    _ => $"Просрочено на {-daysLeft} дней"
                };
            }
        }

        public decimal DeadlineSum => Income.Amount;

        public string DeadlineName => Income.Name + " • " + Income.Category;

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
