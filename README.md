# Feature 01 - In-Memory Caching

## Overview

In-Memory Caching is a performance optimization technique where frequently accessed data is stored in the application's memory (RAM) instead of querying the database for every request.

The primary goal of caching is to reduce database load, improve response times, and increase the overall scalability of the application.

In this feature, the Employee Management System (EMS) will use ASP.NET Core's built-in `IMemoryCache` to cache frequently requested employee data.

---

# Problem Statement

Every request to retrieve employee information currently follows this flow:

```
Client
   │
   ▼
API
   │
   ▼
Service
   │
   ▼
Repository
   │
   ▼
SQL Server
```

Even if multiple users request the same employee repeatedly, the application executes a new database query every time.

Example:

```
GET /api/users/15
```

If 1,000 users request the same employee:

```
1,000 HTTP Requests
        │
        ▼
1,000 Database Queries
```

This creates unnecessary database load and increases response time.

---

# Solution

Instead of querying SQL Server every time, the application first checks whether the requested data already exists in memory.

```
Client
   │
   ▼
API
   │
Check Memory Cache
   │
   ├── Cache Hit
   │       │
   │       ▼
   │   Return Cached Data
   │
   └── Cache Miss
           │
           ▼
      SQL Server
           │
           ▼
     Store in Cache
           │
           ▼
     Return Response
```

This approach significantly reduces unnecessary database access.

---

# Cache Hit vs Cache Miss

## Cache Hit

The requested data already exists in memory.

Flow:

```
Request
   │
   ▼
Memory Cache
   │
Found
   │
   ▼
Return Response
```

No database query is executed.

---

## Cache Miss

The requested data does not exist in memory.

Flow:

```
Request
   │
   ▼
Memory Cache
   │
Not Found
   │
   ▼
SQL Server
   │
   ▼
Store in Cache
   │
   ▼
Return Response
```

The next request for the same resource becomes a Cache Hit.

---

# Why Caching is Important

Without caching:

* Every request reaches SQL Server.
* Database CPU usage increases.
* Network traffic increases.
* Response time increases.
* The application becomes harder to scale.

With caching:

* Frequently requested data is served directly from RAM.
* Database queries are significantly reduced.
* Faster API responses.
* Improved scalability.
* Better user experience.

---

# Where In-Memory Caching is Used

In-Memory Caching is suitable for:

* Frequently accessed user profiles
* Product catalogs
* Employee details
* Dashboard statistics
* Lookup tables
* Configuration data
* Country and state lists
* Roles and permissions
* Read-heavy APIs

---

# Real-World Examples

## E-Commerce

A product page is viewed thousands of times every hour.

Instead of querying the database for every visitor:

```
First Request
        │
        ▼
Database
        │
        ▼
Memory Cache

Next Requests
        │
        ▼
Memory Cache
```

---

## Social Media

Profile information such as:

* Name
* Bio
* Followers
* Profile Picture

changes infrequently and is an excellent candidate for caching.

---

## Dashboard Analytics

Statistics like:

* Employee Count
* Department Count
* Active Users

can be cached because they do not change every second.

---

# Benefits

## Faster Response Time

Accessing RAM is significantly faster than querying a relational database.

---

## Reduced Database Load

Thousands of identical queries can be replaced with a single database query followed by multiple cache hits.

---

## Better Scalability

The application can serve more concurrent users without increasing database load.

---

## Improved User Experience

Users experience faster API responses and lower latency.

---

## Lower Infrastructure Cost

Reduced database workload can delay the need for larger database servers or additional replicas.

---

# Limitations

## Stale Data

Cached data may become outdated if the underlying database changes.

Example:

```
Database
John

Cache
John

Database Updated
Johnny

Cache Still Contains
John
```

Until the cache expires or is invalidated, users may receive outdated information.

---

## Memory Consumption

Cached objects occupy application memory.

Caching excessive data can increase memory usage and impact application performance.

---

## Cache Expiration

Every cached item should have an expiration policy.

Typical options include:

* Absolute Expiration
* Sliding Expiration

Choosing the correct expiration depends on how frequently the data changes.

---

## Server Restart

In-Memory Cache exists only inside the application's process.

If the application restarts:

```
Application Restart
        │
        ▼
Cache Cleared
```

All cached data is lost.

---

## Multi-Server Limitation

Consider the following architecture:

```
          Load Balancer
               │
      ┌────────┴────────┐
      │                 │
   API Server 1     API Server 2
```

Each server maintains its own memory cache.

This means:

```
Server 1 Cache

User 15
Cached

----------------

Server 2 Cache

User 15
Not Cached
```

Each server has a different cache state.

This limitation makes In-Memory Caching unsuitable for distributed systems.

---

# When NOT to Use In-Memory Cache

Avoid caching:

* Live stock prices
* Banking balances
* Financial transactions
* Real-time monitoring systems
* Frequently changing data

These scenarios require highly consistent and up-to-date information.

---

# EMS Implementation Plan

This feature will cache read operations.

Initial endpoints:

```
GET /api/users/{id}
```

Optionally:

```
GET /api/users
```

Flow:

```
Request
   │
Check Cache
   │
   ├── Cache Hit
   │       │
   │       ▼
   │   Return Cached Response
   │
   └── Cache Miss
           │
           ▼
      Repository
           │
           ▼
      SQL Server
           │
           ▼
      Store in Cache
           │
           ▼
      Return Response
```

---

# Cache Keys

Each cached object requires a unique key.

Examples:

```
user:{id}

user:5

user:18

user:42
```

For paginated endpoints:

```
users:page:1:size:10

users:page:2:size:10

users:page:1:size:20
```

The cache key should uniquely identify the requested resource.

---

# Cache Invalidation

Whenever employee data changes, the related cache entry must be removed.

Operations that require cache invalidation include:

* Create User
* Update User
* Delete User
* Enable User
* Disable User
* Change Reporting Manager
* Reset Password (if cached user information includes password-related state)

This ensures that the next request retrieves fresh data from the database.

---

# Future Enhancement

This implementation uses `IMemoryCache`, which stores data locally within a single application instance.

The next feature, **Redis Distributed Cache**, will replace the local memory store with a centralized cache that can be shared across multiple application servers.

Benefits of Redis include:

* Shared cache across multiple servers
* Better scalability
* Persistence options
* High availability
* Suitable for cloud and production deployments

---

# Key Concepts Learned

* What caching is
* Why caching is important
* Cache Hit
* Cache Miss
* Read-Through Caching
* Cache Keys
* Cache Expiration
* Cache Invalidation
* Absolute Expiration
* Sliding Expiration
* Memory Management
* Distributed System Limitations
* Transition from In-Memory Cache to Redis

---

# Expected Outcome

After implementing this feature, the EMS API should:

* Serve frequently requested employee data from memory.
* Reduce unnecessary SQL Server queries.
* Improve API response time.
* Demonstrate a production-style caching strategy.
* Provide a solid foundation for migrating to Redis Distributed Cache in the next feature.
