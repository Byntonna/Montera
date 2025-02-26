using System;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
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
    }

    public class Goal
    {
        [BsonId]
        public ObjectId Id { get; set; }

        public string Name { get; set; }
        public decimal Amount { get; set; }
        public decimal Balance { get; set; }
        public string IconDestination { get; set; }

        public ObjectId? UserId { get; set; }

        [BsonIgnore]
        public Bitmap IconBitmap => new Bitmap(AssetLoader.Open(new Uri(IconDestination)));

        [BsonIgnore]
        public decimal Remain => Amount - Balance;

        [BsonIgnore]
        public decimal Achieved => (Amount == 0) ? 0 : (Balance / Amount);

        [BsonIgnore]
        public bool IsGoalReached => Balance >= Amount;
    }

    public class Transaction
    {
        [BsonId]
        public ObjectId Id { get; set; }
        public DateTime Date { get; set; }
        public decimal Amount { get; set; }
        public string Category { get; set; }
        public string Type { get; set; }
        public string Description { get; set; }
        public ObjectId UserId { get; set; }
    }

    public class Category
    {
        [BsonId]
        public ObjectId Id { get; set; }
        public string Name { get; set; }
        public string ColorHex { get; set; }
        public ObjectId UserId { get; set; }
    }

    public class Expense
    {
        [BsonId]
        public ObjectId Id { get; set; }
        public string Name { get; set; }
        public decimal Amount { get; set; }
        public string Category { get; set; }
        public string ColorHex { get; set; }
        public DateTimeOffset? Deadline { get; set; }
        public bool IsRegularMonthly { get; set; }
        public bool IsRegularWeekly { get; set; }
        public ObjectId UserId { get; set; }
    }

    public class Income
    {
        [BsonId]
        public ObjectId Id { get; set; }
        public string Name { get; set; }
        public decimal Amount { get; set; }
        public string Category { get; set; }
        public string ColorHex { get; set; }
        public DateTimeOffset? Deadline { get; set; }
        public bool IsRegularMonthly { get; set; }
        public bool IsRegularWeekly { get; set; }
        public ObjectId? UserId { get; set; }
    }
}