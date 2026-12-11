# Діаграма класів — Sprint 3

```mermaid
classDiagram
    class Program {
        -HttpClient client
        +Main(args)
        +BookTicket()
        +SearchTrips()
        +ShowBookingsHistory()
        +CancelBooking()
        +SearchTrips()
        +ShowTripDetails()
        -PrintJsonObject(element)
    }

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
        +List~Booking~ Bookings
    }

    class TripSearchService {
        -AppDbContext context
        +SearchAsync(from, to, date)
        +GetDetailsAsync(id)
    }

    class TripDetailsResponse {
        +int Id
        +string FromCity
        +string ToCity
        +DateTime DepartureAt
        +DateTime ArrivalAt
        +string Stops
        +string Platform
        +decimal Price
        +List~TripSeatResponse~ Seats
    }

    class TripSeatResponse {
        +string SeatNumber
        +bool IsAvailable
    }

    class Seat {
        +int Id
        +int TripId
        +string SeatNumber
        +bool IsAvailable
    }

    class Booking {
        +Guid Id
        +int TripId
        +string SeatId
        +DateTime CreatedAt
        +BookingState Status
    }

    Program ..> TripDetailsResponse : отримує JSON
    Program ..> TripSeatResponse : відображає місця
    TripSearchService ..> Trip : отримує дані
    TripSearchService ..> TripDetailsResponse : формує відповідь
    TripDetailsResponse "1" *-- "*" TripSeatResponse
    Trip "1" *-- "*" Seat
    Trip "1" o-- "*" Booking
    Seat "1" o-- "*" Booking
```
