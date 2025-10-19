# About

This is an educational project for building FlyingDutchmanAirlines Application using C# and .NET.

## Project Structure

This repository contains **two projects**:

### 1. FlyingDutchmanAirlines (.NET 5.0 - Modern)
- **Location**: `/FlyingDutchmanAirlines/`
- **Framework**: ASP.NET Core 5.0
- **Database**: Entity Framework Core 3.1.2
- **Status**: Skeleton project with complete database models
- **Architecture**: Layered architecture ready for service/repository implementation

### 2. FlyingDutchmanAirlinesExisting (.NET Framework 4.5 - Legacy)
- **Location**: `/FlyingDutchmanAirlinesExisting/`
- **Framework**: ASP.NET Framework 4.5
- **Database**: Raw ADO.NET
- **Status**: Reference implementation with working controllers
- **Purpose**: Learning reference (shows what NOT to do - SQL injection risks, tight coupling)

## API Endpoints

The application implements a flight booking system with these endpoints:

1. **GET /flight** - Retrieve all available flights with origin/destination cities
2. **GET /flight/{flightNumber}** - Retrieve specific flight details
3. **POST /booking/{flightNumber}** - Create a booking for a flight

See `/imgs/API-Endpoints.png` and `/imgs/API-Flow.png` for detailed specifications.

## Database Schema

The database consists of 4 tables with the following relationships:

```
Airport (Origin/Destination) ←──── Flight ←──── Booking ←──── Customer
```

- **Airport**: Stores airport information (AirportID, City, IATA)
- **Flight**: Flight routes with origin and destination airports
- **Booking**: Links customers to flights
- **Customer**: Customer information

See `/imgs/DatabaseSchema.png` for the complete schema diagram.

## Documentation

### Entity Framework Core Models
- **Comprehensive guide**: `FlyingDutchmanAirlines/_docs/Models-Relationship-Explained.md`
- Covers all model relationships
- Explains navigation properties, foreign keys, and EF Core patterns
- Includes practical examples and best practices

## Key Technologies

- **ASP.NET Core 5.0** (modern project)
- **Entity Framework Core 3.1.2**
- **SQL Server** (hosted on Microsoft Azure)
- **C# 9.0**

## Environment Configuration

The modern project uses environment variables for configuration:

- `FlyingDutchmanAirlines_Database_Connection_String` - SQL Server connection string

## Next Steps

The modern project needs:
1. API Controllers implementation
2. Service layer for business logic
3. Repository pattern (optional)
4. DTOs for request/response mapping
5. Error handling and validation
6. Unit tests