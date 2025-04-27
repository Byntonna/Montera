using System;
using System.Collections.ObjectModel;
using System.Linq;
using LiteDB;
using Montera.Data;
using Montera.Models;
using Avalonia;
using Avalonia.Platform.Storage;
using System.Globalization;
using System.IO;
using System.Text;
using Avalonia.Controls.ApplicationLifetimes;

namespace Montera.ViewModels;

public class HistoryPageViewModel : ViewModelBase
{
    private readonly LiteDbData _db;
    private readonly ObjectId? _currentUserId;
    
    public ObservableCollection<DataModel.Transaction> Transactions { get; }
    
    public HistoryPageViewModel(LiteDbData db, ObjectId? currentUserId)
    {
        _db = db;
        _currentUserId = currentUserId;

        var allTransactions = _db.GetAllTransactions();

        allTransactions = allTransactions
                .Where(t => t.UserId == _currentUserId)
                .ToList();
        
        var transactions = allTransactions
            .OrderByDescending(t => t.Date)
            .Select(t => new TransactionViewModel
            {
                Date        = t.Date,
                Amount      = t.Amount,
                Category    = t.Category,
                Type        = t.Type,
                Description = t.Description
            });

        Transactions = new ObservableCollection<DataModel.Transaction>(
            transactions.Select(tv => new DataModel.Transaction
            {
                Date        = tv.Date,
                Amount      = tv.Amount,
                Category    = tv.Category,
                Type        = tv.Type,
                Description = tv.Description,
                UserId      = _currentUserId ?? ObjectId.Empty
            })
        );
    }

    private class TransactionViewModel
    {
        public DateTime Date { get; init; }
        public decimal Amount { get; init; }
        public string Category { get; init; }
        public string Type { get; init; }
        public string Description { get; init; }
    }

    public void ClearHistory()
    {
        if (_currentUserId != null)
        {
            var transactionsToRemove = Transactions.Where(e => e.UserId == _currentUserId).ToList();
            foreach (var tx in transactionsToRemove)
            {
                Transactions.Remove(tx);
            }
            
            _db.DeleteTransactionsByUser(_currentUserId);
            return;
        }

        var userTransactions = Transactions.ToList();
        foreach (var tx in userTransactions)
        {
            Transactions.Remove(tx);
            _db.DeleteTransaction(tx.Id);
        }
    }

    public async void ExportHistory()
    {
        var mainWindow = (Application.Current?.ApplicationLifetime 
            as IClassicDesktopStyleApplicationLifetime)?.MainWindow;
        if (mainWindow is null) return;
    
        var file = await mainWindow.StorageProvider.SaveFilePickerAsync(
            new FilePickerSaveOptions
            {
                Title             = "Сохранить историю операций",
                SuggestedFileName = $"transactions_{DateTime.Now:yyyyMMdd_HHmmss}.csv",
                DefaultExtension  = "csv",
                FileTypeChoices   =
                [
                    new FilePickerFileType("CSV файл") { Patterns = ["*.csv"] }
                ]
            });
    
        if (file is null) return;
    
        await using var stream  = await file.OpenWriteAsync();
        await using var writer        = new StreamWriter(stream, new UTF8Encoding(true));
    
        await writer.WriteLineAsync("Дата;Сумма;Категория;Тип;Описание");
    
        foreach (var tx in Transactions)
        {
            var cells = new[]
            {
                tx.Date.ToString("dd.MM.yyyy HH:mm:ss", CultureInfo.InvariantCulture),
                tx.Amount.ToString("C", CultureInfo.CurrentCulture),
                Escape(tx.Category),
                Escape(tx.Type),
                Escape(tx.Description)
            };
    
            await writer.WriteLineAsync(string.Join(";", cells));
        }

        return;

        static string Escape(string? value)
        {
            if (string.IsNullOrEmpty(value)) return string.Empty;
    
            var needsQuotes = value.Contains(';') || value.Contains('"') || value.Contains('\n');
            return !needsQuotes ? value : $"\"{value.Replace("\"", "\"\"")}\"";
        }
    }
}