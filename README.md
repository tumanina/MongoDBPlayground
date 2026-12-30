# MongoDB
MongoDB is a NoSQL, document-oriented database that stores data in flexible, JSON-like BSON documents instead of relational tables. It provides a flexible schema, horizontal scalability through sharding, and high availability through replica sets. MongoDB is commonly used in applications that require flexible data models, high performance, and the ability to handle large volumes of unstructured or semi-structured data.

## Data modeling and Design patterns

### Bucket
Groups related records into a single document to reduce the number of documents and improve query efficiency. Useful for time-series data and high-volume events.

Example: Store all orders placed during one hour in a single document.
```
db.orders_by_hour.insert_one({
    pizzeriaId: 101,
    hour: ISODate("2026-12-14T13:00:00Z"),
    orders: [
        { orderId: 1, total: 25.50 },
        { orderId: 2, total: 32.00 }
    ],
    orderCount: 2
});
```

### Subset
Stores frequently accessed data directly in a document while keeping the complete dataset in a separate collection. Reduces document size and improves read performance.

Example: Keep the 10 most recent reviews in the pizzerias collection, while storing all reviews in a separate collection.
```
db.pizzerias.insert_one({
    name: "Pizza Palace",
    recentReviews: [
        { customer: "John", rating: 5 },
        { customer: "Alice", rating: 4 }
    ]
});

db.reviews.insert_one({
    pizzeriaId: 101,
    customer: "Bob",
    rating: 5,
    comment: "Great pizza!"
});
```

### Extended reference
Duplicates frequently accessed fields from a referenced document to avoid expensive $lookup operations. Improves read performance at the cost of data duplication and synchronization.

Example: Store the pizzeria's name and address directly in each order document.
db.orders.insert_one({
    orderId: 1001,
    pizzeriaId: 101,
    pizzeria: {
        name: "Pizza Palace",
        address: "Main Street 10"
    },
    total: 35.00
});

### Compute
Pre-calculates and stores values that would otherwise require expensive or frequent aggregation operations. Reduces computation at read time.

Example: Maintain the total number of orders and average order value in the pizzerias collection.
```
db.pizzerias.insert_one({
    name: "Pizza Palace",
    statistics: {
        totalOrders: 1250,
        averageOrderValue: 28.50
    }
});
```

### Outlier
Handles documents that have significantly more related data than typical documents, preventing unusually large documents from affecting the overall data model.

Example: Store the first 100 reviews in the pizzerias collection, but move additional reviews to the reviews collection.
```
db.pizzerias.insert_one({
    name: "Pizza Palace",
    reviews: [
        // First 100 reviews
    ],
    hasExtraReviews: true
});

db.reviews.insert_one({
    pizzeriaId: 101,
    customer: "Bob",
    rating: 5,
    comment: "Excellent pizza!"
});
```

### Anti-patterns

1. Unbounded Arrays – Storing continuously growing arrays inside documents can lead to document growth, performance degradation, and the 16 MB document size limit. Use separate collections when arrays can grow indefinitely.

2. Massive Documents – Embedding too much data into a single document can increase memory usage and make updates expensive. Split documents or use references when data has independent access patterns.

3. Bloated Documents (Document Versioning) – Keeping multiple versions of a document inside the same document can cause unnecessary document growth and inefficient updates. Store historical versions in a separate collection.

4. Attribute Pattern Misuse – Creating many fields with similar structures (e.g., price_USD, price_EUR, price_GBP) makes schemas harder to maintain and query. Use the Attribute Pattern to store dynamic or repetitive fields as an array of key-value pairs.

5. Excessive $lookup Usage – Frequently joining collections using $lookup can introduce additional query overhead and negatively affect performance. MongoDB is designed around embedding related data when it is frequently accessed together, reducing the need for joins.

## Indexes

An index is a data structure that helps MongoDB find documents without scanning the entire collection. MongoDB uses B-tree-based indexes (specifically, B+ tree-like structures) to efficiently locate documents.

### Single Field Index
What: An index on a single field. It improves queries that filter or sort by that field.

When to use: When a field is frequently used in query filters or sorting.

Example: Find all orders belonging to a particular pizzeria.

```
db.orders.createIndex({ pizzeriaId: 1 });

db.orders.find({ pizzeriaId: 101 });`
```

1 means ascending order, -1 means descending order. Both can support equality queries; direction matters for sorting.

### Compound Index
What: An index containing multiple fields. MongoDB stores index keys in the specified field order.

When to use: When queries frequently filter or sort by combinations of fields.

Example: Find completed orders for a particular pizzeria, sorted by creation date.

```
db.orders.createIndex({
    pizzeriaId: 1,
    status: 1,
    createdAt: -1
});

db.orders.find({
    pizzeriaId: 101,
    status: "Completed"
}).sort({
    createdAt: -1
});
```

Important: Field order matters! Compound indexes follow the ESR guideline:
- Equality — fields used for exact matching.
- Sort — fields used for sorting.
- Range — fields used for range queries.
Also remember the prefix rule: an index on { pizzeriaId: 1, status: 1 } can support queries using pizzeriaId alone, but generally not queries using only status.

### Multikey Index
What: An index created on an array field. MongoDB automatically creates index entries for the array's individual elements.

When to use: When you need to search documents based on values inside arrays.

Example: Find pizzerias that offer a particular ingredient.

```
db.pizzerias.createIndex({
    ingredients: 1
});

db.pizzerias.find({
    ingredients: "mozzarella"
});
```

A document containing ["mozzarella", "tomato", "basil"] gets index entries for each element.

Important: A compound multikey index cannot index multiple independent array fields in the same document.

### Text Index
What: An index designed for full-text search. It supports searching for words in string fields, including language-aware tokenization and stemming.

When to use: When users need to search textual content rather than exact field values.

Example: Search for menu items containing the words "Italian pizza".

```
db.menu.createIndex({
    name: "text",
    description: "text"
});

db.menu.find({
    $text: {
        $search: "Italian pizza"
    }
});
```

Important: MongoDB allows only one text index per collection, but that index can cover multiple fields. For more advanced search capabilities, MongoDB Search is a separate option.

### Geospatial Index (2dsphere)

What: An index designed for geographical data. It supports queries based on geographic coordinates, distances, and areas.

When to use: When you need to find nearby pizzerias, calculate distances, or search within a delivery zone.

Example: Find pizzerias within a certain distance from a customer's location.

```
db.pizzerias.createIndex({
    location: "2dsphere"
});

db.pizzerias.find({
    location: {
        $near: {
            $geometry: {
                type: "Point",
                coordinates: [29.0, 41.0]
            },
            $maxDistance: 5000
        }
    }
});
```

Coordinates are [longitude, latitude]; $maxDistance is specified in meters.

### Hashed Index

What: Stores hashes of indexed field values instead of their original values.

When to use: Primarily for hashed sharding, where you want to distribute documents more evenly across shards.

Example: Distribute orders across shards based on customer ID.

```
db.orders.createIndex({
    customerId: "hashed"
});
```

Important: Hashed indexes support equality queries but not range queries or sorting by the original field. They are particularly useful for distributing data with monotonically increasing shard keys.


### Wildcard Index

What: Indexes multiple fields dynamically, including fields whose names are not known in advance.

When to use: When documents have flexible or unpredictable structures and users can search by different attributes.

Example: Pizzerias have different optional configuration fields.

```
db.pizzerias.createIndex({
    "settings.$**": 1
});

db.pizzerias.find({
    "settings.delivery.radius": 10
});
```

This is useful when different pizzerias have different settings and you don't want to create a separate index for every possible field.

### Unique Index

What: Ensures that indexed values are unique across documents. MongoDB rejects inserts or updates that would introduce duplicates.

When to use: When a business rule requires uniqueness.

Example: Each pizzeria must have a unique registration number.

```
db.pizzerias.createIndex(
    { registrationNumber: 1 },
    { unique: true }
);

db.pizzerias.insertOne({
    name: "Pizza Palace",
    registrationNumber: "PIZ-1001"
});
```

Note: MongoDB automatically creates a unique index on _id for every collection.


### Partial Index

What: Indexes only documents that match a specified filter condition. This reduces index size and maintenance overhead.

When to use: When queries frequently target a specific subset of documents.

Example: Most queries retrieve only active orders, so we index only active orders.

```
db.orders.createIndex(
    { createdAt: -1 },
    {
        partialFilterExpression: {
            status: "Active"
        }
    }
);

db.orders.find({
    status: "Active"
}).sort({
    createdAt: -1
});
```

Important: The query must include a condition that guarantees the partial-index filter is satisfied for MongoDB to use this index.

### TTL Index (Time-To-Live)
What: Automatically deletes documents after a specified amount of time. It is based on a date field and a background cleanup process.

When to use: When data should expire automatically, such as temporary orders, sessions, or delivery tracking events.

Example: Automatically delete temporary delivery tracking records after 7 days.

```
db.deliveryTracking.createIndex(
    { createdAt: 1 },
    { expireAfterSeconds: 604800 }
);

db.deliveryTracking.insertOne({
    orderId: 1001,
    status: "Delivered",
    createdAt: new Date()
});
```

Important: TTL deletion is asynchronous, not immediate when the expiration time is reached.

### Sparse Index

What: Includes only documents that contain the indexed field, even if its value is null. Documents without the field are excluded.

When to use: When a field is optional and you only need to query documents where it exists.

Example: Some pizzerias have a loyalty program ID, while others don't.

```
db.pizzerias.createIndex(
    { loyaltyProgramId: 1 },
    { sparse: true }
);
```

Note: Partial indexes are generally preferred because they provide more control and can replace sparse-index use cases.


## Features

### Change Streams

Applications can use change streams to subscribe to all data changes on a single collection, a database, or an entire deployment, and immediately react to them. 

Example: follow order changes
```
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
```

After adding order
```
orders.insert_one({
    "pizzeriaId": 101,
    "customerId": 501,
    "items": ["Margherita", "Pepperoni"],
    "total": 35.50,
    "status": "New"
})
```

changes are logged:

<img width="1442" height="195" alt="image" src="https://github.com/user-attachments/assets/16b521e4-cd95-4d0e-a2b1-b21b52875f8a" />
