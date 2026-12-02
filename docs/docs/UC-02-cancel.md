# UC-02: Скасування бронювання квитка

## Діаграма послідовності фактичної реалізації

```mermaid
sequenceDiagram
    actor User as Користувач
    participant Client as ConsoleClient (Program.cs)
    participant API as Minimal API (POST /api/bookings/{id}/cancel)
    participant Service as BookingService
    participant DB as AppDbContext (InMemory)

    User->>Client: Обирає пункт "3. Скасувати бронювання" та вводить ID
    Client->>API: POST /api/bookings/{id}/cancel
    API->>API: Guid.TryParse(id)
    alt Некоректний формат ID
        API-->>Client: 400 Bad Request
        Client-->>User: Виводить повідомлення про помилку формату
    else Формат ID коректний
        API->>Service: CancelBooking(bookingId, db)
        Service->>Service: Пошук бронювання у колекції bookings (lock)
        alt Бронювання не знайдено
            Service-->>API: BookingStatus.NotFound
            API-->>Client: 404 Not Found
            Client-->>User: Повідомлення "Бронювання не знайдено"
        else Бронювання вже має статус "Cancelled"
            Service-->>API: BookingStatus.AlreadyCancelled
            API-->>Client: 400 Bad Request
            Client-->>User: Відмова "Бронювання вже скасовано"
        else Бронювання активне ("Active")
            Service->>Service: booking.Status = "Cancelled"
            Service->>DB: Пошук Seat за TripId та SeatNumber
            DB-->>Service: Seat
            Service->>DB: seat.IsAvailable = true, SaveChanges()
            Service-->>API: BookingStatus.Cancelled (Booking)
            API-->>Client: 200 OK (JSON з оновленим бронюванням)
            Client-->>User: Підтвердження скасування та звільнення місця
        end
    end