using System;
using System.Collections.ObjectModel;
using System.Linq;
using Avalonia.Controls;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LiteDB;
using Montera.Data;
using Montera.Models;
using Montera.Services;

namespace Montera.ViewModels
{
    public partial class AddExpenseWindowViewModel : ObservableObject
    {
        private Window? _window;
        private readonly LiteDbData _db;
        private readonly Action _updateChart;
        private readonly Action _updateExpense;
        private readonly CategoryAutoCategorizer _categorizer;

        [ObservableProperty]
        private string _expenseName = string.Empty;

        [ObservableProperty]
        private string _expenseAmountString = string.Empty;

        [ObservableProperty]
        private DataModel.Category? _selectedCategory;

        [ObservableProperty]
        private DateTimeOffset? _selectedDeadline;
        
        [ObservableProperty]
        private string _categoryText = string.Empty;
        
        [ObservableProperty]
        private string? _probableCategory;

        [ObservableProperty]
        private string _deleteErrorMessage = string.Empty;

        private string _errorMessage = string.Empty;
        private DataModel.Expense? _selectedExpense;
        private readonly ObjectId? _currentUserId;

        public ObservableCollection<DataModel.Category> Categories { get; }
        public ObservableCollection<DataModel.Expense> FilteredExpenses { get; } = [];

        public IRelayCommand SaveCommand { get; }
        public IRelayCommand DeleteCommand { get; }
        public IRelayCommand SelectProbableCategoryCommand { get; }

        public bool HasProbableCategory => !string.IsNullOrEmpty(ProbableCategory);
        public string ErrorMessage
        {
            get => _errorMessage;
            set => SetProperty(ref _errorMessage, value);
        }

        private bool CanDelete => _currentUserId is not null &&
                                  SelectedCategory is not null &&
                                  SelectedExpense is not null &&
                                  SelectedExpense.UserId == _currentUserId &&
                                  SelectedExpense.Category == SelectedCategory.Name;

        public enum ResetFrequencyType { None, Weekly, Monthly }
        private ResetFrequencyType _selectedResetFrequency = ResetFrequencyType.Monthly;
        public ResetFrequencyType SelectedResetFrequency
        {
            get => _selectedResetFrequency;
            set => SetProperty(ref _selectedResetFrequency, value);
        }

        public DataModel.Expense? SelectedExpense
        {
            get => _selectedExpense;
            set
            {
                if (SetProperty(ref _selectedExpense, value))
                    DeleteCommand.NotifyCanExecuteChanged();
            }
        }

        public AddExpenseWindowViewModel(
            LiteDbData db,
            Action updateChart,
            Action updateExpense,
            ObjectId? currentUserId)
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

            SelectProbableCategoryCommand = new RelayCommand(SelectProbableCategory, () => !string.IsNullOrEmpty(ProbableCategory));
            SaveCommand = new RelayCommand(SaveOnClick, CanSave);
            DeleteCommand = new RelayCommand(DeleteOnClick, () => CanDelete);

            PropertyChanged += (_, _) =>
            {
                SaveCommand.NotifyCanExecuteChanged();
                DeleteCommand.NotifyCanExecuteChanged();
                SelectProbableCategoryCommand.NotifyCanExecuteChanged();
            };
        }

        private bool CanSave()
        {
            if (string.IsNullOrWhiteSpace(ExpenseName) || SelectedCategory == null)
                return false;

            if (!decimal.TryParse(ExpenseAmountString, out var sum) || sum <= 0)
                return false;

            return _currentUserId is not null && SelectedCategory.UserId == _currentUserId;
        }

        partial void OnExpenseNameChanged(string? oldValue, string newValue)
        {
            ProbableCategory = _categorizer.GetProbableCategory(newValue);
        }

        partial void OnCategoryTextChanged(string? oldValue, string newValue)
        {
            ProbableCategory = _categorizer.GetProbableCategory(newValue);
        }
        partial void OnSelectedCategoryChanged(DataModel.Category? oldValue, DataModel.Category? newValue)
        {
            FilterExpensesByCategory();
        }

        partial void OnProbableCategoryChanged(string? oldValue, string? newValue)
        {
            OnPropertyChanged(nameof(HasProbableCategory));
        }

        private void SelectProbableCategory()
        {
            var name = ProbableCategory?.Trim();
            if (string.IsNullOrEmpty(name))
                return;

            try
            {
                SelectedCategory = _categorizer.SelectOrCreate(name);
                CategoryText = SelectedCategory?.Name ?? name;
                ProbableCategory = null;
            }
            catch (ArgumentException)
            {
                ErrorMessage = $"Невалидное имя категории: «{name}»";
            }
        }


        private void SaveOnClick()
        {
            ErrorMessage = string.Empty;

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
                Category = SelectedCategory!.Name,
                ColorHex = SelectedCategory!.ColorHex,
                Deadline = SelectedDeadline.HasValue
                    ? new DateTimeOffset(
                        SelectedDeadline.Value.Date.AddDays(1).AddTicks(-1),
                        TimeZoneInfo.Local.GetUtcOffset(SelectedDeadline.Value.Date))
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
                Category = SelectedCategory!.Name,
                Type = "Расход",
                Description = "Добавлен расход"
            });

            _updateChart.Invoke();
            _updateExpense.Invoke();
            _window?.Close();
        }

        private void DeleteOnClick()
        {
            if (!CanDelete) return;

            _db.DeleteExpense(SelectedExpense!.Id);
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

        private void FilterExpensesByCategory()
        {
            SelectedExpense = null;
            FilteredExpenses.Clear();
            if (SelectedCategory == null) return;
            var list = _db.GetAllExpenses().Where(e => _currentUserId is not null && e.UserId == _currentUserId && e.Category == SelectedCategory.Name);
            foreach (var exp in list)
                FilteredExpenses.Add(exp);
        }

        public void SetWindow(Window window)
        {
            _window = window;
        }
    }
}
