```markdown
# Фактична структура програмного продукту (Class Diagram)

Діаграму побудовано на основі фактичної реалізації проєкту (reverse engineering коду ЛР №4).

```mermaid
classDiagram
    class Trip {
        +int Id
        +string FromCity
        +string ToCity
        +DateTime DepartureAt
        +DateTime ArrivalAt
        +string Stops
        +string Platform
        +decimal Price
        +List~Seat~ Seats
    }

    class Seat {
        +int Id
        +int TripId
        +string SeatNumber
        +bool IsAvailable
        +Trip? Trip
    }

    class Booking {
        +Guid Id
        +int TripId
        +string SeatId
        +string Status
        +DateTime CreatedAt
    }

    class AppDbContext {
        +DbSet~Trip~ Trips
        +DbSet~Seat~ Seats
        +DbSet~Booking~ Bookings
        #OnModelCreating(ModelBuilder)
    }

    class TripSearchService {
        -AppDbContext _context
        +SearchAsync(string?, string?, DateOnly?) Task~List~Trip~~
    }

    class BookingService {
        -List~Booking~ bookings
        -object bookingsLock
        +CreateBooking(int, string?) BookingResult
        +CancelBooking(Guid, AppDbContext?) BookingResult
        +GetAllBookings() List~Booking~
    }

    Trip "1" --> "0..*" Seat : містить
    AppDbContext --> Trip : керує
    AppDbContext --> Seat : керує
    AppDbContext --> Booking : керує
    TripSearchService --> AppDbContext : використовує
    BookingService --> Booking : зберігає в пам'яті
    BookingService ..> AppDbContext : оновлює статус Seat