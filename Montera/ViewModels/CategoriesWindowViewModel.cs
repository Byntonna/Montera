using System.Collections.ObjectModel;
using System.Linq;
using LiteDB;
using Montera.Data;
using Montera.Models;
using Montera.Views;

namespace Montera.ViewModels;

public class CategoriesWindowViewModel(LiteDbData db) : ViewModelBase
{
    public ObjectId CurrentUserId { get; }
    public ObservableCollection<DataModel.Category> Categories { get; set; }

    public CategoriesWindowViewModel(LiteDbData db, ObjectId currentUserId) : this(db)
    {
        CurrentUserId = currentUserId;
        // Фильтруем категории по UserId
        Categories = new ObservableCollection<DataModel.Category>(
            db.GetAllCategories().Where(c => c.UserId == currentUserId)
        );
    }
}