
using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

namespace EnergyAccounting.Client;

internal class Program
{
    private static readonly HttpClient client = new();

    // Адреса API. За потреби зміни порт відповідно
    // до адреси, яку показує запуск сервера.
    private static readonly string serverUrl =
        "http://localhost:5100";

    static async Task Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;
        Console.InputEncoding = Encoding.UTF8;

        client.BaseAddress = new Uri(serverUrl);

        bool running = true;

        while (running)
        {
            Console.Clear();

            Console.WriteLine("=== СИСТЕМА БРОНЮВАННЯ КВИТКІВ ===");
            Console.WriteLine("1. Забронювати квиток");
            Console.WriteLine("2. Пошук рейсів");
            Console.WriteLine("3. Історія бронювань");
            Console.WriteLine("4. Скасувати бронювання");
            Console.WriteLine("5. Додати або редагувати рейс");
            Console.WriteLine("0. Вихід");
            Console.Write("\nОберіть дію: ");

            string? choice = Console.ReadLine();

            switch (choice)
            {
                case "1":
                    await BookTicket();
                    break;

                case "2":
                    await SearchTrips();
                    break;

                case "3":
                    await ShowBookingsHistory();
                    break;

                case "4":
                    await CancelBooking();
                    break;

                case "5":
                    await ManageTrips();
                    break;

                case "0":
                    running = false;
                    break;

                default:
                    Console.WriteLine("Невірний пункт меню.");
                    Pause();
                    break;
            }
        }
    }

    // Бронювання квитка
    static async Task BookTicket()
    {
        Console.Clear();
        Console.WriteLine("=== БРОНЮВАННЯ КВИТКА ===");

        Console.Write("Введіть ID рейсу: ");
        string? tripInput = Console.ReadLine();

        if (!int.TryParse(tripInput, out int tripId) || tripId <= 0)
        {
            Console.WriteLine("ID рейсу має бути додатним числом.");
            Pause();
            return;
        }

        Console.Write("Введіть номер місця: ");
        string? seatId = Console.ReadLine();

        if (string.IsNullOrWhiteSpace(seatId))
        {
            Console.WriteLine("Номер місця не може бути порожнім.");
            Pause();
            return;
        }

        var request = new
        {
            TripId = tripId,
            SeatId = seatId.Trim()
        };

        try
        {
            HttpResponseMessage response =
                await client.PostAsJsonAsync(
                    "/api/bookings", request);

            if (response.StatusCode == HttpStatusCode.Created)
            {
                var booking =
                    await response.Content.ReadFromJsonAsync<BookingResponse>();

                Console.WriteLine("\nБронювання успішно створено!");

                if (booking != null)
                {
                    Console.WriteLine($"ID: {booking.Id}");
                    Console.WriteLine($"Рейс: {booking.TripId}");
                    Console.WriteLine($"Місце: {booking.SeatId}");
                    Console.WriteLine($"Дата: {booking.CreatedAt}");
                }
            }
            else if (response.StatusCode == HttpStatusCode.Conflict)
            {
                Console.WriteLine("\nМісце вже заброньоване.");
            }
            else
            {
                Console.WriteLine(
                    await response.Content.ReadAsStringAsync());
            }
        }
        catch (HttpRequestException)
        {
            ShowConnectionError();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Помилка: {ex.Message}");
        }

        Pause();
    }

    // Пошук рейсів
    static async Task SearchTrips()
    {
        Console.Clear();
        Console.WriteLine("=== ПОШУК АВТОБУСНИХ РЕЙСІВ ===");

        Console.Write("Місто відправлення: ");
        string? from = Console.ReadLine();

        Console.Write("Місто прибуття: ");
        string? to = Console.ReadLine();

        if (string.IsNullOrWhiteSpace(from) ||
            string.IsNullOrWhiteSpace(to))
        {
            Console.WriteLine("Заповніть обидва міста.");
            Pause();
            return;
        }

        Console.Write("Дата поїздки (yyyy-MM-dd): ");
        string? date = Console.ReadLine();

        if (!DateOnly.TryParseExact(
            date,
            "yyyy-MM-dd",
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out DateOnly parsedDate))
        {
            Console.WriteLine("Неправильний формат дати.");
            Pause();
            return;
        }

        string url =
            $"/api/trips?from={Uri.EscapeDataString(from.Trim())}" +
            $"&to={Uri.EscapeDataString(to.Trim())}" +
            $"&date={parsedDate:yyyy-MM-dd}";

        try
        {
            var response = await client.GetAsync(url);

            if (response.IsSuccessStatusCode)
            {
                var trips =
                    await response.Content.ReadFromJsonAsync<List<TripResponse>>();

                if (trips == null || trips.Count == 0)
                {
                    Console.WriteLine("Рейсів не знайдено.");
                }
                else
                {
                    foreach (var trip in trips)
                    {
                        PrintTrip(trip);
                    }

                    Console.WriteLine($"\nЗнайдено рейсів: {trips.Count}");
                }
            }
            else
            {
                Console.WriteLine(await response.Content.ReadAsStringAsync());
            }
        }
        catch (HttpRequestException)
        {
            ShowConnectionError();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Помилка: {ex.Message}");
        }

        Pause();
    }

    // Історія бронювань
    static async Task ShowBookingsHistory()
    {
        Console.Clear();
        Console.WriteLine("=== ІСТОРІЯ БРОНЮВАНЬ ===");

        try
        {
            var response = await client.GetAsync("/api/bookings");

            if (response.IsSuccessStatusCode)
            {
                var bookings =
                    await response.Content.ReadFromJsonAsync<List<BookingHistoryItem>>();

                if (bookings == null || bookings.Count == 0)
                {
                    Console.WriteLine("Бронювань поки немає.");
                }
                else
                {
                    foreach (var b in bookings)
                    {
                        string status =
                            b.Status == 1 ? "Скасовано" : "Активне";

                        Console.WriteLine("--------------------------------");
                        Console.WriteLine($"ID: {b.Id}");
                        Console.WriteLine(
                            $"Рейс: {b.TripId} | Місце: {b.SeatId}");
                        Console.WriteLine($"Статус: {status}");
                        Console.WriteLine(
                            $"Створено: {b.CreatedAt:dd.MM.yyyy HH:mm}");

                        if (b.CancelledAt.HasValue)
                        {
                            Console.WriteLine(
                                $"Скасовано: {b.CancelledAt:dd.MM.yyyy HH:mm}");
                        }
                    }
                }
            }
            else
            {
                Console.WriteLine(
                    await response.Content.ReadAsStringAsync());
            }
        }
        catch (HttpRequestException)
        {
            ShowConnectionError();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Помилка: {ex.Message}");
        }

        Pause();
    }

    // Скасування бронювання
    static async Task CancelBooking()
    {
        Console.Clear();
        Console.WriteLine("=== СКАСУВАННЯ БРОНЮВАННЯ ===");

        Console.Write("Введіть ID бронювання (GUID): ");
        string? input = Console.ReadLine();

        if (!Guid.TryParse(input, out Guid bookingId) ||
            bookingId == Guid.Empty)
        {
            Console.WriteLine("Некоректний GUID.");
            Pause();
            return;
        }

        try
        {
            var response = await client.PostAsync(
                $"/api/bookings/{bookingId}/cancel", null);

            string body =
                await response.Content.ReadAsStringAsync();

            if (response.IsSuccessStatusCode)
            {
                Console.WriteLine("Бронювання успішно скасовано!");
                Console.WriteLine(body);
            }
            else if (response.StatusCode == HttpStatusCode.Conflict)
            {
                Console.WriteLine("Бронювання вже скасовано.");
            }
            else if (response.StatusCode == HttpStatusCode.NotFound)
            {
                Console.WriteLine("Бронювання не знайдено.");
            }
            else
            {
                Console.WriteLine(
                    $"Помилка {(int)response.StatusCode}: {body}");
            }
        }
        catch (HttpRequestException)
        {
            ShowConnectionError();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Помилка: {ex.Message}");
        }

        Pause();
    }

    // S2: створення або редагування рейсу
    static async Task ManageTrips()
    {
        Console.Clear();

        Console.WriteLine("=== КЕРУВАННЯ РЕЙСАМИ ===");
        Console.WriteLine("1. Додати новий рейс");
        Console.WriteLine("2. Редагувати наявний рейс");
        Console.Write("\nОберіть дію: ");

        string? action = Console.ReadLine();

        bool isUpdate = action == "2";

        if (action != "1" && action != "2")
        {
            Console.WriteLine("Невірна дія.");
            Pause();
            return;
        }

        int tripId = 0;

        if (isUpdate)
        {
            Console.Write("Введіть ID рейсу для редагування: ");

            if (!int.TryParse(Console.ReadLine(), out tripId) ||
                tripId <= 0)
            {
                Console.WriteLine("Некоректний ID рейсу.");
                Pause();
                return;
            }
        }

        Console.WriteLine("\nВведіть дані рейсу.");

        Console.Write("Місто відправлення: ");
        string? fromCity = Console.ReadLine();

        Console.Write("Місто призначення: ");
        string? toCity = Console.ReadLine();

        if (string.IsNullOrWhiteSpace(fromCity) ||
            string.IsNullOrWhiteSpace(toCity))
        {
            Console.WriteLine("Міста обов'язкові для заповнення.");
            Pause();
            return;
        }

        Console.Write("Час відправлення (dd.MM.yyyy HH:mm): ");
        string? departureInput = Console.ReadLine();

        Console.Write("Час прибуття (dd.MM.yyyy HH:mm): ");
        string? arrivalInput = Console.ReadLine();

        CultureInfo culture =
            CultureInfo.GetCultureInfo("uk-UA");

        if (!DateTime.TryParseExact(
            departureInput,
            "dd.MM.yyyy HH:mm",
            culture,
            DateTimeStyles.None,
            out DateTime departureAt))
        {
            Console.WriteLine("Некоректний час відправлення.");
            Pause();
            return;
        }

        if (!DateTime.TryParseExact(
            arrivalInput,
            "dd.MM.yyyy HH:mm",
            culture,
            DateTimeStyles.None,
            out DateTime arrivalAt))
        {
            Console.WriteLine("Некоректний час прибуття.");
            Pause();
            return;
        }

        Console.Write("Зупинки: ");
        string? stops = Console.ReadLine();

        Console.Write("Платформа: ");
        string? platform = Console.ReadLine();

        Console.Write("Вартість квитка: ");
        string? priceInput = Console.ReadLine();

        if (!decimal.TryParse(
            priceInput,
            NumberStyles.Number,
            culture,
            out decimal price))
        {
            Console.WriteLine("Некоректна вартість.");
            Pause();
            return;
        }

        Console.WriteLine(
            "Номери місць через кому (наприклад: 1,2,3).");

        if (isUpdate)
        {
            Console.WriteLine(
                "Залиште поле порожнім, якщо місця змінювати не потрібно.");
        }

        Console.Write("Місця: ");
        string? seatsInput = Console.ReadLine();

        List<string> seatNumbers = string.IsNullOrWhiteSpace(seatsInput)
            ? new List<string>()
            : seatsInput.Split(',')
                .Select(s => s.Trim())
                .ToList();

        if (!isUpdate && seatNumbers.Count == 0)
        {
            Console.WriteLine("Для нового рейсу потрібно вказати місця.");
            Pause();
            return;
        }

        var request = new UpsertTripRequestClient
        {
            FromCity = fromCity.Trim(),
            ToCity = toCity.Trim(),
            DepartureAt = departureAt,
            ArrivalAt = arrivalAt,
            Stops = stops?.Trim() ?? "",
            Platform = platform?.Trim() ?? "",
            Price = price,
            SeatNumbers = seatNumbers
        };

        try
        {
            HttpResponseMessage response;

            if (isUpdate)
            {
                // PUT — редагування наявного рейсу.
                response = await client.PutAsJsonAsync(
                    $"/api/trips/{tripId}", request);
            }
            else
            {
                // POST — створення нового рейсу.
                response = await client.PostAsJsonAsync(
                    "/api/trips", request);
            }

            string body =
                await response.Content.ReadAsStringAsync();

            if (response.IsSuccessStatusCode)
            {
                var trip =
                    JsonSerializer.Deserialize<TripResponse>(
                        body,
                        new JsonSerializerOptions
                        {
                            PropertyNameCaseInsensitive = true
                        });

                Console.WriteLine(
                    isUpdate
                        ? "\nРейс успішно відредаговано!"
                        : "\nНовий рейс успішно створено!");

                if (trip != null)
                {
                    PrintTrip(trip);
                }

                Console.WriteLine(
                    "Зміни збережено в базі даних.");
            }
            else if (response.StatusCode == HttpStatusCode.BadRequest)
            {
                Console.WriteLine("\nВідмова предметного правила:");
                Console.WriteLine(ReadApiMessage(body));
            }
            else if (response.StatusCode == HttpStatusCode.NotFound)
            {
                Console.WriteLine("\nРейс із таким ID не знайдено.");
            }
            else
            {
                Console.WriteLine(
                    $"\nПомилка сервера: {(int)response.StatusCode}");

                Console.WriteLine(ReadApiMessage(body));
            }
        }
        catch (HttpRequestException)
        {
            ShowConnectionError();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Помилка: {ex.Message}");
        }

        Pause();
    }

    // Відображення інформації про рейс
    static void PrintTrip(TripResponse trip)
    {
        Console.WriteLine("--------------------------------");
        Console.WriteLine($"ID рейсу: {trip.Id}");
        Console.WriteLine(
            $"Маршрут: {trip.FromCity} — {trip.ToCity}");
        Console.WriteLine(
            $"Відправлення: {trip.DepartureAt:dd.MM.yyyy HH:mm}");
        Console.WriteLine(
            $"Прибуття: {trip.ArrivalAt:dd.MM.yyyy HH:mm}");
        Console.WriteLine($"Зупинки: {trip.Stops}");
        Console.WriteLine($"Платформа: {trip.Platform}");
        Console.WriteLine($"Ціна: {trip.Price} грн");
    }

    // Отримання зрозумілого повідомлення від API
    static string ReadApiMessage(string body)
    {
        try
        {
            using JsonDocument document =
                JsonDocument.Parse(body);

            JsonElement root = document.RootElement;

            if (root.TryGetProperty("message", out var message))
                return message.GetString() ?? body;

            if (root.TryGetProperty("detail", out var detail))
                return detail.GetString() ?? body;
        }
        catch
        {
            // Якщо відповідь не JSON, показуємо її як текст.
        }

        return body;
    }

    static void ShowConnectionError()
    {
        Console.WriteLine("\nНе вдалося підключитися до сервера.");
        Console.WriteLine("Перевірте, чи запущений API.");
        Console.WriteLine($"Адреса сервера: {serverUrl}");
    }

    static void Pause()
    {
        Console.WriteLine("\nНатисніть Enter, щоб продовжити...");
        Console.ReadLine();
    }
}

// Модель запиту клієнта для створення та редагування
public class UpsertTripRequestClient
{
    public string FromCity { get; set; } = "";

    public string ToCity { get; set; } = "";

    public DateTime DepartureAt { get; set; }

    public DateTime ArrivalAt { get; set; }

    public string Stops { get; set; } = "";

    public string Platform { get; set; } = "";

    public decimal Price { get; set; }

    public List<string> SeatNumbers { get; set; } = new();
}

public class BookingResponse
{
    public Guid Id { get; set; }

    public int TripId { get; set; }

    public string SeatId { get; set; } = "";

    public DateTime CreatedAt { get; set; }
}

public class TripResponse
{
    public int Id { get; set; }

    public string FromCity { get; set; } = "";

    public string ToCity { get; set; } = "";

    public DateTime DepartureAt { get; set; }

    public DateTime ArrivalAt { get; set; }

    public string Stops { get; set; } = "";

    public string Platform { get; set; } = "";

    public decimal Price { get; set; }
}

public class BookingHistoryItem
{
    public Guid Id { get; set; }

    public int TripId { get; set; }

    public string SeatId { get; set; } = "";

    public int Status { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? CancelledAt { get; set; }
}
