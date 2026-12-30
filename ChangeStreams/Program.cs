using MongoDB.Bson;
using MongoDB.Driver;

var connectionString = "mongodb://localhost:27017/";
var client = new MongoClient(connectionString);
var database = client.GetDatabase("playground");
var orders = database.GetCollection<BsonDocument>("orders");

using var cursor = await orders.WatchAsync();

Console.WriteLine("Listening for order changes...");

await cursor.ForEachAsync(change =>
{
    if (change.OperationType == ChangeStreamOperationType.Insert)
    {
        var order = change.FullDocument;

        Console.WriteLine(
            $"New order for pizzeria {order["pizzeriaId"]}: " +
            $"${order["total"]}");
    }
});