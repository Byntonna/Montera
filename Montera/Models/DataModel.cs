using System;
using System.Collections.Generic;
using LiteDB;

namespace Montera.Models;

public class DataModel
{
    public class User
    {
        [BsonId]
        public ObjectId Id { get; set; }
    
        [BsonField("name")]
        public string Name { get; set; }
        
        public decimal Balance { get; set; }
    
        public List<Goal> Goals { get; set; }
        public List<Transaction> Transactions { get; set; }
    }

    public class Goal
    {
        [BsonId]
        public ObjectId Id { get; set; }
        public string Name { get; set; }
        public decimal Amount { get; set; }
        public string Description { get; set; }
        
        public DateTime Date { get; set; }
        public ObjectId UserId { get; set; }
    }

    public class Transaction
    {
        [BsonId]
        public ObjectId Id { get; set; }
        public DateTime Date { get; set; }
        public decimal Amount { get; set; }
        public string Category { get; set; }
        public string Type { get; set; } // Доход или расход
        public string Description { get; set; }
        public ObjectId UserId { get; set; } // id пользователя
    }

    public class Category
    {
        [BsonId]
        public ObjectId Id { get; set; }
        public string Name { get; set; }
        public string Type { get; set; } // Доход или расход
    }
}