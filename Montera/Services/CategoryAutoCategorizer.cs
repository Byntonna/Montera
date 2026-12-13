using System;
using System.Collections.ObjectModel;
using System.Linq;
using LiteDB;
using Montera.Data;
using Montera.Models;

namespace Montera.Services
{
    public class CategoryAutoCategorizer
    {
        private readonly LiteDbData _db;
        private readonly ObjectId _userId;
        private readonly ObservableCollection<DataModel.Category> _categories;

        public CategoryAutoCategorizer(
            LiteDbData db,
            ObjectId userId,
            ObservableCollection<DataModel.Category> categories)
        {
            _db = db;
            _userId = userId;
            _categories = categories;
        }

        public string? GetProbableCategory(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return null;

            var lower = text.ToLowerInvariant();
            var match = CategoryKeywords.Map
                .FirstOrDefault(kvp => kvp.Value.Any(kw => lower.Contains(kw)));
            return string.IsNullOrEmpty(match.Key) ? null : match.Key;
        }

        public DataModel.Category SelectOrCreate(string categoryName)
        {
            if (string.IsNullOrWhiteSpace(categoryName))
                throw new ArgumentException(nameof(categoryName));

            // 1. есть ли уже объект в коллекции ItemsSource?
            var existingInMemory = _categories.FirstOrDefault(
                c => c.Name.Equals(categoryName, StringComparison.OrdinalIgnoreCase));
            if (existingInMemory != null)
                return existingInMemory;

            // 2. есть ли категория в БД?
            if (_db.CategoryExists(categoryName, _userId))
            {
                var dbCat = _db.GetAllCategories()
                               .First(c => c.UserId == _userId && c.Name == categoryName);

                // обязательно добавляем в ObservableCollection,
                // чтобы ComboBox видел эту запись и мог выбрать её
                _categories.Add(dbCat);
                return dbCat;
            }

            // 3. иначе создаём новую
            var rnd = new Random();
            var newCat = new DataModel.Category
            {
                Name     = categoryName,
                ColorHex = $"#{rnd.Next(0x1000000):X6}",
                UserId   = _userId
            };
            _db.InsertCategory(newCat);
            _categories.Add(newCat);
            return newCat;
        }
    }
}
