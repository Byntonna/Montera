using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using LiteDB;
using Montera.Data;
using Montera.Models;
using Montera.ViewModels;

namespace Montera.Views;

public partial class CategoriesWindow : Window
{
    private readonly LiteDbData _db;
    private readonly CategoriesWindowViewModel _viewModel;
    private ObjectId CurrentUserId;
    public CategoriesWindow(LiteDbData db, ObjectId currentUserId)
    {
        InitializeComponent();
        _db = db;
        CurrentUserId = currentUserId;
        _viewModel = new CategoriesWindowViewModel(db, CurrentUserId);
        DataContext = _viewModel;
        
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
        {
            this.Background = new SolidColorBrush(Color.Parse("#1C1C1C"));
        }
    }

    private static string ToHex(Color color)
    {
        return $"#{color.A:X2}{color.R:X2}{color.G:X2}{color.B:X2}";
    }

    private void AddCategory(object? sender, RoutedEventArgs e)
    {
        var categoryName = this.FindControl<TextBox>("CategoryName")?.Text;
        var categoryColor = this.FindControl<ColorPicker>("ColorPicker")!.Color;
        var errorMessage = this.FindControl<TextBlock>("ErrorMessage");

        if (!string.IsNullOrWhiteSpace(categoryName))
        {
            categoryName = char.ToUpper(categoryName[0]) + categoryName.Substring(1).ToLower();

            if (_db.CategoryExists(categoryName))
            {
                if (errorMessage != null)
                {
                    errorMessage.Text = "Категория с таким названием уже существует";
                    errorMessage.IsVisible = true;

                    Task.Run(async () =>
                    {
                        await Task.Delay(3000);
                        Dispatcher.UIThread.Post(() =>
                        {
                            errorMessage.IsVisible = false;
                        });
                    });
                }
            }
            else
            {
                var newCategory = new DataModel.Category()
                {
                    Name = categoryName,
                    ColorHex = ToHex(categoryColor),
                    UserId = CurrentUserId
                };
                _db.InsertCategory(newCategory);
                _viewModel.Categories.Add(newCategory);

                // Найти TextBlock и показать сообщение
                var successMessage = this.FindControl<TextBlock>("SuccessMessage");
                if (successMessage != null)
                {
                    successMessage.IsVisible = true;

                    // Скрыть сообщение через 3 секунды
                    Task.Run(async () =>
                    {
                        await Task.Delay(3000);
                        Dispatcher.UIThread.Post(() => { SuccessMessage.IsVisible = false; });
                    });
                }
            }
        }
        else
        {
            if (errorMessage == null) return;
            errorMessage.Text = "Категория не может быть безымянной";
            errorMessage.IsVisible = true;
        }
    }

    private void DeleteCategory(object? sender, RoutedEventArgs e)
    {
        if (this.FindControl<ComboBox>("CategoriesComboBox")?.SelectedItem is DataModel.Category selectedCategory)
        {
            Debug.WriteLine("Выбранная категория: " + selectedCategory.Name);
            var categoryName = selectedCategory.Name;
            var categoryId = _db.GetCategoryByName(categoryName);

            _db.DeleteCategory(categoryId);
            _viewModel.Categories.Remove(selectedCategory);

            var allExpenses = _db.GetAllExpenses().Where(e => e.UserId == CurrentUserId);
            foreach (var expense in allExpenses)
            {
                if (expense.Category == categoryName)
                {
                    _db.DeleteExpense(expense.Id);
                }
            }

            var allIncomes = _db.GetAllIncomes().Where(e => e.UserId == CurrentUserId);
            foreach (var income in allIncomes)
            {
                if (income.Category == categoryName)
                {
                    _db.DeleteIncome(income.Id);
                }
            }

            var successMessage = this.FindControl<TextBlock>("DeleteSuccessMessage");
            if (successMessage != null)
            {
                successMessage.IsVisible = true;

                Task.Run(async () =>
                {
                    await Task.Delay(3000);
                    Dispatcher.UIThread.Post(() =>
                    {
                        successMessage.IsVisible = false;
                    });
                });
            }
        }
        else
        {
            Debug.WriteLine("Категория не выбрана.");
        }
    }
}