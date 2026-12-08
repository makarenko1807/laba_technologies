# Матриця простежуваності вимог (RTM)

| ID вимоги | Опис вимоги                                                     | Критерій приймання | Реалізація                                            | Тестування                                     | Документація    |
| --------- | --------------------------------------------------------------- | ------------------ | ----------------------------------------------------- | ---------------------------------------------- | --------------- |
| FR-02     | Пошук рейсів за містом відправлення, містом прибуття та датою   | AC-02              | GET /api/trips, TripSearchService, Trip, AppDbContext | SearchAsync_ExistingRoute_ReturnsTrips         | FR-02-search.md |
| NFR-01    | Результати пошуку повинні повертатися до 3 секунд у 95% запитів | AC-08              | Фільтрація рейсів у TripSearchService                 | Потребує окремого навантажувального тестування | FR-02-search.md |
| FR-04    | Перегляд історії бронювань та скасування активних зі збереженням у SQLite | AC-04 | POST /api/bookings/{id}/cancel, GET /api/bookings, BookingService.CancelBookingAsync, BookingRepository.CancelAsync | CancelBookingAsync_ActiveBooking_CancelsAndFreesSeat, CancelBookingAsync_AlreadyCancelled_ReturnsConflict | s1.md, UC-02-sqlite-protocol.md |

## Відповідальний учасник

Учасник 2 — Чорноус Анастасія.

## Результат

Реалізовано серверний endpoint пошуку рейсів, клієнтський пункт меню та автоматизовані тести основних сценаріїв пошуку.

Примітка: відповідність NFR-01 потребує окремої перевірки продуктивності під навантаженням.
