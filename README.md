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
