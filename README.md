# MongoDB
MongoDB is a NoSQL, document-oriented database that stores data in flexible, JSON-like BSON documents instead of relational tables. It provides a flexible schema, horizontal scalability through sharding, and high availability through replica sets. MongoDB is commonly used in applications that require flexible data models, high performance, and the ability to handle large volumes of unstructured or semi-structured data.

# Main feature

## Data modeling and Design patterns

### Bucket

### Subset

### Extended reference

### Compute

### Outlier

### Anti-patterns

1. Unbounded Arrays – Storing continuously growing arrays inside documents can lead to document growth, performance degradation, and the 16 MB document size limit. Use separate collections when arrays can grow indefinitely.

2. Massive Documents – Embedding too much data into a single document can increase memory usage and make updates expensive. Split documents or use references when data has independent access patterns.

3. Bloated Documents (Document Versioning) – Keeping multiple versions of a document inside the same document can cause unnecessary document growth and inefficient updates. Store historical versions in a separate collection.

4. Attribute Pattern Misuse – Creating many fields with similar structures (e.g., price_USD, price_EUR, price_GBP) makes schemas harder to maintain and query. Use the Attribute Pattern to store dynamic or repetitive fields as an array of key-value pairs.

5. Excessive $lookup Usage – Frequently joining collections using $lookup can introduce additional query overhead and negatively affect performance. MongoDB is designed around embedding related data when it is frequently accessed together, reducing the need for joins.
