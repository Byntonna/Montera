using System;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data.Converters;
using LiteDB;
using Montera.Data;
using Montera.Models;
using Montera.Services;
using CommunityToolkit.Mvvm.Input;

namespace Montera.ViewModels
{
    public class AddExpenseWindowViewModel : ViewModelBase
    {
        private Window? _window;

        private readonly LiteDbData _db;
        private readonly Action _updateChart;
        private readonly Action _updateExpense;
        private readonly CategoryAutoCategorizer _categorizer;

        private string _expenseName = string.Empty;
        private decimal _expenseAmount;
        private string _errorMessage = string.Empty;
        private DataModel.Category? _selectedCategory;
        private DataModel.Expense? _selectedExpense;
        private DateTimeOffset? _selectedDeadline;
        private bool _isRegular;
        private ObjectId? _currentUserId;
        private string _expenseAmountString = string.Empty;

        private string? _probableCategory;
        public string? ProbableCategory
        {
            get => _probableCategory;
            private set => SetProperty(ref _probableCategory, value);
        }

        public bool HasProbableCategory => !string.IsNullOrEmpty(ProbableCategory);

        public ICommand SelectProbableCategoryCommand { get; }

        public string ExpenseAmountString
        {
            get => _expenseAmountString;
            set
            {
                if (SetProperty(ref _expenseAmountString, value))
                {
                    OnPropertyChanged(nameof(CanSave));
                }
            }
        }

        public bool IsRegular
        {
            get => _isRegular;
            set
            {
                if (_isRegular != value)
                {
                    _isRegular = value;
                    OnPropertyChanged();
                }
            }
        }

        public bool CanSave
        {
            get
            {
                if (SelectedCategory == null || string.IsNullOrWhiteSpace(ExpenseName))
                    return false;

                return decimal.TryParse(ExpenseAmountString, out var amount) && amount > 0;
            }
        }

        public bool CanDelete
        {
            get
            {
                if (SelectedCategory == null || SelectedExpense == null)
                    return false;

                return true;
            }
        }

        public enum ResetFrequencyType
        {
            None,
            Weekly,
            Monthly
        }

        private ResetFrequencyType _selectedResetFrequency = ResetFrequencyType.None;
        public ResetFrequencyType SelectedResetFrequency
        {
            get => _selectedResetFrequency;
            set
            {
                if (_selectedResetFrequency != value)
                {
                    _selectedResetFrequency = value;
                    OnPropertyChanged();
                }
            }
        }

        public DateTimeOffset? SelectedDeadline
        {
            get => _selectedDeadline;
            set
            {
                if (_selectedDeadline != value)
                {
                    _selectedDeadline = value;
                    OnPropertyChanged();
                }
            }
        }

        public DataModel.Category? SelectedCategory
        {
            get => _selectedCategory;
            set
            {
                if (SetProperty(ref _selectedCategory, value))
                {
                    OnPropertyChanged(nameof(CanSave));
                }
                FilterExpensesByCategory();
            }
        }

        public ObservableCollection<DataModel.Expense> FilteredExpenses { get; set; } = new();

        public DataModel.Expense? SelectedExpense
        {
            get => _selectedExpense;
            set
            {
                if (SetProperty(ref _selectedExpense, value))
                {
                    OnPropertyChanged(nameof(CanDelete));
                }
            }
        }

        public string ExpenseName
        {
            get => _expenseName;
            set
            {
                if (SetProperty(ref _expenseName, value))
                {
                    ProbableCategory = _categorizer.GetProbableCategory(value);
                    OnPropertyChanged(nameof(HasProbableCategory));
                    OnPropertyChanged(nameof(CanSave));
                }
            }
        }

        public decimal ExpenseAmount
        {
            get => _expenseAmount;
            set => SetProperty(ref _expenseAmount, value);
        }

        public string ErrorMessage
        {
            get => _errorMessage;
            set => SetProperty(ref _errorMessage, value);
        }

        public string DeleteErrorMessage
        {
            get => _errorMessage;
            set => SetProperty(ref _errorMessage, value);
        }

        public ObservableCollection<DataModel.Category> Categories { get; set; }

        public AddExpenseWindowViewModel(LiteDbData db, Action updateChart, Action updateExpense, ObjectId? currentUserId)
        {
            _db = db;
            _updateChart = updateChart;
            _updateExpense = updateExpense;
            _currentUserId = currentUserId;

            Categories = new ObservableCollection<DataModel.Category>(
                _db.GetAllCategories().Where(c => c.UserId == (_currentUserId ?? ObjectId.Empty))
            );

            _categorizer = new CategoryAutoCategorizer(
                _db,
                _currentUserId ?? ObjectId.Empty,
                Categories
            );

            SelectProbableCategoryCommand = new RelayCommand(SelectProbableCategory);
        }

        public void SaveOnClick()
        {
            if (SelectedCategory == null)
            {
                ErrorMessage = "Не выбрана категория";
                return;
            }
            if (string.IsNullOrWhiteSpace(ExpenseName))
            {
                ErrorMessage = "Название расхода не может быть пустым";
                return;
            }
            if (!decimal.TryParse(ExpenseAmountString, out var parsedAmount) || parsedAmount <= 0)
            {
                ErrorMessage = "Некорректная сумма";
                return;
            }

            var expense = new DataModel.Expense
            {
                UserId = _currentUserId ?? ObjectId.Empty,
                Name = ExpenseName,
                Amount = parsedAmount,
                Category = SelectedCategory.Name,
                ColorHex = SelectedCategory.ColorHex,
                Deadline = SelectedDeadline.HasValue
                    ? new DateTimeOffset(SelectedDeadline.Value.Date.AddDays(1).AddTicks(-1), TimeZoneInfo.Local.GetUtcOffset(SelectedDeadline.Value.Date))
                    : null
            };

            switch (SelectedResetFrequency)
            {
                case ResetFrequencyType.Monthly:
                    expense.IsRegularMonthly = true;
                    break;
                case ResetFrequencyType.Weekly:
                    expense.IsRegularWeekly = true;
                    break;
                case ResetFrequencyType.None:
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }

            _db.InsertExpense(expense);

            _db.InsertTransaction(new DataModel.Transaction
            {
                UserId = _currentUserId ?? ObjectId.Empty,
                Date = DateTime.Now,
                Amount = parsedAmount,
                Category = SelectedCategory.Name,
                Type = "Расход",
                Description = "Добавлен расход"
            });

            _updateChart.Invoke();
            _updateExpense.Invoke();
            _window?.Close();
        }

        public void DeleteOnClick()
        {
            if (SelectedExpense != null)
            {
                _db.DeleteExpense(SelectedExpense.Id);
                _db.InsertTransaction(new DataModel.Transaction
                {
                    UserId = _currentUserId ?? ObjectId.Empty,
                    Date = DateTime.Now,
                    Category = SelectedCategory!.Name,
                    Type = "Расход",
                    Description = "Удален расход"
                });

                _updateChart.Invoke();
                _updateExpense.Invoke();
                _window?.Close();
            }
            else if (SelectedCategory != null && SelectedExpense == null) DeleteErrorMessage = "Расход не выбран";
            else DeleteErrorMessage = "Категория не выбрана";
        }

        private void FilterExpensesByCategory()
        {
            FilteredExpenses.Clear();

            if (SelectedCategory == null) return;
            var expenses = _db.GetAllExpenses().Where(exp => exp.Category == SelectedCategory.Name).ToList();

            foreach (var expense in expenses)
            {
                FilteredExpenses.Add(expense);
            }
        }

        private void SelectProbableCategory()
        {
            if (ProbableCategory == null)
                return;

            SelectedCategory = _categorizer.SelectOrCreate(ProbableCategory);
            ProbableCategory = null;
            OnPropertyChanged(nameof(HasProbableCategory));
        }

        public void SetWindow(Window window)
        {
            _window = window;
        }
    }

    public class EnumToBooleanConverter : IValueConverter
    {
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (value == null || parameter == null)
                return false;

            var enumValue = value.ToString();
            var targetValue = parameter.ToString();
            return enumValue?.Equals(targetValue, StringComparison.InvariantCultureIgnoreCase) ?? false;
        }

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (parameter == null)
                return AvaloniaProperty.UnsetValue;

            bool useValue = (bool)value!;
            if (useValue)
            {
                return Enum.Parse(targetType, parameter.ToString()!);
            }
            return AvaloniaProperty.UnsetValue;
        }
    }
}
