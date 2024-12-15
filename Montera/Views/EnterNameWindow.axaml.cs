using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Montera.Data;
using Montera.Models;

namespace Montera.Views;

public partial class EnterNameWindow : Window
{
    private readonly LiteDbData _db;
    
    public EnterNameWindow(LiteDbData db)
    {
        InitializeComponent();
        _db = db;
    }

    private void OnSaveClick(object? sender, RoutedEventArgs e)
    {
        var name = this.FindControl<TextBox>("NameTextBox")?.Text;
        if (!string.IsNullOrWhiteSpace(name))
        {
            _db.InsertUser(new DataModel.User()
            {
                Name = name,
                Goals = new List<DataModel.Goal>(),
                Balance = 0,
                Transactions = new List<DataModel.Transaction>()
            });
            Close();
        }
    }
}