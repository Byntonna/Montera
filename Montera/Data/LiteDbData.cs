using System.Collections.Generic;
using System.IO;
using System.Linq;
using LiteDB;
using Montera.Models;

namespace Montera.Data;

public class LiteDbData
{
    private readonly string _databasePath;

    public LiteDbData()
    {
        _databasePath = "Data.db";
        
        InitializeDatabase();
    }
    
    private void InitializeDatabase()
    {
        if (!File.Exists(_databasePath)) // Проверяем, существует ли файл базы данных
        {
            // Если файл БД не существует, создаем его
            using (var db = new LiteDatabase(_databasePath))
            {
                // Инициализируем коллекции и их индексы
                var users = db.GetCollection<DataModel.User>("users");
                users.EnsureIndex(x => x.Name); // Убеждаемся, что индекс на поле Name существует
                
                var goals = db.GetCollection<DataModel.Goal>("goals");
                goals.EnsureIndex(x => x.Name);

                var transactions = db.GetCollection<DataModel.Transaction>("transactions");
                transactions.EnsureIndex(x => x.Date);

                var categories = db.GetCollection<DataModel.Category>("categories");
                categories.EnsureIndex(x => x.Name);

                // Здесь вы можете вставить стартовые данные, если необходимо.
            }
        }
    }
    
    // Работа с коллекцией пользователей
    public void InsertUser(DataModel.User user)
    {
        using (var db = new LiteDatabase(_databasePath))
        {
            var users = db.GetCollection<DataModel.User>("users");
        
            // Убедитесь, что индекс на `Name` существует
            users.EnsureIndex(x => x.Name);
        
            users.Insert(user); // Вставка пользователя
        }
    }

    public List<DataModel.User> GetAllUsers()
    {
        using (var db = new LiteDatabase(_databasePath))
        {
            var users = db.GetCollection<DataModel.User>("users");
            return users.FindAll().ToList();
        }
    }

    public DataModel.User GetUserById(ObjectId id)
    {
        using (var db = new LiteDatabase(_databasePath))
        {
            var users = db.GetCollection<DataModel.User>("users");
            return users.FindById(id); // Поиск по ID
        }
    }

    public void UpdateUser(DataModel.User user)
    {
        using (var db = new LiteDatabase(_databasePath))
        {
            var users = db.GetCollection<DataModel.User>("users");
            users.Update(user); // Обновление пользователя
        }
    }

    public void DeleteUser(ObjectId id)
    {
        using (var db = new LiteDatabase(_databasePath))
        {
            var users = db.GetCollection<DataModel.User>("users");
            users.Delete(id); // Удаление по ID
        }
    }

    public bool IsUsersEmpty()
    {
        using (var db = new LiteDatabase(_databasePath))
        {
            var users = db.GetCollection<DataModel.User>("users");
            // Возвращаем true, если не найдено ни одной записи
            return users.Count() == 0;
        }
    }

    // Работа с коллекцией целей
    public void InsertGoal(DataModel.Goal goal)
    {
        using (var db = new LiteDatabase(_databasePath))
        {
            var goals = db.GetCollection<DataModel.Goal>("goals");
            goals.Insert(goal);
        }
    }

    public List<DataModel.Goal> GetAllGoals()
    {
        using (var db = new LiteDatabase(_databasePath))
        {
            var goals = db.GetCollection<DataModel.Goal>("goals");
            return goals.FindAll().ToList();
        }
    }

    public DataModel.Goal GetGoalById(ObjectId id)
    {
        using (var db = new LiteDatabase(_databasePath))
        {
            var goals = db.GetCollection<DataModel.Goal>("goals");
            return goals.FindById(id);
        }
    }

    public void UpdateGoal(DataModel.Goal goal)
    {
        using (var db = new LiteDatabase(_databasePath))
        {
            var goals = db.GetCollection<DataModel.Goal>("goals");
            goals.Update(goal);
        }
    }

    public void DeleteGoal(ObjectId id)
    {
        using (var db = new LiteDatabase(_databasePath))
        {
            var goals = db.GetCollection<DataModel.Goal>("goals");
            goals.Delete(id);
        }
    }

    // Работа с транзакциями
    public void InsertTransaction(DataModel.Transaction transaction)
    {
        using (var db = new LiteDatabase(_databasePath))
        {
            var transactions = db.GetCollection<DataModel.Transaction>("transactions");
            transactions.Insert(transaction);
        }
    }

    public List<DataModel.Transaction> GetAllTransactions()
    {
        using (var db = new LiteDatabase(_databasePath))
        {
            var transactions = db.GetCollection<DataModel.Transaction>("transactions");
            return transactions.FindAll().ToList();
        }
    }

    public DataModel.Transaction GetTransactionById(ObjectId id)
    {
        using (var db = new LiteDatabase(_databasePath))
        {
            var transactions = db.GetCollection<DataModel.Transaction>("transactions");
            return transactions.FindById(id);
        }
    }

    public void UpdateTransaction(DataModel.Transaction transaction)
    {
        using (var db = new LiteDatabase(_databasePath))
        {
            var transactions = db.GetCollection<DataModel.Transaction>("transactions");
            transactions.Update(transaction);
        }
    }

    public void DeleteTransaction(ObjectId id)
    {
        using (var db = new LiteDatabase(_databasePath))
        {
            var transactions = db.GetCollection<DataModel.Transaction>("transactions");
            transactions.Delete(id);
        }
    }

    // Работа с категориями
    public void InsertCategory(DataModel.Category category)
    {
        using (var db = new LiteDatabase(_databasePath))
        {
            var categories = db.GetCollection<DataModel.Category>("categories");
            categories.Insert(category);
        }
    }

    public List<DataModel.Category> GetAllCategories()
    {
        using (var db = new LiteDatabase(_databasePath))
        {
            var categories = db.GetCollection<DataModel.Category>("categories");
            return categories.FindAll().ToList();
        }
    }

    public DataModel.Category GetCategoryById(ObjectId id)
    {
        using (var db = new LiteDatabase(_databasePath))
        {
            var categories = db.GetCollection<DataModel.Category>("categories");
            return categories.FindById(id);
        }
    }

    public void UpdateCategory(DataModel.Category category)
    {
        using (var db = new LiteDatabase(_databasePath))
        {
            var categories = db.GetCollection<DataModel.Category>("categories");
            categories.Update(category);
        }
    }

    public void DeleteCategory(ObjectId id)
    {
        using (var db = new LiteDatabase(_databasePath))
        {
            var categories = db.GetCollection<DataModel.Category>("categories");
            categories.Delete(id);
        }
    }
    
    public void SaveFileToStorage(int fileId, string filePath)
    {
        using (var db = new LiteDatabase(_databasePath))
        {
            var storage = db.GetStorage<int>();
            storage.Upload(fileId, filePath, File.OpenRead(filePath));
        }
    }
    
    public void ReadFileFromStorage(int fileId, string targetPath)
    {
        using (var db = new LiteDatabase(_databasePath))
        {
            var storage = db.GetStorage<int>();
            using (var fileStream = storage.OpenRead(fileId))
            using (var targetFile = File.Create(targetPath))
            {
                fileStream.CopyTo(targetFile);
            }
        }
    }
}