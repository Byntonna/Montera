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
    public partial class AddIncomeWindowViewModel : ObservableObject
    {
        private Window? _window;
        private readonly LiteDbData _db;
        private readonly Action _updateChart;
        private readonly Action _updateIncome;
        private readonly CategoryAutoCategorizer _categorizer;

        [ObservableProperty]
        private string _incomeName = string.Empty;

        [ObservableProperty]
        private string _incomeAmountString = string.Empty;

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
        private DataModel.Income? _selectedIncome;
        private readonly ObjectId? _currentUserId;

        public ObservableCollection<DataModel.Category> Categories { get; }
        public ObservableCollection<DataModel.Income> FilteredIncomes { get; } = new();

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
                                  SelectedIncome is not null &&
                                  SelectedIncome.UserId == _currentUserId &&
                                  SelectedIncome.Category == SelectedCategory.Name;

        public enum ResetFrequencyType { None, Weekly, Monthly }

        private ResetFrequencyType _selectedResetFrequency = ResetFrequencyType.Monthly;
        public ResetFrequencyType SelectedResetFrequency
        {
            get => _selectedResetFrequency;
            set => SetProperty(ref _selectedResetFrequency, value);
        }

        public DataModel.Income? SelectedIncome
        {
            get => _selectedIncome;
            set
            {
                if (SetProperty(ref _selectedIncome, value))
                    DeleteCommand.NotifyCanExecuteChanged();
            }
        }

        public AddIncomeWindowViewModel(
            LiteDbData db,
            Action updateChart,
            Action updateIncome,
            ObjectId? currentUserId)
        {
            _db = db;
            _updateChart = updateChart;
            _updateIncome = updateIncome;
            _currentUserId = currentUserId;

            Categories = new ObservableCollection<DataModel.Category>(
                _db.GetAllCategories()
                   .Where(c => c.UserId == (_currentUserId ?? ObjectId.Empty))
            );

            _categorizer = new CategoryAutoCategorizer(
                _db,
                _currentUserId ?? ObjectId.Empty,
                Categories
            );

            SelectProbableCategoryCommand = new RelayCommand(
                SelectProbableCategory,
                () => !string.IsNullOrEmpty(ProbableCategory)
            );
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
            if (string.IsNullOrWhiteSpace(IncomeName) || SelectedCategory == null)
                return false;

            if (!decimal.TryParse(IncomeAmountString, out var sum) || sum <= 0)
                return false;

            return _currentUserId is not null && SelectedCategory.UserId == _currentUserId;
        }

        partial void OnIncomeNameChanged(string? oldValue, string newValue)
            => ProbableCategory = _categorizer.GetProbableCategory(newValue);

        partial void OnCategoryTextChanged(string? oldValue, string newValue)
            => ProbableCategory = _categorizer.GetProbableCategory(newValue);

        partial void OnSelectedCategoryChanged(DataModel.Category? oldValue, DataModel.Category? newValue)
            => FilterIncomesByCategory();

        partial void OnProbableCategoryChanged(string? oldValue, string? newValue)
            => OnPropertyChanged(nameof(HasProbableCategory));

        private void SelectProbableCategory()
        {
            var name = ProbableCategory?.Trim();
            if (string.IsNullOrEmpty(name)) return;

            try
            {
                SelectedCategory = _categorizer.SelectOrCreate(name);
                CategoryText = SelectedCategory.Name;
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

            if (!decimal.TryParse(IncomeAmountString, out var parsedAmount) || parsedAmount <= 0)
            {
                ErrorMessage = "Некорректная сумма";
                return;
            }

            var income = new DataModel.Income
            {
                UserId = _currentUserId,
                Name = IncomeName,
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
                    income.IsRegularMonthly = true;
                    break;
                case ResetFrequencyType.Weekly:
                    income.IsRegularWeekly = true;
                    break;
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

        private void DeleteOnClick()
        {
            if (!CanDelete) return;

            _db.DeleteIncome(SelectedIncome!.Id);
            _db.InsertTransaction(new DataModel.Transaction
            {
                UserId = _currentUserId ?? ObjectId.Empty,
                Date = DateTime.Now,
                Amount = SelectedIncome.Amount,
                Category = SelectedCategory!.Name,
                Type = "Доход",
                Description = "Удален доход"
            });

            _updateChart.Invoke();
            _updateIncome.Invoke();
            _window?.Close();
        }

        private void FilterIncomesByCategory()
        {
            SelectedIncome = null;
            FilteredIncomes.Clear();
            if (SelectedCategory == null) return;

            var list = _db.GetAllIncomes()
                          .Where(i => _currentUserId is not null && i.UserId == _currentUserId && i.Category == SelectedCategory.Name);
            foreach (var inc in list)
                FilteredIncomes.Add(inc);
        }

        public void SetWindow(Window window)
            => _window = window;
    }
}