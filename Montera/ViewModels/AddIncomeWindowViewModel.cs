using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows.Input;
using Avalonia.Controls;
using LiteDB;
using Montera.Data;
using Montera.Models;
using Montera.Services;
using CommunityToolkit.Mvvm.Input;

namespace Montera.ViewModels
{
    public class AddIncomeWindowViewModel : ViewModelBase
    {
        private Window? _window;

        private readonly LiteDbData _db;
        private readonly Action _updateChart;
        private readonly Action _updateIncome;
        private readonly CategoryAutoCategorizer _categorizer;

        private string _incomeName = string.Empty;
        private decimal _incomeAmount;
        private string _errorMessage = string.Empty;
        private DataModel.Category? _selectedCategory;
        private DataModel.Income? _selectedIncome;
        private string _incomeAmountString = string.Empty;
        private ObjectId? _currentUserId;

        private string? _probableCategory;

        public string? ProbableCategory
        {
            get => _probableCategory;
            private set => SetProperty(ref _probableCategory, value);
        }

        public bool HasProbableCategory => !string.IsNullOrEmpty(ProbableCategory);

        public ICommand SelectProbableCategoryCommand { get; }

        public string IncomeAmountString
        {
            get => _incomeAmountString;
            set
            {
                SetProperty(ref _incomeAmountString, value);
                OnPropertyChanged(nameof(CanSave));
            }
        }

        public DataModel.Category? SelectedCategory
        {
            get => _selectedCategory;
            set
            {
                if (!SetProperty(ref _selectedCategory, value))
                    return;

                OnPropertyChanged(nameof(CanSave));
                FilterIncomesByCategory();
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
                if (_selectedResetFrequency == value) return;
                _selectedResetFrequency = value;
                OnPropertyChanged();
            }
        }

        private DateTimeOffset? _selectedDeadline;
        public DateTimeOffset? SelectedDeadline
        {
            get => _selectedDeadline;
            set
            {
                if (_selectedDeadline == value) return;
                _selectedDeadline = value;
                OnPropertyChanged();
            }
        }

        public ObservableCollection<DataModel.Income> FilteredIncomes { get; set; } = new();

        public DataModel.Income? SelectedIncome
        {
            get => _selectedIncome;
            set
            {
                if (SetProperty(ref _selectedIncome, value))
                {
                    OnPropertyChanged(nameof(CanDelete));
                }
            }
        }

        public string IncomeName
        {
            get => _incomeName;
            set
            {
                if (SetProperty(ref _incomeName, value))
                {
                    // Автокатегоризация по названию дохода
                    ProbableCategory = _categorizer.GetProbableCategory(value);
                    OnPropertyChanged(nameof(HasProbableCategory));
                    OnPropertyChanged(nameof(CanSave));
                }
            }
        }

        public decimal IncomeAmount
        {
            get => _incomeAmount;
            set => SetProperty(ref _incomeAmount, value);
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

        public bool CanSave
        {
            get
            {
                if (SelectedCategory == null || string.IsNullOrWhiteSpace(IncomeName))
                    return false;
                return decimal.TryParse(IncomeAmountString, out var amount) && amount > 0;
            }
        }

        public bool CanDelete => SelectedCategory != null && SelectedIncome != null;

        public AddIncomeWindowViewModel(
            LiteDbData db,
            Action updateChart,
            ObjectId? currentUserId,
            Action updateIncome)
        {
            _db = db;
            _updateChart = updateChart;
            _updateIncome = updateIncome;
            _currentUserId = currentUserId;

            Categories = new ObservableCollection<DataModel.Category>(
                _db.GetAllCategories()
                   .Where(c => c.UserId == (_currentUserId ?? ObjectId.Empty))
            );

            // Инициализация автокатегорайзера
            _categorizer = new CategoryAutoCategorizer(
                _db,
                _currentUserId ?? ObjectId.Empty,
                Categories
            );

            // Команда выбора вероятной категории
            SelectProbableCategoryCommand = new RelayCommand(SelectProbableCategory);
        }

        public void SaveOnClick()
        {
            if (SelectedCategory != null && !string.IsNullOrWhiteSpace(IncomeName))
            {
                if (string.IsNullOrWhiteSpace(IncomeAmountString)
                    || !decimal.TryParse(IncomeAmountString, out var parsedAmount)
                    || parsedAmount <= 0)
                {
                    ErrorMessage = "Некорректная сумма";
                    return;
                }

                var income = new DataModel.Income
                {
                    UserId = _currentUserId,
                    Name = IncomeName,
                    Amount = parsedAmount,
                    Category = SelectedCategory.Name,
                    ColorHex = SelectedCategory.ColorHex,
                    Deadline = SelectedDeadline.HasValue
                        ? new DateTimeOffset(
                              SelectedDeadline.Value.Date.AddDays(1).AddTicks(-1),
                              TimeZoneInfo.Local.GetUtcOffset(SelectedDeadline.Value.Date)
                          )
                        : null
                };

                switch (SelectedResetFrequency)
                {
                    case ResetFrequencyType.Monthly:
                        income.IsRegularMonthly = true;
                        break;
                    case ResetFrequencyType.Weekly:
                        income.IsRegularWeekly = true;
                        break;
                    case ResetFrequencyType.None:
                        break;
                    default:
                        throw new ArgumentOutOfRangeException();
                }

                _db.InsertIncome(income);
                _db.InsertTransaction(new DataModel.Transaction
                {
                    UserId = _currentUserId ?? ObjectId.Empty,
                    Date = DateTime.Now,
                    Amount = parsedAmount,
                    Category = SelectedCategory.Name,
                    Type = "Доход",
                    Description = "Добавлен доход"
                });

                _updateChart.Invoke();
                _updateIncome.Invoke();
                _window?.Close();
            }
            else if (SelectedCategory == null)
            {
                ErrorMessage = "Не выбрана категория";
            }
            else
            {
                ErrorMessage = "Название дохода не может быть пустым";
            }
        }

        public void DeleteOnClick()
        {
            if (SelectedIncome != null)
            {
                _db.DeleteIncome(SelectedIncome.Id);
                if (SelectedCategory != null)
                    _db.InsertTransaction(new DataModel.Transaction
                    {
                        UserId = _currentUserId ?? ObjectId.Empty,
                        Date = DateTime.Now,
                        Category = SelectedCategory.Name,
                        Type = "Доход",
                        Description = "Удален доход"
                    });

                _updateChart.Invoke();
                _updateIncome.Invoke();
                _window?.Close();
            }
            else if (SelectedCategory != null)
                DeleteErrorMessage = "Доход не выбран";
            else
                DeleteErrorMessage = "Категория не выбрана";
        }

        private void FilterIncomesByCategory()
        {
            FilteredIncomes.Clear();

            if (SelectedCategory == null)
                return;

            var incomes = _db.GetAllIncomes()
                .Where(exp => exp.Category == SelectedCategory.Name)
                .ToList();

            foreach (var income in incomes)
                FilteredIncomes.Add(income);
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
}
