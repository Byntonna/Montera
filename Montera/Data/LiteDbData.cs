using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using LiteDB;
using Montera.Models;
using Montera.ViewModels;

namespace Montera.Data;

public class LiteDbData
{
    private readonly string _databasePath;
    private static readonly Lock DbLock = new Lock();

    public LiteDbData()
    {
        _databasePath = "Data.db";
        
        InitializeDatabase();
    }
    
    private void InitializeDatabase()
    {
        if (!File.Exists(_databasePath))
        {
            using var db = new LiteDatabase(_databasePath);
            var users = db.GetCollection<DataModel.User>("users");
            users.EnsureIndex(x => x.Name);
                
            var goals = db.GetCollection<DataModel.Goal>("goals");
            goals.EnsureIndex(x => x.Name);

            var transactions = db.GetCollection<DataModel.Transaction>("transactions");
            transactions.EnsureIndex(x => x.Date);

            var categories = db.GetCollection<DataModel.Category>("categories");
            categories.EnsureIndex(x => x.Name);
                
            var expenses = db.GetCollection<DataModel.Expense>("expenses");
            expenses.EnsureIndex(x => x.Name);

            var incomes = db.GetCollection<DataModel.Income>("incomes");
            incomes.EnsureIndex(x => x.Name);
        }
    }

    public void InsertUser(DataModel.User user)
    {
        using var db = new LiteDatabase(_databasePath);
        var users = db.GetCollection<DataModel.User>("users");

        users.EnsureIndex(x => x.Name);
        
        users.Insert(user);
    }

    public List<DataModel.User> GetAllUsers()
    {
        using var db = new LiteDatabase(_databasePath);
        var users = db.GetCollection<DataModel.User>("users");
        return users.FindAll().ToList();
    }

    public DataModel.User GetUserById(ObjectId id)
    {
        using var db = new LiteDatabase(_databasePath);
        var users = db.GetCollection<DataModel.User>("users");
        return users.FindById(id);
    }

    public void UpdateUser(DataModel.User user)
    {
        using var db = new LiteDatabase(_databasePath);
        var users = db.GetCollection<DataModel.User>("users");
        users.Update(user);
    }

    public void DeleteUser(ObjectId id)
    {
        using var db = new LiteDatabase(_databasePath);
        var users = db.GetCollection<DataModel.User>("users");
        users.Delete(id);
    }

    public bool IsUsersEmpty()
    {
        using var db = new LiteDatabase(_databasePath);
        var users = db.GetCollection<DataModel.User>("users");
        return users.Count() == 0;
    }

    public void InsertGoal(DataModel.Goal goal)
    {
        using var db = new LiteDatabase(_databasePath);
        var goals = db.GetCollection<DataModel.Goal>("goals");
        goals.Insert(goal);
    }

    public List<DataModel.Goal> GetAllGoals()
    {
        using var db = new LiteDatabase(_databasePath);
        var goals = db.GetCollection<DataModel.Goal>("goals");
        return goals.FindAll().ToList();
    }

    public DataModel.Goal GetGoalById(ObjectId id)
    {
        using var db = new LiteDatabase(_databasePath);
        var goals = db.GetCollection<DataModel.Goal>("goals");
        return goals.FindById(id);
    }

    public void UpdateGoal(DataModel.Goal goal)
    {
        using var db = new LiteDatabase(_databasePath);
        var goals = db.GetCollection<DataModel.Goal>("goals");
        goals.Update(goal);
    }

    public void DeleteGoal(ObjectId id)
    {
        using var db = new LiteDatabase(_databasePath);
        var goals = db.GetCollection<DataModel.Goal>("goals");
        goals.Delete(id);
    }

    public void InsertTransaction(DataModel.Transaction transaction)
    {
        lock (DbLock)
        {
            using var db = new LiteDatabase(_databasePath);
            var transactions = db.GetCollection<DataModel.Transaction>("transactions");
            transactions.Insert(transaction);
        }
    }

    public List<DataModel.Transaction> GetAllTransactions()
    {
        using var db = new LiteDatabase(_databasePath);
        var transactions = db.GetCollection<DataModel.Transaction>("transactions");
        return transactions.FindAll().ToList();
    }

    public void DeleteTransactionsByUser(ObjectId userId)
    {
        using var db = new LiteDatabase(_databasePath);
        var transactions = db.GetCollection<DataModel.Transaction>("transactions");
        transactions.DeleteMany(t => t.UserId == userId);
    }

    public void UpdateTransaction(DataModel.Transaction transaction)
    {
        using var db = new LiteDatabase(_databasePath);
        var transactions = db.GetCollection<DataModel.Transaction>("transactions");
        transactions.Update(transaction);
    }

    public void DeleteTransaction(ObjectId id)
    {
        using var db = new LiteDatabase(_databasePath);
        var transactions = db.GetCollection<DataModel.Transaction>("transactions");
        transactions.Delete(id);
    }

    public void InsertCategory(DataModel.Category category)
    {
        using var db = new LiteDatabase(_databasePath);
        var categories = db.GetCollection<DataModel.Category>("categories");
        categories.Insert(category);
    }

    public List<DataModel.Category> GetAllCategories()
    {
        using var db = new LiteDatabase(_databasePath);
        var categories = db.GetCollection<DataModel.Category>("categories");
        return categories.FindAll().ToList();
    }
    
    public bool CategoryExists(string categoryName)
    {
        using var db = new LiteDatabase(_databasePath);
        var categories = db.GetCollection<DataModel.Category>("categories");
        return categories.Exists(c => c.Name == categoryName);
    }

    public ObjectId GetCategoryByName(string categoryName)
    {
        using var db = new LiteDatabase(_databasePath);
        var categories = db.GetCollection<DataModel.Category>("categories");
        var category = categories.FindOne(c => c.Name == categoryName);
        return category?.Id ?? ObjectId.Empty;
    }

    public void UpdateCategory(DataModel.Category category)
    {
        using var db = new LiteDatabase(_databasePath);
        var categories = db.GetCollection<DataModel.Category>("categories");
        categories.Update(category);
    }

    public void DeleteCategory(ObjectId id)
    {
        using var db = new LiteDatabase(_databasePath);
        var categories = db.GetCollection<DataModel.Category>("categories");
        categories.Delete(id);
    }
    
    public void SaveFileToStorage(int fileId, string filePath)
    {
        using var db = new LiteDatabase(_databasePath);
        var storage = db.GetStorage<int>();
        storage.Upload(fileId, filePath, File.OpenRead(filePath));
    }
    
    public void ReadFileFromStorage(int fileId, string targetPath)
    {
        using var db = new LiteDatabase(_databasePath);
        var storage = db.GetStorage<int>();
        using var fileStream = storage.OpenRead(fileId);
        using var targetFile = File.Create(targetPath);
        fileStream.CopyTo(targetFile);
    }

    public Task UpdateBalance(decimal newBalance, ObjectId userId)
    {
        lock (DbLock)
        {
            using var db = new LiteDatabase(_databasePath);
            var users = db.GetCollection<DataModel.User>("users");
            var currentUser = users.FindOne(x => x.Id == userId);

            if (currentUser != null)
            {
                if (currentUser.Id.Equals(ObjectId.Empty))
                {
                    currentUser.Id = ObjectId.NewObjectId();
                }
                currentUser.Balance = newBalance;
                if (!users.Update(currentUser))
                {
                    users.Insert(currentUser);
                }
            }
            else throw new Exception("Пользователь не найден");
        }
        return Task.CompletedTask;
    }

    public decimal GetCurrentBalance(ObjectId currentUserId)
    {
        using var db = new LiteDatabase(_databasePath);
        var users = db.GetCollection<DataModel.User>("users");
        var currentUser = users.FindOne(x => x.Id == currentUserId);

        if (currentUser != null) return currentUser.Balance;
        else throw new Exception($"Пользователь ({currentUser}) не найден");
    }

    public void InsertExpense(DataModel.Expense expense)
    {
        using var db = new LiteDatabase(_databasePath);
        var expenses = db.GetCollection<DataModel.Expense>("expenses");
        expenses.Insert(expense);
    }
    
    public List<DataModel.Expense> GetAllExpenses()
    {
        using var db = new LiteDatabase(_databasePath);
        var expenses = db.GetCollection<DataModel.Expense>("expenses");
        return expenses.FindAll().ToList();
    }

    public void DeleteExpense(ObjectId id)
    {
        using var db = new LiteDatabase(_databasePath);
        var expenses = db.GetCollection<DataModel.Expense>("expenses");
        expenses.Delete(id);
    }
    
    public void UpdateExpense(DataModel.Expense expense)
    {
        using var db = new LiteDatabase(_databasePath);
        var expenses = db.GetCollection<DataModel.Expense>("expenses");
        expenses.Update(expense);
    }
    
    public void InsertIncome(DataModel.Income income)
    {
        using var db = new LiteDatabase(_databasePath);
        var incomes = db.GetCollection<DataModel.Income>("incomes");
        incomes.Insert(income);
    }
    
    public void UpdateIncome(DataModel.Income income)
    {
        using var db = new LiteDatabase(_databasePath);
        var incomes = db.GetCollection<DataModel.Income>("incomes");
        incomes.Update(income);
    }
    
    public List<DataModel.Income> GetAllIncomes()
    {
        using var db = new LiteDatabase(_databasePath);
        var incomes = db.GetCollection<DataModel.Income>("incomes");
        return incomes.FindAll().ToList();
    }

    public void DeleteIncome(ObjectId id)
    {
        using var db = new LiteDatabase(_databasePath);
        var incomes = db.GetCollection<DataModel.Income>("incomes");
        incomes.Delete(id);
    }

    public void DeleteDatabase()
    {
        lock (DbLock)
        {
            if (!File.Exists(_databasePath)) return;
            File.Delete(_databasePath);
            AppSettingsManager.DeleteSettings();
        }
    }
}