using eCommerce.DAL.Entities;
using eCommerce.DAL.Settings;
using Microsoft.Extensions.Options;
using MongoDB.Driver;

namespace eCommerce.DAL.Contexts;

/// <summary>
/// Provides access to the MongoDB database and its collections, using
/// connection settings resolved from <see cref="MongoDbSettings"/>.
/// </summary>
public class MongoDbContext
{
    private readonly IMongoDatabase _database;
    private readonly MongoDbSettings _settings;

    public MongoDbContext(IOptions<MongoDbSettings> settings)
    {
        _settings = settings.Value;
        var client = new MongoClient(_settings.ConnectionString);
        _database = client.GetDatabase(_settings.DatabaseName);
    }

    public IMongoDatabase Database => _database;

    /// <summary>
    /// Gets the MongoDB collection containing <see cref="Order"/> documents.
    /// </summary>
    public IMongoCollection<Order> Orders => _database.GetCollection<Order>(_settings.OrdersCollectionName);
}