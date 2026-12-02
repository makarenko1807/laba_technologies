# Матриця простежуваності вимог (RTM)

| ID вимоги | Опис вимоги                                                     | Критерій приймання | Реалізація                                            | Тестування                                     | Документація    |
| --------- | --------------------------------------------------------------- | ------------------ | ----------------------------------------------------- | ---------------------------------------------- | --------------- |
| FR-02     | Пошук рейсів за містом відправлення, містом прибуття та датою   | AC-02              | GET /api/trips, TripSearchService, Trip, AppDbContext | SearchAsync_ExistingRoute_ReturnsTrips         | FR-02-search.md |
| NFR-01    | Результати пошуку повинні повертатися до 3 секунд у 95% запитів | AC-08              | Фільтрація рейсів у TripSearchService                 | Потребує окремого навантажувального тестування | FR-02-search.md |
| UC-02 | Скасування активного бронювання та звільнення місця | AC-03 | POST /api/bookings/{id}/cancel, BookingService.CancelBooking, Booking, Seat, AppDbContext | CancelBooking_ExistingActiveBooking_ReturnsCancelledAndFreesSeat, CancelBooking_AlreadyCancelledBooking_ReturnsAlreadyCancelled | UC-02-cancel.md, UC-02-test-protocol.md |
## Відповідальний учасник

Учасник 2 — Чорноус Анастасія.

## Результат

Реалізовано серверний endpoint пошуку рейсів, клієнтський пункт меню та автоматизовані тести основних сценаріїв пошуку.

Примітка: відповідність NFR-01 потребує окремої перевірки продуктивності під навантаженням.
