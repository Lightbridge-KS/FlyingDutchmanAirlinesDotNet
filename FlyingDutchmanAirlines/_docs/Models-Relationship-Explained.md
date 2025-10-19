# Entity Framework Core Model Relationships Explained

## Overview

This document explains the database model relationships in the FlyingDutchmanAirlines application, covering Entity Framework Core patterns, navigation properties, and relationship configurations.

---

## Database Schema

```
        Airport (1)
           q  r
      Origin  Destination
         q      r
       (Many)  (Many)
      Flight PPP Flight
         
          1:N
         
      Booking
         
          N:1
         
      Customer
```

**Tables:**
- **Airport**: Stores airport information (City, IATA code)
- **Flight**: Stores flight routes between airports
- **Booking**: Links customers to flights
- **Customer**: Stores customer information

---

## Core EF Core Concepts

### 1. Foreign Key (FK) Properties vs Navigation Properties

Every relationship in EF Core has **TWO representations**:

#### Foreign Key Property (Scalar)
- **Type**: Primitive (int, string, etc.)
- **Purpose**: Stores the actual database column value
- **Example**: `public int FlightNumber { get; set; }`
- **Use case**: Direct comparisons, queries, assignments

#### Navigation Property (Object Reference)
- **Type**: Entity class or collection
- **Purpose**: Provides object-oriented access to related entities
- **Example**: `public Flight FlightNumberNavigation { get; set; }`
- **Use case**: Traversing relationships, accessing related data

**EF Core keeps them synchronized:**
```csharp
booking.FlightNumber = 101;  // Set FK
await context.SaveChangesAsync();

// Later when loaded with .Include():
booking.FlightNumberNavigation.FlightNumber == 101  //  True
```

---

### 2. Collection Navigation Properties Pattern

For one-to-many relationships, the "one" side uses a collection:

```csharp
public class Parent
{
    public Parent()
    {
        Children = new HashSet<Child>();  //  Why HashSet?
    }

    public virtual ICollection<Child> Children { get; set; }  //  Why ICollection?
}
```

**Why `HashSet<T>` for initialization?**
1. **Prevents duplicates** automatically
2. **O(1) performance** for add/remove/contains operations (vs O(n) for List)
3. **Order doesn't matter** for related entities
4. **EF Core best practice** - scaffolding generates this by default

**Why property type is `ICollection<T>`?**
1. **Interface abstraction** - not tied to HashSet implementation
2. **EF Core flexibility** - can swap with proxy collections for lazy loading
3. **Change tracking** - EF may replace with its own collection type
4. **SOLID principles** - program to interfaces, not implementations

**Why `virtual` modifier?**
1. **Lazy loading** - EF Core creates proxy to load on-demand
2. **Change tracking** - EF can override to detect changes
3. **Runtime polymorphism** - enables EF Core's "magic"

---

## Relationship #1: Customer  Booking (One-to-Many)

### Customer.cs
```csharp
public partial class Customer
{
    public Customer(string name)
    {
        Booking = new HashSet<Booking>();  // Initialize collection
        Name = name;
    }

    public int CustomerId { get; set; }               // PK
    public string Name { get; set; }

    public virtual ICollection<Booking> Booking { get; set; }  // Navigation: one customer has many bookings
}
```

### Booking.cs (Customer relationship)
```csharp
public partial class Booking
{
    public int BookingId { get; set; }                // PK
    public int? CustomerId { get; set; }              // FK (nullable)

    public Customer Customer { get; set; }            // Navigation: booking belongs to one customer
}
```

### Characteristics
- **Type**: One-to-Many
- **Direction**: One Customer  Many Bookings
- **FK nullable**: Yes (`int?`) - booking can exist without customer initially
- **Cascade delete**: When customer deleted, bookings are affected based on configuration

### Usage Examples

```csharp
// Create customer with bookings
var customer = new Customer("John Doe");
customer.Booking.Add(new Booking { FlightNumber = 101 });
customer.Booking.Add(new Booking { FlightNumber = 102 });
context.Customer.Add(customer);
await context.SaveChangesAsync();

// Query customer with bookings
var customerWithBookings = await context.Customer
    .Include(c => c.Booking)  // Eager load bookings
    .FirstAsync(c => c.CustomerId == 1);

int bookingCount = customerWithBookings.Booking.Count;
```

---

## Relationship #2: Flight  Booking (One-to-Many)

### Flight.cs
```csharp
public partial class Flight
{
    public Flight()
    {
        Booking = new HashSet<Booking>();
    }

    public int FlightNumber { get; set; }             // PK
    public int Origin { get; set; }                   // FK to Airport
    public int Destination { get; set; }              // FK to Airport

    public virtual ICollection<Booking> Booking { get; set; }  // Navigation: one flight has many bookings
}
```

### Booking.cs (Flight relationship)
```csharp
public partial class Booking
{
    public int BookingId { get; set; }                // PK
    public int FlightNumber { get; set; }             // FK (required)

    public Flight FlightNumberNavigation { get; set; }  // Navigation: booking belongs to one flight
}
```

### Characteristics
- **Type**: One-to-Many
- **Direction**: One Flight  Many Bookings
- **FK naming**: `FlightNumber` (matches Flight's PK)
- **Navigation naming**: `FlightNumberNavigation` (avoids conflict with FK property)

### The Dual Nature Pattern

```csharp
// TWO ways to access the flight number:
int flightNum1 = booking.FlightNumber;
//  Scalar FK: Just the number (e.g., 101)

int flightNum2 = booking.FlightNumberNavigation.FlightNumber;
//  Through navigation: Access full Flight object

// Navigation gives you MORE:
string originCity = booking.FlightNumberNavigation
    .OriginNavigation.City;  // Can chain relationships!
```

### Usage Examples

```csharp
// Create booking - Option 1: Set FK only
var booking1 = new Booking { FlightNumber = 101, CustomerId = 5 };

// Create booking - Option 2: Set navigation property
var flight = await context.Flight.FindAsync(101);
var booking2 = new Booking { FlightNumberNavigation = flight, CustomerId = 7 };
// EF Core extracts FlightNumber automatically

// Query bookings with flight details
var bookings = await context.Booking
    .Include(b => b.FlightNumberNavigation)
        .ThenInclude(f => f.OriginNavigation)      // Chain to Airport
    .Where(b => b.CustomerId == 5)
    .ToListAsync();
```

---

## Relationship #3: Airport  Flight (Two One-to-Many Relationships)

**The Complex One**: Flight has **TWO foreign keys** to the same Airport table.

### Flight.cs
```csharp
public partial class Flight
{
    public int FlightNumber { get; set; }             // PK

    // PPP TWO FKs to the SAME table PPP
    public int Origin { get; set; }                   // FK #1: Origin airport
    public int Destination { get; set; }              // FK #2: Destination airport

    // PPP TWO navigation properties PPP
    public Airport OriginNavigation { get; set; }          // Origin airport object
    public Airport DestinationNavigation { get; set; }     // Destination airport object

    public virtual ICollection<Booking> Booking { get; set; }
}
```

### Airport.cs
```csharp
public partial class Airport
{
    public Airport()
    {
        // Initialize BOTH collections
        FlightDestinationNavigation = new HashSet<Flight>();
        FlightOriginNavigation = new HashSet<Flight>();
    }

    public int AirportId { get; set; }                // PK
    public string City { get; set; }
    public string Iata { get; set; }

    // PPP TWO inverse navigation collections PPP
    public virtual ICollection<Flight> FlightOriginNavigation { get; set; }
    //                                  Flights DEPARTING from this airport

    public virtual ICollection<Flight> FlightDestinationNavigation { get; set; }
    //                                  Flights ARRIVING to this airport
}
```

### Characteristics
- **Type**: Two separate One-to-Many relationships
- **Pattern**: Multiple FKs to same table (self-referential)
- **Direction**:
  - One Airport (as Origin)  Many Flights
  - One Airport (as Destination)  Many Flights
- **Same airport can appear in both roles** (hub airports)

### Why Distinct Naming is Critical

```csharp
// L WRONG: Generic names would be ambiguous
public Airport Airport1 { get; set; }  // Which one? Origin or destination?
public Airport Airport2 { get; set; }  // Unclear!

//  CORRECT: Descriptive names indicate purpose
public Airport OriginNavigation { get; set; }      // Clear: departure airport
public Airport DestinationNavigation { get; set; } // Clear: arrival airport
```

### Database Representation

**Airport Table:**
```
AirportId | City      | IATA
----------|-----------|-----
1         | Bangkok   | BKK
2         | Tokyo     | NRT
3         | London    | LHR
```

**Flight Table:**
```
FlightNumber | Origin (FK) | Destination (FK)
-------------|-------------|------------------
101          | 1           | 2         BKK  NRT
102          | 2           | 3         NRT  LHR
103          | 1           | 3         BKK  LHR
104          | 3           | 1         LHR  BKK
```

**Foreign Key Constraints:**
```sql
-- Two separate FK constraints:
FK_Flight_Airport_Origin: Origin  Airport.AirportId
FK_Flight_Airport_Destination: Destination  Airport.AirportId
```

### Usage Examples

```csharp
// Get flight with origin and destination cities
var flight = await context.Flight
    .Include(f => f.OriginNavigation)
    .Include(f => f.DestinationNavigation)
    .FirstAsync(f => f.FlightNumber == 101);

string route = $"{flight.OriginNavigation.Iata}  {flight.DestinationNavigation.Iata}";
// "BKK  NRT"

// Get all departures from Bangkok
var bangkok = await context.Airport
    .Include(a => a.FlightOriginNavigation)
    .FirstAsync(a => a.Iata == "BKK");

foreach (var flight in bangkok.FlightOriginNavigation)
{
    Console.WriteLine($"Flight {flight.FlightNumber} departing from Bangkok");
}

// Get all arrivals to Bangkok
var bangkokArrivals = await context.Airport
    .Include(a => a.FlightDestinationNavigation)
    .FirstAsync(a => a.Iata == "BKK");

foreach (var flight in bangkokArrivals.FlightDestinationNavigation)
{
    Console.WriteLine($"Flight {flight.FlightNumber} arriving to Bangkok");
}

// Get complete picture: all flights for an airport
var airport = await context.Airport
    .Include(a => a.FlightOriginNavigation)
        .ThenInclude(f => f.DestinationNavigation)
    .Include(a => a.FlightDestinationNavigation)
        .ThenInclude(f => f.OriginNavigation)
    .FirstAsync(a => a.Iata == "BKK");

int totalFlights = airport.FlightOriginNavigation.Count
                 + airport.FlightDestinationNavigation.Count;
```

---

## Complete Relationship Chain Example

Get a complete booking with all related data:

```csharp
var booking = await context.Booking
    .Include(b => b.Customer)                              // Customer info
    .Include(b => b.FlightNumberNavigation)                // Flight info
        .ThenInclude(f => f.OriginNavigation)              // Origin airport
    .Include(b => b.FlightNumberNavigation)
        .ThenInclude(f => f.DestinationNavigation)         // Destination airport
    .FirstAsync(b => b.BookingId == 1);

// Now you have everything:
string customerName = booking.Customer.Name;
int flightNumber = booking.FlightNumber;
string origin = booking.FlightNumberNavigation.OriginNavigation.City;
string destination = booking.FlightNumberNavigation.DestinationNavigation.City;

Console.WriteLine($"{customerName} booked flight {flightNumber} from {origin} to {destination}");
// "John Doe booked flight 101 from Bangkok to Tokyo"
```

---

## EF Core Configuration (Fluent API)

Relationships are configured in `FlyingDutchmanAirlinesContext.OnModelCreating()`:

### Booking  Flight
```csharp
modelBuilder.Entity<Booking>(entity =>
{
    entity.HasOne(b => b.FlightNumberNavigation)  // Booking has ONE Flight
          .WithMany(f => f.Booking)               // Flight has MANY Bookings
          .HasForeignKey(b => b.FlightNumber)     // FK is FlightNumber property
          .OnDelete(DeleteBehavior.ClientSetNull);
});
```

### Booking  Customer
```csharp
modelBuilder.Entity<Booking>(entity =>
{
    entity.HasOne(b => b.Customer)               // Booking has ONE Customer
          .WithMany(c => c.Booking)              // Customer has MANY Bookings
          .HasForeignKey(b => b.CustomerId)      // FK is CustomerId property
          .OnDelete(DeleteBehavior.ClientSetNull);
});
```

### Flight  Airport (Origin)
```csharp
modelBuilder.Entity<Flight>(entity =>
{
    entity.HasOne(f => f.OriginNavigation)            // Flight has ONE origin Airport
          .WithMany(a => a.FlightOriginNavigation)     // Airport has MANY flights as origin
          .HasForeignKey(f => f.Origin)                // FK is Origin property
          .OnDelete(DeleteBehavior.ClientSetNull);
});
```

### Flight  Airport (Destination)
```csharp
modelBuilder.Entity<Flight>(entity =>
{
    entity.HasOne(f => f.DestinationNavigation)       // Flight has ONE destination Airport
          .WithMany(a => a.FlightDestinationNavigation) // Airport has MANY flights as destination
          .HasForeignKey(f => f.Destination)           // FK is Destination property
          .OnDelete(DeleteBehavior.ClientSetNull);
});
```

---

## Common Patterns Summary

### 1. Single Foreign Key to Another Table
**Pattern**: `Booking  Customer`, `Booking  Flight`

**Components**:
- FK property: `int CustomerId`
- Navigation: `Customer Customer`
- Inverse: `ICollection<Booking> Booking` (on parent)

**Use when**: Simple one-to-many relationship

### 2. Multiple Foreign Keys to Same Table
**Pattern**: `Flight  Airport` (Origin + Destination)

**Components**:
- Two FK properties: `int Origin`, `int Destination`
- Two navigations: `Airport OriginNavigation`, `Airport DestinationNavigation`
- Two inverse collections: `FlightOriginNavigation`, `FlightDestinationNavigation`

**Use when**: Entity has multiple distinct relationships to same type

### 3. Collection Initialization Pattern
```csharp
public ParentEntity()
{
    ChildCollection = new HashSet<ChildEntity>();  // Always in constructor
}

public virtual ICollection<ChildEntity> ChildCollection { get; set; }
```

**Benefits**:
- Prevents null reference exceptions
- Provides default implementation
- EF Core can replace with proxy if needed

---

## Best Practices

###  DO

1. **Use `HashSet<T>` for collection initialization**
   ```csharp
   public Flight() { Booking = new HashSet<Booking>(); }
   ```

2. **Use `ICollection<T>` for property type**
   ```csharp
   public virtual ICollection<Booking> Booking { get; set; }
   ```

3. **Mark navigation properties as `virtual`**
   - Enables lazy loading and change tracking

4. **Use descriptive names for multiple FKs**
   ```csharp
   public Airport OriginNavigation { get; set; }  // Good
   public Airport Airport1 { get; set; }          // Bad
   ```

5. **Provide both FK and navigation properties**
   ```csharp
   public int FlightNumber { get; set; }                // FK for queries
   public Flight FlightNumberNavigation { get; set; }   // Navigation for object access
   ```

### L DON'T

1. **Don't use `List<T>` for navigation collections**
   - Allows duplicates
   - Slower performance

2. **Don't omit collection initialization**
   ```csharp
   // Bad: Null reference exception risk
   public ICollection<Booking> Booking { get; set; }
   ```

3. **Don't use generic names for multiple FKs**
   - `Airport1`, `Airport2` are unclear

4. **Don't forget to include related entities in queries**
   ```csharp
   // Bad: Navigation property will be null
   var booking = await context.Booking.FirstAsync();
   var flight = booking.FlightNumberNavigation;  // L NULL!

   // Good: Explicit include
   var booking = await context.Booking
       .Include(b => b.FlightNumberNavigation)
       .FirstAsync();
   var flight = booking.FlightNumberNavigation;  //  Loaded
   ```

---

## Loading Strategies

### 1. Eager Loading (Recommended for most cases)
```csharp
var bookings = await context.Booking
    .Include(b => b.Customer)
    .Include(b => b.FlightNumberNavigation)
        .ThenInclude(f => f.OriginNavigation)
    .ToListAsync();
```

**Pros**: Predictable, fewer queries, explicit
**Cons**: May load unnecessary data

### 2. Lazy Loading (Enabled with `virtual`)
```csharp
var booking = await context.Booking.FirstAsync();
var customer = booking.Customer;  // Loaded on demand (if virtual)
```

**Pros**: Load only what you need
**Cons**: N+1 query problem, unpredictable behavior

### 3. Explicit Loading
```csharp
var booking = await context.Booking.FirstAsync();
await context.Entry(booking)
    .Reference(b => b.Customer)
    .LoadAsync();
```

**Pros**: Fine-grained control
**Cons**: More verbose

---

## Relationship Summary Table

| From  To | Relationship Type | FK Property | Navigation Property | Inverse Navigation |
|-----------|------------------|-------------|---------------------|-------------------|
| Booking  Customer | Many-to-One | `CustomerId` (int?) | `Customer` | `Customer.Booking` |
| Booking  Flight | Many-to-One | `FlightNumber` (int) | `FlightNumberNavigation` | `Flight.Booking` |
| Flight  Airport (Origin) | Many-to-One | `Origin` (int) | `OriginNavigation` | `Airport.FlightOriginNavigation` |
| Flight  Airport (Dest) | Many-to-One | `Destination` (int) | `DestinationNavigation` | `Airport.FlightDestinationNavigation` |

---

## Key Takeaways

1. **Every FK relationship has dual representation**: scalar property + navigation property
2. **Collections use `HashSet<T>` for initialization, `ICollection<T>` for type**
3. **Virtual properties enable EF Core's lazy loading and change tracking**
4. **Multiple FKs to same table require descriptive, distinct naming**
5. **Always use `.Include()` for eager loading to avoid null navigation properties**
6. **EF Core keeps FK properties and navigation properties synchronized automatically**

---

## Further Reading

- [EF Core Relationships Documentation](https://learn.microsoft.com/en-us/ef/core/modeling/relationships)
- [Navigation Properties](https://learn.microsoft.com/en-us/ef/core/modeling/relationships/navigations)
- [Foreign Keys](https://learn.microsoft.com/en-us/ef/core/modeling/relationships/foreign-and-principal-keys)
- [Loading Related Data](https://learn.microsoft.com/en-us/ef/core/querying/related-data/)
