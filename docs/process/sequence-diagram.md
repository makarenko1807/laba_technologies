# Діаграми послідовності системи бронювання квитків

## 1. Бронювання квитка

```mermaid
sequenceDiagram
    actor User as Користувач
    participant Client as EnergyAccounting.Client
    participant API as EnergyAccounting.Api
    participant Service as BookingService
    participant Repository as Repository
    participant DB as Database

    User->>Client: Вводить ID рейсу та номер місця
    Client->>API: POST /api/bookings
    API->>Service: CreateBookingAsync()
    Service->>Repository: Перевірка доступності місця
    Repository->>DB: Отримання інформації про місце
    DB-->>Repository: Дані про місце
    Repository-->>Service: Результат перевірки

    alt Місце доступне
        Service->>Repository: Збереження бронювання
        Repository->>DB: Запис бронювання
        DB-->>Repository: Підтвердження
        Repository-->>Service: Бронювання створено
        Service-->>API: Успішний результат
        API-->>Client: Результат бронювання
        Client-->>User: Повідомлення про успішне бронювання
    else Місце недоступне
        Service-->>API: Відмова
        API-->>Client: Помилка бронювання
        Client-->>User: Повідомлення про відмову
    end
```

## 2. Отримання детальної інформації про рейс

```mermaid
sequenceDiagram
    actor User as Користувач
    participant Client as EnergyAccounting.Client
    participant Facade as TripApiFacade
    participant API as EnergyAccounting.Api

    User->>Client: Вводить ID рейсу
    Client->>Facade: GetTripByIdAsync(tripId)
    Facade->>API: GET /api/trips/{id}
    API->>API: Отримання детальної інформації про рейс
    API-->>Facade: JSON з даними рейсу та місць
    Facade->>Facade: Десеріалізація у TripResponse
    Note over Facade: Зберігаються TotalSeats, AvailableSeats та Seats
    Facade-->>Client: TripResponse
    Client-->>User: Відображення деталей рейсу та доступності місць
```

## Пояснення

У першому сценарії користувач через клієнтську програму надсилає запит на бронювання квитка. Запит передається серверу через маршрут `POST /api/bookings`. Сервер обробляє його за допомогою `BookingService`, перевіряє доступність місця та виконує операцію бронювання.

У другому сценарії користувач вводить ID рейсу, після чого клієнт викликає метод `GetTripByIdAsync()` класу `TripApiFacade`. Фасад надсилає HTTP-запит до маршруту `GET /api/trips/{id}`. Сервер повертає детальну інформацію про рейс, включно із загальною кількістю місць, кількістю доступних місць та інформацією про кожне місце.

Отримані дані десеріалізуються у модель `TripResponse`. Виправлення, виконане під час лабораторної роботи 8, забезпечує збереження інформації про місця під час десеріалізації та її подальше відображення в клієнтській програмі.
