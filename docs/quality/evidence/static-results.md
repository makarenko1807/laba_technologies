
# Результати статичного аналізу SonarQube

## 1. Загальна інформація

- Проєкт: EnergyAccounting
- Інструмент: SonarQube Community Build
- Версія сканера: SonarScanner for .NET 12.1
- Дата перевірки: 12.12.2026
- Кількість знайдених проблем: 9
- Орієнтовний час виправлення: 25 хвилин

## 2. Результати аналізу

| № | Файл | Проблема | Пріоритет | Рівень |
|---|---|---|---|---|
| 1 | EnergyAccounting.Web/Pages/Error.cshtml.cs, рядок 8 | Ensure CSRF protection is not disabled | High | Security |
| 2 | EnergyAccounting.Web/Program.cs, рядок 26 | Await RunAsync instead | Medium | Reliability |
| 3 | EnergyAccounting.Web/wwwroot/js/bookings.js, рядок 194 | Promises must be awaited or handled | Medium | Reliability |
| 4 | src/EnergyAccounting.Api/Program.cs, рядок 358 | Await RunAsync instead | Medium | Reliability |
| 5 | src/EnergyAccounting.Api/Program.cs, рядок 360 | Move WeatherForecast into a named namespace | Medium | Reliability |
| 6 | Migrations/InitialCreate.cs, рядок 73 | Prefer static readonly fields over constant array arguments | Info | Maintainability |
| 7 | Migrations/InitialCreate.cs, рядок 86 | Prefer static readonly fields over constant array arguments | Info | Maintainability |
| 8 | Migrations/InitialCreate.cs, рядок 91 | Prefer static readonly fields over constant array arguments | Info | Maintainability |
| 9 | Migrations/InitialCreate.cs, рядок 98 | Prefer static readonly fields over constant array arguments | Info | Maintainability |

## 3. Розподіл проблем

- High: 1
- Medium: 4
- Info: 4
- Загальна кількість: 9
- Орієнтовні зусилля на виправлення: 25 хвилин.

## 4. Висновок

За результатами статичного аналізу SonarQube виявлено 9 проблем, пов'язаних із безпекою, надійністю та супроводжуваністю програмного забезпечення.

Найвищий пріоритет має зауваження щодо захисту від CSRF у сторінці Error. Також виявлено проблеми обробки асинхронних операцій, структури коду та рекомендації щодо оптимізації згенерованих міграцій.

Виявлені проблеми потребують перевірки та усунення відповідно до їхнього пріоритету.
