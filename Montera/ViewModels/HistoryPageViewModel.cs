using System;
using System.Collections.ObjectModel;
using System.Linq;
using LiteDB;
using Montera.Data;
using Montera.Models;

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
}