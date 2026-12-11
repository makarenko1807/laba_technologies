# US-05 — Керування автобусними рейсами

## Мета

Надати адміністратору можливість створювати нові рейси та редагувати наявні через консольний клієнт.

## Основний сценарій

1. Адміністратор відкриває консольний клієнт.
2. Обирає пункт «Додати або редагувати рейс».
3. Вибирає створення або редагування.
4. Вводить параметри рейсу.
5. Клієнт формує HTTP-запит.
6. API передає запит прикладній службі.
7. Служба викликає предметне правило TripValidationRule.
8. Якщо правило дозволяє операцію, служба передає зміни репозиторію.
9. Репозиторій зберігає рейс і пов'язані місця в SQLite.
10. API повертає результат клієнту.
11. Клієнт відображає повідомлення про успіх або відмову.

## Діаграма послідовності

```mermaid
sequenceDiagram
    actor Admin as Адміністратор
    participant Client as Консольний клієнт
    participant API as Обробник API
    participant Service as TripManagementService
    participant Rule as TripValidationRule
    participant Repository as TripRepository
    participant DB as SQLite

    Admin->>Client: Вибір створення або редагування
    Client->>Client: Введення даних рейсу

    alt Створення рейсу
        Client->>API: POST /api/trips
    else Редагування рейсу
        Client->>API: PUT /api/trips/{id}
    end

    API->>Service: CreateAsync / UpdateAsync
    Service->>Rule: Validate(trip)

    alt Правило не пройдено
        Rule-->>Service: Повідомлення про помилку
        Service-->>API: Invalid
        API-->>Client: HTTP 400 Bad Request
        Client-->>Admin: Відображення причини відмови
    else Правило пройдено
        Rule-->>Service: null

        Service->>Repository: Збереження змін
        Repository->>DB: INSERT / UPDATE

        opt Створення або зміна місць
            Repository->>DB: INSERT / DELETE Seats
        end

        alt Збереження успішне
            DB-->>Repository: Успішне виконання
            Repository-->>Service: Результат збереження
            Service-->>API: Created / Updated
            API-->>Client: HTTP 201 / 200
            Client-->>Admin: Повідомлення про успіх
        else Помилка бази даних
            DB-->>Repository: Помилка
            Repository-->>Service: DbUpdateException
            Service->>DB: ROLLBACK
            Service-->>API: Failed
            API-->>Client: HTTP 500
            Client-->>Admin: Повідомлення про відмову
        end
    end
```

## Атомарність збереження

Створення рейсу та пов'язаних із ним місць виконується в межах однієї транзакції SQLite.

Якщо під час збереження місць виникає помилка, транзакція відкочується. Таким чином, у базі не залишається рейс без пов'язаних записів.

Для перевірки використовується контрольований тригер test_reject_detail.

## Перевірка результату

- Успішне створення рейсу.
- Успішне редагування рейсу.
- Відмова при некоректних параметрах.
- Відсутність часткового збереження при помилці SQLite.
- Збереження даних після перезапуску сервера.
