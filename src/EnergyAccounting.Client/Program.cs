
using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

namespace EnergyAccounting.Client
{
    internal class Program
    {
        private static readonly HttpClient client = new HttpClient();
        private static string serverUrl = "http://localhost:5100";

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
                Console.WriteLine("5. Детальна інформація про рейс"); //доповнення лр7
                Console.WriteLine("0. Вихід");
                Console.Write("Оберіть дію: ");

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
                        await ShowTripDetails(); //доповнення лр7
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

        static async Task BookTicket()
        {
            Console.Clear();
            Console.WriteLine("=== БРОНЮВАННЯ КВИТКА ===");

            Console.Write("Введіть ID рейсу: ");
            string? tripInput = Console.ReadLine();

            if (!int.TryParse(tripInput, out int tripId) || tripId <= 0)
            {
                Console.WriteLine("Помилка: ID рейсу має бути додатним числом.");
                Pause();
                return;
            }

            Console.Write("Введіть номер місця: ");
            string? seatId = Console.ReadLine();

            if (string.IsNullOrWhiteSpace(seatId))
            {
                Console.WriteLine("Помилка: номер місця не може бути пустим.");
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
                    await client.PostAsJsonAsync("/api/bookings", request);

                if (response.StatusCode == HttpStatusCode.Created)
                {
                    var booking =
                        await response.Content.ReadFromJsonAsync<BookingResponse>();

                    Console.WriteLine("\nБронювання успішно створено!");

                    if (booking != null)
                    {
                        Console.WriteLine($"ID бронювання: {booking.Id}");
                        Console.WriteLine($"Рейс: {booking.TripId}");
                        Console.WriteLine($"Місце: {booking.SeatId}");
                        Console.WriteLine($"Дата створення: {booking.CreatedAt}");
                    }
                }
                else if (response.StatusCode == HttpStatusCode.Conflict)
                {
                    Console.WriteLine("\nВідмова: це місце вже заброньоване.");
                    Console.WriteLine("Будь ласка, оберіть інше місце.");
                }
                else
                {
                    string error = await response.Content.ReadAsStringAsync();
                    Console.WriteLine($"\nСервер повернув статус: {(int)response.StatusCode}");
                    Console.WriteLine(error);
                }
            }
            catch (HttpRequestException)
            {
                Console.WriteLine("\nНе вдалося підключитися до сервера.");
                Console.WriteLine("Переконайтеся, що сервер запущений.");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Виникла помилка: {ex.Message}");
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

            if (string.IsNullOrWhiteSpace(from))
            {
                Console.WriteLine("Введіть місто відправлення.");
                Pause();
                return;
            }

            Console.Write("Місто прибуття: ");
            string? to = Console.ReadLine();

            if (string.IsNullOrWhiteSpace(to))
            {
                Console.WriteLine("Введіть місто прибуття.");
                Pause();
                return;
            }

            Console.Write("Дата поїздки (yyyy-MM-dd): ");
            string? date = Console.ReadLine();

            if (!DateOnly.TryParseExact(date, "yyyy-MM-dd", out DateOnly parsedDate))
            {
                Console.WriteLine("Неправильна дата. Приклад: 2026-12-03");
                Pause();
                return;
            }

            string url =
                $"/api/trips?from={Uri.EscapeDataString(from.Trim())}" +
                $"&to={Uri.EscapeDataString(to.Trim())}" +
                $"&date={parsedDate:yyyy-MM-dd}";

            try
            {
                HttpResponseMessage response = await client.GetAsync(url);

                if (response.IsSuccessStatusCode)
                {
                    var trips =
                        await response.Content.ReadFromJsonAsync<List<TripResponse>>();

                    Console.WriteLine("\n=== ЗНАЙДЕНІ РЕЙСИ ===");

                    if (trips == null || trips.Count == 0)
                    {
                        Console.WriteLine("За заданими параметрами рейсів не знайдено.");
                    }
                    else
                    {
                        foreach (var trip in trips)
                        {
                            Console.WriteLine("--------------------------------");
                            Console.WriteLine($"ID рейсу: {trip.Id}");
                            Console.WriteLine($"Маршрут: {trip.FromCity} — {trip.ToCity}");
                            Console.WriteLine($"Відправлення: {trip.DepartureAt:dd.MM.yyyy HH:mm}");
                            Console.WriteLine($"Прибуття: {trip.ArrivalAt:dd.MM.yyyy HH:mm}");
                            Console.WriteLine($"Зупинки: {trip.Stops}");
                            Console.WriteLine($"Платформа: {trip.Platform}");
                            Console.WriteLine($"Ціна: {trip.Price} грн");
                        }

                        Console.WriteLine("--------------------------------");
                        Console.WriteLine($"Знайдено рейсів: {trips.Count}");
                    }
                }
                else
                {
                    string error = await response.Content.ReadAsStringAsync();
                    Console.WriteLine($"Помилка сервера: {(int)response.StatusCode}");
                    Console.WriteLine(error);
                }
            }
            catch (HttpRequestException)
            {
                Console.WriteLine("\nНе вдалося підключитися до сервера.");
                Console.WriteLine("Переконайтеся, що сервер запущений.");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Виникла помилка: {ex.Message}");
            }

            Pause();
        }

        //доповнення лр7: отримання детальної інформації про рейс
        static async Task ShowTripDetails()
        {
            Console.Clear();
            Console.WriteLine("=== ДЕТАЛЬНА ІНФОРМАЦІЯ ПРО РЕЙС ===");

            Console.Write("Введіть ID рейсу: ");
            string? input = Console.ReadLine();

            if (!int.TryParse(input, out int tripId) || tripId <= 0)
            {
                Console.WriteLine("Помилка: ID рейсу має бути додатним числом.");
                Pause();
                return;
            }

            try
            {
                //доповнення лр7: запит до маршруту GET /api/trips/{id}
                HttpResponseMessage response =
                    await client.GetAsync($"/api/trips/{tripId}");

                string responseBody =
                    await response.Content.ReadAsStringAsync();

                if (response.StatusCode == HttpStatusCode.OK)
                {
                    using JsonDocument document = JsonDocument.Parse(responseBody);

                    Console.WriteLine("\n=== ДЕТАЛІ РЕЙСУ ===");
                    PrintJsonObject(document.RootElement);
                }
                else if (response.StatusCode == HttpStatusCode.NotFound)
                {
                    Console.WriteLine("\nРейс із таким ID не знайдено.");
                }
                else if (response.StatusCode == HttpStatusCode.BadRequest)
                {
                    Console.WriteLine("\nСервер відхилив некоректний ID рейсу.");
                    Console.WriteLine(responseBody);
                }
                else
                {
                    Console.WriteLine($"\nПомилка сервера: {(int)response.StatusCode}");
                    Console.WriteLine(responseBody);
                }
            }
            catch (HttpRequestException)
            {
                Console.WriteLine("\nНе вдалося підключитися до сервера.");
                Console.WriteLine("Переконайтеся, що сервер запущений.");
            }
            catch (JsonException)
            {
                Console.WriteLine("\nНе вдалося прочитати відповідь сервера.");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Виникла помилка: {ex.Message}");
            }

            Pause();
        }

        //доповнення лр7: виведення полів DTO, включно зі списком місць
        static void PrintJsonObject(JsonElement element)
        {
            if (element.ValueKind != JsonValueKind.Object)
            {
                Console.WriteLine(element.ToString());
                return;
            }

            foreach (JsonProperty property in element.EnumerateObject())
            {
                string displayName = property.Name switch
                {
                    "Id" => "ID рейсу",
                    "FromCity" => "Місто відправлення",
                    "ToCity" => "Місто прибуття",
                    "DepartureAt" => "Час відправлення",
                    "ArrivalAt" => "Час прибуття",
                    "Stops" => "Зупинки",
                    "Platform" => "Платформа",
                    "Price" => "Ціна",
                    "Seats" => "Місця",
                    "SeatNumber" => "Номер місця",
                    "IsAvailable" => "Доступне",
                    "Available" => "Доступне",
                    _ => property.Name
                };

                if (property.Value.ValueKind == JsonValueKind.Array)
                {
                    Console.WriteLine($"\n{displayName}:");

                    int index = 1;
                    foreach (JsonElement item in property.Value.EnumerateArray())
                    {
                        Console.WriteLine($"  --- Елемент {index} ---");
                        PrintJsonObject(item);
                        index++;
                    }

                    if (index == 1)
                    {
                        Console.WriteLine("  Дані відсутні.");
                    }
                }
                else if (property.Value.ValueKind == JsonValueKind.Object)
                {
                    Console.WriteLine($"\n{displayName}:");
                    PrintJsonObject(property.Value);
                }
                else
                {
                    string value = property.Value.ValueKind switch
                    {
                        JsonValueKind.True => "Так",
                        JsonValueKind.False => "Ні",
                        JsonValueKind.Null => "Немає",
                        _ => property.Value.ToString()
                    };

                    Console.WriteLine($"{displayName}: {value}");
                }
            }
        }

        // Перегляд історії бронювань
        static async Task ShowBookingsHistory()
        {
            Console.Clear();
            Console.WriteLine("=== ІСТОРІЯ БРОНЮВАНЬ ===");

            try
            {
                HttpResponseMessage response = await client.GetAsync("/api/bookings");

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
                            string statusText = b.Status == 1 ? "Скасовано" : "Активне";

                            Console.WriteLine("--------------------------------");
                            Console.WriteLine($"ID: {b.Id}");
                            Console.WriteLine($"Рейс: {b.TripId} | Місце: {b.SeatId} | Статус: {statusText}");
                            Console.WriteLine($"Створено: {b.CreatedAt:dd.MM.yyyy HH:mm}");

                            if (b.CancelledAt.HasValue)
                            {
                                Console.WriteLine($"Скасовано: {b.CancelledAt:dd.MM.yyyy HH:mm}");
                            }
                        }
                    }
                }
                else
                {
                    Console.WriteLine($"Помилка сервера: {(int)response.StatusCode}");
                }
            }
            catch (HttpRequestException)
            {
                Console.WriteLine("\nНе вдалося підключитися до сервера.");
                Console.WriteLine("Переконайтеся, що сервер запущений.");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Виникла помилка: {ex.Message}");
            }

            Pause();
        }

        // Скасування активного бронювання
        static async Task CancelBooking()
        {
            Console.Clear();
            Console.WriteLine("=== СКАСУВАННЯ БРОНЮВАННЯ ===");

            Console.Write("Введіть ID бронювання (GUID): ");
            string? input = Console.ReadLine();

            if (!Guid.TryParse(input?.Trim(), out Guid bookingId) || bookingId == Guid.Empty)
            {
                Console.WriteLine("Помилка: некоректний формат GUID.");
                Pause();
                return;
            }

            try
            {
                HttpResponseMessage response =
                    await client.PostAsync($"/api/bookings/{bookingId}/cancel", null);

                string body = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    Console.WriteLine("\nУспіх: бронювання скасовано, місце звільнено та збережено в БД!");
                    Console.WriteLine(body);
                }
                else if (response.StatusCode == HttpStatusCode.Conflict)
                {
                    Console.WriteLine("\nВідмова (409 Conflict): це бронювання вже було скасовано раніше.");
                }
                else if (response.StatusCode == HttpStatusCode.NotFound)
                {
                    Console.WriteLine("\nПомилка (404 Not Found): бронювання з таким ID не знайдено.");
                }
                else
                {
                    Console.WriteLine($"\nПомилка {(int)response.StatusCode}: {body}");
                }
            }
            catch (HttpRequestException)
            {
                Console.WriteLine("\nНе вдалося підключитися до сервера.");
                Console.WriteLine("Переконайтеся, що сервер запущений.");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Виникла помилка: {ex.Message}");
            }

            Pause();
        }

        static void Pause()
        {
            Console.WriteLine("\nНатисніть Enter, щоб продовжити...");
            Console.ReadLine();
        }
    }

    public class BookingResponse
    {
        public Guid Id { get; set; }
        public int TripId { get; set; }
        public string SeatId { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
    }

    public class TripResponse
    {
        public int Id { get; set; }
        public string FromCity { get; set; } = string.Empty;
        public string ToCity { get; set; } = string.Empty;
        public DateTime DepartureAt { get; set; }
        public DateTime ArrivalAt { get; set; }
        public string Stops { get; set; } = string.Empty;
        public string Platform { get; set; } = string.Empty;
        public decimal Price { get; set; }

        //доповнення лр8
        // Детальна інформація про кількість і доступність місць.
        public int TotalSeats { get; set; }
        public int AvailableSeats { get; set; }
        public List<TripSeatResponse> Seats { get; set; } = new();
    }

    //доповнення лр8
    // Модель одного місця у детальній інформації про рейс.
    public class TripSeatResponse
    {
        public string SeatNumber { get; set; } = string.Empty;
        public bool IsAvailable { get; set; }
    }

    public class BookingHistoryItem
    {
        public Guid Id { get; set; }
        public int TripId { get; set; }
        public string SeatId { get; set; } = string.Empty;
        public int Status { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? CancelledAt { get; set; }
    }
}
