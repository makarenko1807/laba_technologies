# Матриця простежуваності вимог (RTM)

| ID вимоги | Опис вимоги                                                               | Критерій приймання | Реалізація                                                                                                    | Тестування                                                                                                                                                                                                         | Документація                            |
| --------- | ------------------------------------------------------------------------- | ------------------ | ------------------------------------------------------------------------------------------------------------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------ | --------------------------------------- |
| FR-02     | Пошук рейсів за містом відправлення, містом прибуття та датою             | AC-02              | GET /api/trips, TripSearchService, Trip, AppDbContext                                                         | SearchAsync_ExistingRoute_ReturnsTrips                                                                                                                                                                             | FR-02-search.md                         |
| NFR-01    | Результати пошуку повертаються до 3 секунд у 95% запитів                  | AC-08              | Фільтрація у TripSearchService                                                                                | Потребує окремого навантажувального тестування                                                                                                                                                                     | FR-02-search.md                         |
| FR-04     | Перегляд історії бронювань та скасування активних зі збереженням у SQLite | AC-04              | GET /api/bookings, POST /api/bookings/{id}/cancel, BookingService, BookingRepository                          | CancelBookingAsync_ActiveBooking_CancelsAndFreesSeat; CancelBookingAsync_AlreadyCancelled_ReturnsConflict                                                                                                          | s1.md, UC-02-sqlite-protocol.md         |
| FR-05     | Адміністратор може додавати та редагувати рейси                           | AC-05              | POST /api/trips, PUT /api/trips/{id}, TripManagementService, TripRepository, TripValidationRule, AppDbContext | CreateTrip_ValidRequest_SavesTripAndSeats; CreateTrip_InvalidRequest_DoesNotSaveTrip; CreateTrip_SeatInsertRejected_RollsBackEverything; UpdateTrip_ExistingTrip_ChangesData; UpdateTrip_UnknownId_ReturnsNotFound | US-05-trip-management.md, sprints/s2.md |

## Простежуваність FR-05

Предметне правило:

- Rules/TripValidationRule.cs

Модульні тести:

- TripValidationRuleTests.cs

Прикладна служба:

- Services/ITripManagementService.cs
- Services/TripManagementService.cs

Репозиторій:

- Repositories/ITripRepository.cs
- Repositories/TripRepository.cs

Контракт:

- Contracts/UpsertTripRequest.cs

HTTP-інтерфейс:

- POST /api/trips
- PUT /api/trips/{id}

Клієнт:

- EnergyAccounting.Client/Program.cs

Тестування:

- TripValidationRuleTests
- TripManagementServiceTests

## Критерії приймання FR-05

AC-05:
Новий або відредагований рейс стає доступним у пошуку пасажирів.

Додаткові перевірки:

- Некоректні параметри відхиляються предметним правилом.
- Рейс і його місця зберігаються атомарно.
- У разі помилки збереження виконується rollback.
- Дані залишаються доступними після перезапуску API.

## Результат

Реалізація FR-05 включає предметне правило, прикладну службу, репозиторій SQLite, HTTP-ендпоінти та консольний клієнт.

Фактичне проходження інтеграційних тестів і наскрізних сценаріїв фіксується після виконання протоколу Sprint S2.
