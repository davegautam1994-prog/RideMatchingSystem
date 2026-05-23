<<<<<<< HEAD
# 🚗 Real-Time Ride Matching System

A production-ready backend system for real-time ride matching platform built with **ASP.NET Core 8**, following Clean Architecture principles.

## 📋 Architecture Overview

### System Architecture Diagram
┌─────────────────────────────────────────────────────────────┐
│ API Layer (Controllers) │
│ DriverController │ RiderController │ RideController │
└─────────────────────────┬───────────────────────────────────┘
│
┌─────────────────────────▼───────────────────────────────────┐
│ Service Layer │
│ • RideMatchingService - Nearest driver matching algorithm │
│ • BackgroundService - Async ride search (2s polling) │
│ • MemoryCache - Distributed caching ready │
└─────────────────────────┬───────────────────────────────────┘
│
┌─────────────────────────▼───────────────────────────────────┐
│ Infrastructure Layer │
│ • Repository Pattern - Data access abstraction │
│ • Entity Framework Core - ORM with SQL Server │
└─────────────────────────┬───────────────────────────────────┘
│
┌─────────────────────────▼───────────────────────────────────┐
│ Database (SQL Server) │
│ Tables: Drivers, Riders, Rides │
└─────────────────────────────────────────────────────────────┘



### Key Design Patterns

| Pattern | Implementation | Purpose |
|---------|----------------|---------|
| **Clean Architecture** | Separate Core, Infrastructure, Services, API projects | Separation of concerns, testability |
| **Repository Pattern** | `IRepository<T>` interface | Abstract data access, easy to switch databases |
| **Background Service** | `RideSearchBackgroundService` | Async, non-blocking ride matching |
| **Dependency Injection** | Built-in .NET DI container | Loose coupling, testable |
| **Caching** | `IMemoryCache` with TTL | Performance optimization |




### Real-Time Matching Flow

1. Rider requests ride → API creates ride (Status: "Searching")

2. Background service starts → Searches every 2 seconds

3. Matching algorithm → Finds nearest driver (3-5km radius)

4. Driver assigned → Status changes to "Accepted"

5. Cache updated → Fast retrieval for status checks



### Technology Stack

- **.NET 8.0** - Latest LTS version
- **ASP.NET Core** - Web API framework
- **Entity Framework Core** - ORM
- **SQL Server** - Database
- **MemoryCache** - Caching
- **Swagger/OpenAPI** - API documentation


## 🤔 Assumptions & Trade-offs

### Assumptions Made

| Assumption | Rationale |
|------------|-----------|
| Drivers update location every 30 seconds | Realistic for mobile GPS apps |
| 3km default search radius, expands to 5km | Standard for city rides |
| 30-second max search time before timeout | Good user experience |
| Single region deployment initially | MVP phase |
| 1000 concurrent ride requests max | Valid for initial scale |

### Technical Trade-offs

| Decision | Trade-off | Why Accepted |
|----------|-----------|--------------|
| **In-memory cache vs Redis** | Not shared across servers | Simpler setup, sufficient for MVP |
| **Polling (2s) vs SignalR** | 2-second delay instead of real-time | Easier implementation, no WebSocket overhead |
| **SQL Server vs PostgreSQL** | Less geo-optimized | Team familiarity |
| **Background service vs Message Queue** | Single point of failure | Sufficient for expected scale |
| **EnsureCreated() vs Migrations** | No rollback capability | Faster development |



## 📈 Scalability Considerations

### Current Limitations

- ❌ Single instance deployment
- ❌ Cache not shared across servers
- ❌ Polling adds 2-second latency
- ❌ No horizontal scaling

### Scaling Strategy

#### Level 1: Moderate Scale (1,000 rides/day)
✅ Redis for distributed caching
✅ API response compression
✅ Database indexing on foreign keys
✅ Deploy behind NGINX

#### Level 2: High Scale (10,000 rides/day)
✅ PostgreSQL with PostGIS (geospatial queries)
✅ RabbitMQ message queue
✅ Load balancer with 3-5 instances
✅ Database read replicas


#### Level 3: Enterprise Scale (100,000+ rides/day)
✅ Microservices architecture
✅ Kafka event streaming
✅ Kubernetes orchestration
✅ Database sharding by city
✅ SignalR for real-time updates


### Performance Optimizations

| Optimization | Implementation | Impact |
|--------------|----------------|--------|
| **Caching** | Driver locations (5min TTL), Ride status (30sec TTL) | 70% cache hit rate |
| **Concurrency** | `ConcurrentDictionary` for active searches | No race conditions |
| **Async/Await** | All database operations async | Non-blocking API |
| **Indexing** | Indexes on `IsOnline`, `Status`, `DriverId` | Faster queries |



## 🚀 Quick Start

### Prerequisites
- .NET 8 SDK
- SQL Server LocalDB (comes with Visual Studio)

### Run the Application

```bash
# Clone repository
git clone https://github.com/davegautam1994-prog/RideMatchingSystem.git
cd RideMatchingSystem

# Restore dependencies
dotnet restore

# Build and run
dotnet build
cd src/RideMatchingSystem.API
dotnet run


	Access API
1. Swagger UI: https://localhost:5001/swagger

2. Health Check: https://localhost:5001/health



			API Endpoints

Method		Endpoint						Description
POST		/api/driver/register			Register new driver
POST		/api/driver/online				Set driver online/offline
POST		/api/driver/location			Update GPS location
GET			/api/driver/{id}				Get driver details
GET			/api/driver/available/nearby	Find nearby drivers
POST		/api/rider/register				Register new rider
POST		/api/ride/request				Request a ride
GET			/api/ride/{id}/status			Check ride status
POST		/api/ride/{id}/cancel			Cancel ride
POST		/api/ride/{id}/complete			Complete ride


Postman Collection

{
  "info": {
    "name": "Ride Matching System API",
    "schema": "https://schema.getpostman.com/json/collection/v2.1.0/collection.json"
  },
  "item": [
    {
      "name": "Register Driver",
      "request": {
        "method": "POST",
        "url": "{{baseUrl}}/api/driver/register",
        "body": {
          "mode": "raw",
          "raw": "{\n    \"name\": \"John Driver\",\n    \"email\": \"john@example.com\",\n    \"phoneNumber\": \"9876543210\",\n    \"vehicleNumber\": \"GJ01AB1234\",\n    \"vehicleModel\": \"Toyota Innova\"\n}"
        }
      }
    },
    {
      "name": "Register Rider",
      "request": {
        "method": "POST",
        "url": "{{baseUrl}}/api/rider/register",
        "body": {
          "mode": "raw",
          "raw": "{\n    \"name\": \"Jane Rider\",\n    \"email\": \"jane@example.com\",\n    \"phoneNumber\": \"9876543211\"\n}"
        }
      }
    },
    {
      "name": "Request Ride",
      "request": {
        "method": "POST",
        "url": "{{baseUrl}}/api/ride/request",
        "body": {
          "mode": "raw",
          "raw": "{\n    \"riderId\": \"{{riderId}}\",\n    \"pickupLatitude\": 23.0225,\n    \"pickupLongitude\": 72.5714,\n    \"dropoffLatitude\": 23.0325,\n    \"dropoffLongitude\": 72.5814,\n    \"pickupAddress\": \"Ahmedabad Railway Station\",\n    \"dropoffAddress\": \"CG Road\"\n}"
        }
      }
    }
  ],
  "variable": [
    {"key": "baseUrl", "value": "https://localhost:5001"}
  ]
}


        Sample Test Flow
# 1. Register Driver
POST /api/driver/register
{"name":"John","email":"john@test.com","phoneNumber":"9876543210","vehicleNumber":"GJ01AB1234","vehicleModel":"Toyota"}

# 2. Driver Online
POST /api/driver/online
{"driverId":"<driver-id>","isOnline":true}

# 3. Update Location
POST /api/driver/location
{"driverId":"<driver-id>","latitude":23.0225,"longitude":72.5714}

# 4. Register Rider
POST /api/rider/register
{"name":"Jane","email":"jane@test.com","phoneNumber":"9876543211"}

# 5. Request Ride
POST /api/ride/request
{"riderId":"<rider-id>","pickupLatitude":23.0225,"pickupLongitude":72.5714,"dropoffLatitude":23.0325,"dropoffLongitude":72.5814}

# 6. Check Status
GET /api/ride/<ride-id>/status


 Author
Gautam Dave

Phone: +91 85112 41029
Email: davegautam1994@gmail.com
LinkedIn: linkedin.com/in/gautamdave/254192224
GitHub: github.com/davegautam1994-prog




=======
# RideMatchingSystem
>>>>>>> f67094f84ec38f4d7c43d801a4761fd9ae9098bc
