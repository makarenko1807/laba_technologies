# EnergyAccounting — система бронювання автобусних квитків

## Опис проєкту

Командний навчальний проєкт — система бронювання автобусних квитків, розроблена на C# та ASP.NET Core.

Система містить серверний API та консольний клієнт.

## Реалізовані можливості

### Пошук рейсів

- Пошук за містом відправлення.
- Пошук за містом прибуття.
- Фільтрація за датою.
- Відображення маршруту, часу відправлення та прибуття.
- Відображення проміжних зупинок, платформи та ціни.

### Бронювання

- Створення бронювання за ID рейсу та номером місця.
- Перевірка зайнятості місця.
- Відповідь 201 Created при успіху.
- Відповідь 409 Conflict, якщо місце вже зайняте.

## Технології

- C#
- .NET 10
- ASP.NET Core Minimal API
- Entity Framework Core InMemory
- HttpClient
- xUnit

## Структура проєкту

```text
laba_technologies/
│
├── src/
│   ├── EnergyAccounting.Api/
│   └── EnergyAccounting.Client/
│
├── tests/
│   └── EnergyAccounting.Tests/
│
├── docs/
│
├── README.md
└── EnergyAccounting.slnx
```

## Вимоги

Для запуску потрібен .NET SDK 10.

Перевірити встановлену версію:

```powershell
dotnet --version
```

## Запуск сервера

Відкрий термінал у корені проєкту та виконай:

```powershell
dotnet run --project src/EnergyAccounting.Api/EnergyAccounting.Api.csproj --launch-profile http
```

Сервер буде доступний за адресою:

`http://localhost:5100`

## Запуск клієнта

Відкрий другий термінал у корені проєкту:

```powershell
dotnet run --project src/EnergyAccounting.Client/EnergyAccounting.Client.csproj
```

У меню можна обрати:

1. Забронювати квиток.
2. Пошук рейсів.
3. Вихід.

## Приклад пошуку

```text
Місто відправлення: Київ
Місто прибуття: Львів
Дата поїздки: 2026-12-03
```

## Перевірка тестів

У корені проєкту виконай:

```powershell
dotnet test
```

## Публікація

Сервер:

```powershell
dotnet publish src/EnergyAccounting.Api/EnergyAccounting.Api.csproj -c Release -o publish/api
```

Клієнт:

```powershell
dotnet publish src/EnergyAccounting.Client/EnergyAccounting.Client.csproj -c Release -o publish/client
```

## Особливості зберігання даних

У версії 1 використовується база даних InMemory.

Тестові рейси створюються під час запуску сервера.

Дані, які зберігаються в оперативній пам'яті, не є постійним сховищем. Після зупинки або перезапуску сервера вони можуть бути втрачені.

## Документація

- `docs/requirements.md` — вимоги до системи.
- `docs/UC-01-booking.md` — сценарій бронювання.
- `docs/FR-02-search.md` — сценарій пошуку рейсів.
- `docs/traceability.md` — матриця простежуваності вимог.
