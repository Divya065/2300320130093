# Notification System Design

## Stage 1: API Design and Real-Time Architecture

### Overview
Campus Notification Platform provides real-time updates for students regarding placement opportunities, examination results, and campus events.

The system uses REST APIs for data operations and SignalR/WebSocket for real-time notification delivery.

### REST APIs

### Create Notification
Endpoint:
POST /api/notifications

Request:
```json
{
  "studentIds": [101,102],
  "type": "Placement",
  "message": "ABC Company Hiring"
}
```

Response:
```json
{
  "success": true,
  "message": "Notification created successfully"
}
```

### Fetch Student Notifications
Endpoint:
GET /api/students/{studentId}/notifications

Response:
```json
{
  "notifications": [
    {
      "id": "uuid",
      "type": "Placement",
      "message": "ABC Hiring",
      "isRead": false,
      "createdAt": "2026-04-22"
    }
  ]
}
```

### Mark Notification As Read
Endpoint:
PUT /api/notifications/{notificationId}/read

Response:
```json
{
  "status": "updated"
}
```

### Real-Time Notification
Technology Used: SignalR WebSocket Hub

Flow:
Client -> SignalR Hub -> Backend

Benefits:
- Instant notification delivery
- Reduced database load
- Better user experience

---

## Stage 2: Database Design

### Database Choice
Selected Database: PostgreSQL

Reasons:
- Supports relational data
- Provides ACID transactions
- Strong indexing support
- Easy scaling

### Schema Design

Students Table:
```sql
CREATE TABLE students(
 id BIGINT PRIMARY KEY,
 name VARCHAR(100),
 email VARCHAR(100)
);
```

Notifications Table:
```sql
CREATE TABLE notifications(
 id UUID PRIMARY KEY,
 studentId BIGINT,
 notificationType VARCHAR(50),
 message TEXT,
 isRead BOOLEAN,
 createdAt TIMESTAMP
);
```

### Scaling Problems
When notifications grow into millions of records:

Problems:
- Slow queries
- Large data scans
- Expensive sorting operations

Solutions:
- Database indexing
- Pagination
- Redis caching
- Read replicas
- Table partitioning

---

## Stage 3: Query Optimization

Given Query:

```sql
SELECT *
FROM notifications
WHERE studentID = 1042
AND isRead = false
ORDER BY createdAt DESC;
```

The query is functionally correct but becomes slow with large datasets.

Reasons:
- Full table scanning
- No proper index
- Sorting millions of records

Optimized Solution:

```sql
CREATE INDEX idx_notification_search
ON notifications(studentID, isRead, createdAt DESC);
```

Benefits:
- Faster filtering
- Faster sorting
- Improves lookup performance

Should we index every column?

No.

Reasons:
- Requires extra storage
- Slows insert/update operations
- Creates index maintenance overhead

Only frequently searched columns should be indexed.

### Placement Notifications In Last 7 Days

```sql
SELECT DISTINCT studentId
FROM notifications
WHERE notificationType='Placement'
AND createdAt >= NOW() - INTERVAL '7 DAYS';
```

---

## Stage 4: Performance Optimization

Problem:
Fetching notifications from the database on every page refresh creates unnecessary load.

Solution:
Use:
- Redis Cache
- Pagination
- SignalR Push Notifications

Architecture:

Client  
↓  
Redis Cache  
↓  
Database  

### Redis Cache
Advantages:
- Faster response
- Reduces database queries

Tradeoff:
- Requires additional infrastructure

### Pagination

Example:
GET /notifications?page=1&limit=20

Only limited records are loaded at once.

### SignalR Push

Bad Approach:
Client repeatedly requests notifications.

Good Approach:
Server pushes only new notifications when they arrive.

---

## Stage 5: Bulk Notification Reliability

Current Approach:

```
for each student:
 send email
 save database
 send push notification
```

Problems:
- Cannot handle 50,000 students efficiently
- Slow execution
- No retry mechanism
- One failure can stop complete processing

### Improved Architecture

Admin API  
↓  
Message Queue  
↓  
Worker Service  
↓  
Email + Push Notification + Database  

Use:
- RabbitMQ
- Azure Service Bus

### Reliable Processing Flow

1. Save notification batch
2. Add task into message queue
3. Worker processes notifications asynchronously
4. Failed jobs are retried automatically

Database operations should not directly depend on email or external services because external services can fail.

---

## Stage 6: Priority Inbox Algorithm

Requirement:
Show top 10 most important notifications.

Priority Order:
1. Placement
2. Result
3. Event

Recent notifications should have higher preference.

### Approach

Use Priority Queue / Min Heap.

Algorithm:

```
For every notification:
 calculate priority score
 insert into heap

 if heap size > 10:
    remove lowest priority notification
```

Advantages:
- Handles millions of notifications
- Uses very less memory
- Provides fast processing

Complexity:

Memory: O(10)

Processing: O(log 10)

# End