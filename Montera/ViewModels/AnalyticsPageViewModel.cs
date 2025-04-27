using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using CommunityToolkit.Mvvm.Messaging;
using LiteDB;
using LiveChartsCore;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using Montera.Data;
using SkiaSharp;

namespace Montera.ViewModels
{
    
    public class AnalyticsPageViewModel : ViewModelBase
    {
        private readonly LiteDbData _db;
        
        public static ObservableCollection<double> BalancePoints { get; } = new();
        
        private decimal _currentBalance;
        private decimal _initialBalance;
        private decimal _averageIncome;
        private decimal _averageExpense;
        private decimal _projectedSavings;
        private string _projectedSavingsText;
        private readonly SKColor _colorPaints = SKColor.Parse("#78FFFFFF");
        private readonly SolidColorBrush _greenColor = new(Color.Parse("#98FB98"));
        private readonly SolidColorBrush _blueColor = new(Color.Parse("#9EC6E8"));
        private readonly SolidColorBrush _redColor = new(Color.Parse("#FF6B6B"));
        private SolidColorBrush _adviceAndWarningsColor;
        // private List<string> _adviceAndWarnings = [];
        private List<AdviceItem> _adviceItems = [];
        private ObjectId? CurrentUserId { get; set; }
        public Axis[] YAxesForecast { get; set; }
        public List<AdviceItem> AdviceItems
        {
            get => _adviceItems;
            set
            {
                _adviceItems = value;
                OnPropertyChanged();
            }
        }
/*
        public List<string> AdviceAndWarnings
        {
            get => _adviceAndWarnings;
            set
            {
                _adviceAndWarnings = value;
                OnPropertyChanged();
            }
        }
*/

        public SolidColorBrush AdviceAndWarningsColor
        {
            get => _adviceAndWarningsColor;
            set
            {
                _adviceAndWarningsColor = value;
                OnPropertyChanged();
            }
        }
        public ISeries[] BalanceSeries { get; set; }
        public ISeries[] IncomeSeries { get; set; }
        public ISeries[] ExpenseSeries { get; set; }
        public ISeries[] ForecastSeries { get; set; }
        public Axis[] XAxes { get; set; }
        public Axis[] XAxesExpenses { get; set; }
        public Axis[] XAxesBalance { get; set; }
        public Axis[] XAxesForecast { get; set; }
        
        public SolidColorPaint LegendTextPaint { get; set; } = 
            new SolidColorPaint 
            { 
                Color = SKColor.Parse("#E0E0E0")
            };
        
        private List<CategoryWarningItem> _categoryForecastWarnings = [];
        public List<CategoryWarningItem> CategoryForecastWarnings
        {
            get => _categoryForecastWarnings;
            set
            {
                _categoryForecastWarnings = value;
                OnPropertyChanged();
            }
        }
        public decimal CurrentBalance
        {
            get => _currentBalance;
            set
            {
                _currentBalance = value;
                OnPropertyChanged();
            }
        }

        public decimal InitialBalance
        {
            get => _initialBalance;
            set
            {
                _initialBalance = value;
                OnPropertyChanged();
            }
        }

        public decimal AverageIncome
        {
            get => _averageIncome;
            set
            {
                _averageIncome = value;
                OnPropertyChanged();
            }
        }
        
        public decimal AverageExpense
        {
            get => _averageExpense;
            set
            {
                _averageExpense = value;
                OnPropertyChanged();
            }
        }

        public decimal ProjectedSavings
        {
            get => _projectedSavings;
            set
            {
                _projectedSavings = value;
                OnPropertyChanged();
            }
        }

        public string ProjectedSavingsText
        {
            get => _projectedSavingsText;
            set
            {
                _projectedSavingsText = value;
                OnPropertyChanged();
            }
        }
        
        private bool _isForecastEmpty;
        public bool IsForecastEmpty
        {
            get => _isForecastEmpty;
            set
            {
                _isForecastEmpty = value;
                OnPropertyChanged();
            }
        }

        private bool _isAdviceEmpty;
        public bool IsAdviceEmpty
        {
            get => _isAdviceEmpty;
            set
            {
                _isAdviceEmpty = value;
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
            catch
            {
                // ignored
            }

            CurrentUserId = userId ?? _db.GetAllUsers().FirstOrDefault()?.Id; 
        }
        
        public AnalyticsPageViewModel(LiteDbData db)
        {
            _db = db;
            LoadCurrentUserId();
            var currentBalance = _db.GetCurrentBalance(CurrentUserId);
            var totalIncomes = _db.GetAllIncomes()
                .Where(i => i.UserId == CurrentUserId)
                .ToList();
            var totalExpenses = _db.GetAllExpenses()
                .Where(e => e.UserId == CurrentUserId)
                .ToList();
            var goals = _db.GetAllGoals()
                .Where(g => g.UserId == CurrentUserId)
                .ToList();
            var pastMonths = 6;
            int forecastMonths = 3;
            var currentDate = DateTime.Today;
            WeakReferenceMessenger.Default.RegisterAll(this);
            
            var monthlyIncomes = _db.GetAllIncomes()
                .Where(i => i.Deadline != null && i.Deadline.Value >= currentDate.AddMonths(-pastMonths) && i.UserId == CurrentUserId)
                .GroupBy(i => new DateTime(i.Deadline!.Value.Year, i.Deadline.Value.Month, 1))
                .Select(g => new { Month = g.Key, Amount = g.Sum(i => i.Amount) })
                .OrderBy(g => g.Month)
                .ToList();


            var monthlyExpenses = _db.GetAllExpenses()
                .Where(e => e.Deadline != null
                            && e.Deadline.Value >= currentDate.AddMonths(-pastMonths) && e.UserId == CurrentUserId)
                .GroupBy(e => new DateTime(e.Deadline!.Value.Year, e.Deadline.Value.Month, 1))
                .Select(g => new { Month = g.Key, Amount = g.Sum(e => e.Amount) })
                .OrderBy(g => g.Month)
                .ToList();

            var monthlyExpensesByCat = _db.GetAllExpenses()
                .Where(e => e.Deadline != null && e.Deadline.Value >= currentDate.AddMonths(-pastMonths) && e.UserId == CurrentUserId)
                .GroupBy(e => new
                {
                    e.Category, Month = new DateTime(e.Deadline!.Value.Year, e.Deadline.Value.Month, 1)
                })
                .Select(g => new 
                {
                    g.Key.Category,
                    g.Key.Month,
                    Amount = g.Sum(e => e.Amount)
                })
                .OrderBy(x => x.Category)
                .ThenBy(x => x.Month)
                .ToList();
            
            
            var groupsByCategory = monthlyExpensesByCat
                .GroupBy(x => x.Category);
            
            
            
            foreach (var catGroup in groupsByCategory)
            {
                var ordered = catGroup.OrderByDescending(x => x.Month).ToList();
                if (ordered.Count < 2) 
                    continue;

                double lastMonthAmount = (double)ordered[0].Amount;
                double prevMonthAmount = (double)ordered[1].Amount;

                if (prevMonthAmount <= 0) 
                    continue;

                double ratio = (lastMonthAmount - prevMonthAmount) / prevMonthAmount;
                if (ratio >= 0.15)
                {
                    CategoryForecastWarnings.Add(
                        new CategoryWarningItem(
                            $"Ожидаемые траты в категории {catGroup.Key} в следующем месяце могут быть выше на 15% по сравнению с предыдущим.",
                            _redColor,
                            LoadFromResource(new Uri("avares://Montera/Assets/warning_icon.png"))
                        )
                    );
                }
            }
            
            double ForecastNextValue(List<double> values, int window = 3)
            {
                if (values.Count == 0) 
                    return 0;

                var skipIndex = Math.Max(0, values.Count - window);
                var subList = values.Skip(skipIndex).ToList();
    
                if (subList.Count == 0)
                    return 0;

                return subList.Average();
            }

            var incomeValues = monthlyIncomes.Select(x => (double)x.Amount).ToList();
            var expenseValues = monthlyExpenses.Select(x => (double)x.Amount).ToList();

            for (int i = 1; i <= forecastMonths; i++)
            {
                var forecastIncome = Math.Floor(ForecastNextValue(incomeValues));
                var forecastExpense = Math.Floor(ForecastNextValue(expenseValues));

                incomeValues.Add(forecastIncome);
                expenseValues.Add(forecastExpense);
            }

            BalancePoints.Clear();
            double runningBalance = 0;
            var transactions = _db.GetAllTransactions()
                .Where(t => t.UserId == CurrentUserId &&
                            t.Type is "Доход" or "Расход")
                .OrderBy(t => t.Date) 
                .ToList();
            var groupedIncomes = db.GetAllIncomes()
                .Where(i => i.UserId == CurrentUserId)
                .GroupBy(income => income.Category)
                .Select(g => new { Category = g.Key, Amount = g.Sum(x => x.Amount) })
                .OrderBy(x => x.Category)
                .ToList();
            var groupedExpenses = db.GetAllExpenses()
                .Where(i => i.UserId == CurrentUserId)
                .GroupBy(income => income.Category)
                .Select(g => new { Category = g.Key, Amount = g.Sum(x => x.Amount) })
                .OrderBy(x => x.Category)
                .ToList();

            foreach (var transaction in transactions)
            {
                runningBalance += transaction.Type == "Доход"
                        ?  (double)transaction.Amount
                        : -(double)transaction.Amount;
                BalancePoints.Add(runningBalance);
            }
            
            var categories = groupedIncomes.Select(x => x.Category).ToArray();
            var categoriesExpense = groupedExpenses.Select(x => x.Category).ToArray();
            var values = groupedIncomes.Select(x => (double)x.Amount).ToArray();
            var valuesExpense = groupedExpenses.Select(x => (double)x.Amount).ToArray();

            CurrentBalance = currentBalance;
            InitialBalance = currentBalance + (totalIncomes.Sum(i => i.Amount) - totalExpenses.Sum(i => i.Amount));

            decimal incomeSum = 0;
            if (totalIncomes.Count > 0)
            {
                foreach (var income in totalIncomes)
                {
                    incomeSum += income.Amount;
                }
                AverageIncome = incomeSum / totalIncomes.Count;
            } else AverageIncome = 0;
            
            decimal expenseSum = 0;
            if (totalExpenses.Count > 0)
            {
                foreach (var expense in totalExpenses)
                {
                    expenseSum += expense.Amount;
                }
                AverageExpense = expenseSum / totalExpenses.Count;
            } else AverageExpense = 0;
            
            ProjectedSavingsText = expenseSum > incomeSum ? "Прогнозируемый убыток" : "Прогнозируемая экономия";
            ProjectedSavings = AverageIncome - AverageExpense;
            
            var allMonths = monthlyIncomes.Select(x => x.Month)
                .Concat(Enumerable.Range(1, forecastMonths).Select(i => currentDate.AddMonths(i)))
                .OrderBy(d => d)
                .ToArray();

            var labels = allMonths.Select(date => date.ToString("MMM yyyy")).ToArray();
            
            foreach (var goal in goals)
            {
                decimal remain = goal.Amount - goal.Balance;
                
                if (remain <= 0)
                    continue;

                if (ProjectedSavings > 0)
                {
                    var monthsNeeded = (double)(remain / ProjectedSavings);
                    var monthsRounded = Math.Ceiling(monthsNeeded);
                    
                    AdviceItems.Add(new AdviceItem(
                        $"Если сохранить текущий темп сбережений, через ~{monthsRounded} месяцев вы достигнете цели \"{goal.Name}\"!",
                        _greenColor,
                        LoadFromResource(new Uri("avares://Montera/Assets/alright_icon.png"))
                    ));
                }

                else
                {
                    AdviceItems.Add(new AdviceItem(
                        $"Сейчас темп сбережений не позволяет достичь цели \"{goal.Name}\". Увеличьте доходы или снизьте расходы!",
                        _redColor,
                        LoadFromResource(new Uri("avares://Montera/Assets/warning_icon.png"))
                    ));
                }
            }
            
            foreach (var catGroup in groupsByCategory)
            {
                var catName = catGroup.Key;
                var ordered = catGroup.OrderByDescending(x => x.Month).ToList();

                if (ordered.Count >= 2)
                {
                    double lastMonthAmount = (double)ordered[0].Amount;
                    double prevMonthAmount = (double)ordered[1].Amount;

                    if (prevMonthAmount > 0)
                    {
                        double ratio = (lastMonthAmount - prevMonthAmount) / prevMonthAmount;
                        if (ratio <= -0.1)
                        {
                            AdviceItems.Add(new AdviceItem(
                                $"Ваши расходы в категории \"{catName}\" сократились на {Math.Abs(ratio * 100):F1}% по сравнению с предыдущим месяцем.",
                                _greenColor,
                                LoadFromResource(new Uri("avares://Montera/Assets/alright_icon.png"))
                            ));
                        }
                    }
                }

                double average = catGroup.Average(x => (double)x.Amount);
                if (ordered.Count > 0)
                {
                    double lastMonthAmount = (double)ordered[0].Amount;

                    if (average > 0)
                    {
                        double ratioAvg = (lastMonthAmount - average) / average;
                        if (ratioAvg >= 0.2)
                        {
                            
                            AdviceItems.Add(new AdviceItem(
                                $"Расходы в категории \"{catName}\" в прошлом месяце были " +
                                $"на {(ratioAvg * 100):F1}% выше среднего. " +
                                "Старайтесь планировать покупки заранее!",
                                _redColor,
                                LoadFromResource(new Uri("avares://Montera/Assets/warning_icon.png"))
                            ));
                        }
                    }
                }
            }
            
            CalculateMovingAverageForecast();
            ForecastMandatoryExpenses();
            CheckFoodSpending();
            CheckUnforeseenSpendingPatterns();
            CheckRebudgetingForGoals();
            
            IsForecastEmpty = CategoryForecastWarnings.Count == 0;
            IsAdviceEmpty = AdviceItems.Count == 0;

            ForecastSeries =
            [
                new LineSeries<double>
                {
                    Values = incomeValues,
                    Name = "Доходы",
                    Stroke = new SolidColorPaint(SKColor.Parse("#98FB98")),
                    GeometrySize = 6,
                },
                new LineSeries<double>
                {
                    Values = expenseValues,
                    Name = "Расходы",
                    Stroke = new SolidColorPaint(SKColor.Parse("#FF6B6B")),
                    GeometrySize = 6,
                }
            ];

            XAxesForecast =
            [
                new Axis
                {
                    Name = "Месяцы",
                    NamePaint = new SolidColorPaint(SKColor.Parse("#E0E0E0")) { StrokeThickness = 2 },
        
                    Labels = labels,
                    LabelsRotation = 0,
                    LabelsPaint = new SolidColorPaint(SKColor.Parse("#E0E0E0")),
                    TextSize = 14,
                    SeparatorsPaint = new SolidColorPaint(SKColor.Parse("#444444")) { StrokeThickness = 1 }
                }
            ];
            
            YAxesForecast =
            [
                new Axis
                {
                    Name = "Сумма",
                    NamePaint = new SolidColorPaint(SKColor.Parse("#E0E0E0")) { StrokeThickness = 2 },

                    LabelsPaint = new SolidColorPaint(SKColor.Parse("#E0E0E0")),
                    TextSize = 14,

                    SeparatorsPaint = new SolidColorPaint(SKColor.Parse("#444444")) { StrokeThickness = 1 }
                }
            ];
            
            BalanceSeries =
            [
                new LineSeries<double>
                {
                    Values = BalancePoints,
                    LineSmoothness = 1,
                    GeometrySize = 8,
                    Stroke = new SolidColorPaint
                    {
                        Color = SKColor.Parse("#FFB27D"),
                        StrokeCap = SKStrokeCap.Round,
                        StrokeThickness = 6,
                    },
                    GeometryStroke = new SolidColorPaint(SKColor.Parse("#FF4F76"))
                    {
                        StrokeThickness = 6,
                    },
                    Fill = null
                }
            ];

            IncomeSeries =
            [
                new ColumnSeries<double>
                {
                    Values = values,
                    Padding = 8,
                    MaxBarWidth = 70,
                    Fill = new SolidColorPaint(SKColor.Parse("#9E80C7"))
                }
            ];
            
            ExpenseSeries =
            [
                new ColumnSeries<double>
                {
                    Values = valuesExpense,
                    Padding = 8,
                    MaxBarWidth = 70,
                    Fill = new SolidColorPaint(SKColor.Parse("#517DD8"))
                }
            ];

            XAxesExpenses =
            [
                new Axis
                {
                    Labels = categoriesExpense,
                    LabelsRotation = 0,
                    LabelsPaint = new SolidColorPaint(_colorPaints),
                    NamePaint = new SolidColorPaint(_colorPaints)
                }
            ];
            
            XAxes =
            [
                new Axis
                {
                    Labels = categories,
                    LabelsRotation = 0,
                    LabelsPaint = new SolidColorPaint(_colorPaints),
                    NamePaint = new SolidColorPaint(_colorPaints)
                }
            ];

            XAxesBalance =
            [
                new Axis
                {
                    LabelsPaint = new SolidColorPaint(_colorPaints),
                    NamePaint = new SolidColorPaint(_colorPaints),
                    
                    SeparatorsPaint = new SolidColorPaint(_colorPaints) 
                    { 
                        StrokeThickness = 1
                    }
                }
            ];
            
        }

        public string SavingsPercentageText
        {
            get
            {
                var incomes = _db.GetAllIncomes().Where(i => i.UserId == CurrentUserId).Sum(i => i.Amount) + _db.GetCurrentBalance(CurrentUserId);
                var expenses = _db.GetAllExpenses().Where(i => i.UserId == CurrentUserId).Sum(i => i.Amount);
                
                if (incomes == 0) return "0";

                var difference = incomes - expenses;
                var percentage = (difference / incomes) * 100;

                return percentage > 0 ? $"+{percentage:F1}" : $"{percentage:F1}";
            }
        }
        
        public IBrush PercentageColor
        {
            get
            {
                var incomes = _db.GetAllIncomes().Where(i => i.UserId == CurrentUserId).Sum(i => i.Amount) + _db.GetCurrentBalance(CurrentUserId);
                var expenses = _db.GetAllExpenses().Where(i => i.UserId == CurrentUserId).Sum(i => i.Amount);
                
                if (incomes == 0)
                {
                    var avaloniaColor = Color.FromArgb(_colorPaints.Alpha, _colorPaints.Red, _colorPaints.Green, _colorPaints.Blue);
                    return new SolidColorBrush(avaloniaColor);
                }

                var difference = incomes - expenses;
                var percentage = (difference / incomes) * 100;
                
                return percentage >= 0 
                    ? new SolidColorBrush(Color.Parse("#77D671")) 
                    : new SolidColorBrush(Color.Parse("#EC5656"));
            }
        }
        
        private void CalculateMovingAverageForecast(int nMonths = 3)
        {
            var now = DateTime.Today;
            var fromDate = now.AddMonths(-nMonths);

            var expensesByCat = _db.GetAllExpenses()
                .Where(e => e.Deadline >= fromDate && e.UserId == CurrentUserId)
                .GroupBy(e => new { e.Category })
                .Select(g => new
                {
                    g.Key.Category, AvgAmount = g.Average(x => x.Amount)
                })
                .ToList();

            foreach (var cat in expensesByCat)
            {
                var forecastNext = Math.Round(cat.AvgAmount * 1.02m, 2); 

                CategoryForecastWarnings.Add(new CategoryWarningItem(
                    message: $"Средние расходы на \"{cat.Category}\" за последние {nMonths} мес.: {cat.AvgAmount:C}. " +
                             $"Прогноз на следующий месяц: {forecastNext:C}.",
                    color: _blueColor,
                    LoadFromResource(new Uri("avares://Montera/Assets/info_icon.png"))
                ));
            }
        }
        
        private void ForecastMandatoryExpenses()
        {
            var nextMonthStart = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1).AddMonths(1);
            var nextMonthEnd = nextMonthStart.AddMonths(1);

            var mandatoryList = _db.GetAllExpenses()
                .Where(e => e.IsRegularMonthly
                            && e.Deadline >= nextMonthStart 
                            && e.Deadline < nextMonthEnd
                            && e.UserId == CurrentUserId)
                .ToList();

            if (mandatoryList.Any())
            {
                var totalMandatory = mandatoryList.Sum(x => x.Amount);
                CategoryForecastWarnings.Add(new CategoryWarningItem(
                    message: $"В следующем месяце запланировано {mandatoryList.Count} " +
                             $"обязательных платежей на сумму {totalMandatory:C}.",
                    color: _blueColor,
                    LoadFromResource(new Uri("avares://Montera/Assets/info_icon.png"))
                ));
            }
        }
        
        private void CheckFoodSpending()
        {
            var foodKeywords = new[]
            {
                "еда",
                "питание",
                "кафе",
                "бар",
                "ресторан",
                "столовая",
                "фастфуд",
                "закусочная",
                "пицца",
                "бургер",
                "суши",
                "доставка еды",
                "кофейня",
                "кофе",
                "чай",
                "снэки",
                "продукты",
                "магазин продуктов",
                "бакалея",
                "супермаркет",
                "гипермаркет",
                "булочная",
                "кондитерская",
                "торты",
                "печенье",
                "пекарня",
                "напитки",
                "алкоголь",
                "вино",
                "пиво",
                "шашлык",
                "гриль",
                "обед",
                "ужин",
                "завтрак",
                "готовая еда",
                "домашняя еда",
                "поход в кафе",
                "поход в ресторан",
                "перекус"
            };
            var lastMonth = DateTime.Today.AddMonths(-1);

            var totalFood = _db.GetAllExpenses()
                .Where(e => e.Deadline >= lastMonth
                            && e.UserId == CurrentUserId
                            && foodKeywords.Contains(e.Category.ToLower()))
                .Sum(e => e.Amount);

            decimal limit = 5000m;
            if (totalFood > limit * 1.25m)
            {
                CategoryForecastWarnings.Add(new CategoryWarningItem(
                    message: $"Ваши расходы на \"Кафе/Рестораны\" превысили лимит в {limit:C} " +
                             $"более чем на 25%. Подумайте о приготовлении обедов дома!",
                    color: _redColor,
                    LoadFromResource(new Uri("avares://Montera/Assets/warning_icon.png"))
                ));
            }
        }
        
        private void CheckUnforeseenSpendingPatterns()
        {
            var thisMonth = DateTime.Today.Month;
            var lastYear = DateTime.Today.Year - 1;

            var fromDate = new DateTime(lastYear, thisMonth, 1);
            var toDate = fromDate.AddMonths(1);

            var pastExpenses = _db.GetAllExpenses()
                .Where(e => e.Deadline >= fromDate && e.Deadline < toDate && e.UserId == CurrentUserId)
                .OrderByDescending(e => e.Amount)
                .ToList();

            if (pastExpenses.Any())
            {
                var maxExpense = pastExpenses.First();
                CategoryForecastWarnings.Add(new CategoryWarningItem(
                    message: $"В {fromDate:MMMM yyyy} (год назад) у вас были " +
                             $"непредвиденные траты в категории \"{maxExpense.Category}\" на сумму {maxExpense.Amount:C}. " +
                             "Возможно, стоит заложить резерв и в этом месяце.",
                    color: _redColor,
                    LoadFromResource(new Uri("avares://Montera/Assets/warning_icon.png"))
                ));
            }
        }
        
        private void CheckRebudgetingForGoals(decimal reduceAmount = 2000m)
        {
            var funKeywords = new[]
            {
                "развлечения",
                "кино",
                "фильмы",
                "театр",
                "концерт",
                "путешествия",
                "туризм",
                "экскурсии",
                "досуг",
                "игры",
                "компьютерные игры",
                "видеоигры",
                "аттракционы",
                "боулинг",
                "бильярд",
                "парк",
                "квест",
                "вечеринка",
                "бар",
                "кафе",
                "ресторан",
                "кафешка",
                "пикник",
                "курорт",
                "пляж",
                "караоке",
                "праздник",
                "спектакль",
                "фестиваль",
                "поездка",
                "ночной клуб",
                "спортбар",
                "мотопробег",
                "выставка",
                "ярмарка",
                "живопись",
                "активности",
                "хобби",
                "шоппинг",
                "подарки"
            };

            var lastMonth = DateTime.Today.AddMonths(-1);
            var totalFun = _db.GetAllExpenses()
                .Where(e => e.Deadline >= lastMonth
                            && e.UserId == CurrentUserId
                            && funKeywords.Contains(e.Category.ToLower()))
                .Sum(e => e.Amount);

            if (totalFun >= reduceAmount)
            {
                CategoryForecastWarnings.Add(new CategoryWarningItem(
                    message: $"Если снизить расходы на \"Развлечения\" на {reduceAmount:C}, " +
                             "вы сможете больше откладывать и достигнете своих целей быстрее!",
                    color: _greenColor,
                    LoadFromResource(new Uri("avares://Montera/Assets/alright_icon.png"))
                ));
            }
        }

        private static Bitmap LoadFromResource(Uri resourceName)
        {
            return new Bitmap(AssetLoader.Open(resourceName));
        }
    }
}

public class AdviceItem(string message, SolidColorBrush color, Bitmap? adviceItemsIcon)
{
    public string Message { get; set; } = message;
    public SolidColorBrush Color { get; set; } = color;
    public Bitmap? AdviceItemsIcon { get; } = adviceItemsIcon;
}

public class CategoryWarningItem(string message, SolidColorBrush color, Bitmap? forecastWarningIcon)
{
    public string Message { get; set; } = message;
    public SolidColorBrush Color { get; set; } = color;
    
    public Bitmap? ForecastWarningIcon { get; } = forecastWarningIcon;
}
