
using EnergyAccounting.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace EnergyAccounting.Api.Data;

public static class SeedData
{
    public static async Task InitializeAsync(AppDbContext context)
    {
        DateTime tomorrow = DateTime.Today.AddDays(1);

        var routes = new[]
        {
            // Початкові демонстраційні рейси
            (1, "Київ", "Львів", 8, 0, 6, 0, "Житомир, Рівне", 650m, "Local"),
            (1, "Київ", "Львів", 15, 0, 6, 0, "Житомир, Дубно", 720m, "Local"),
            (2, "Житомир", "Київ", 9, 0, 2, 0, "Без зупинок", 250m, "Local"),

            // Україна
            (1, "Київ", "Одеса", 7, 0, 7, 0, "Умань, Миколаїв", 750m, "Local"),
            (1, "Київ", "Харків", 8, 0, 5, 0, "Полтава", 550m, "Local"),
            (1, "Київ", "Дніпро", 9, 0, 6, 0, "Полтава", 600m, "Local"),
            (1, "Київ", "Полтава", 10, 0, 3, 0, "Без зупинок", 350m, "Local"),
            (1, "Київ", "Чернігів", 11, 0, 2, 0, "Без зупинок", 250m, "Local"),
            (1, "Київ", "Ужгород", 6, 0, 12, 0, "Житомир, Львів", 1100m, "Local"),
            (1, "Львів", "Одеса", 7, 0, 10, 0, "Тернопіль, Вінниця", 900m, "Local"),
            (1, "Львів", "Івано-Франківськ", 9, 0, 4, 0, "Стрий", 350m, "Local"),
            (1, "Львів", "Ужгород", 8, 0, 5, 0, "Мукачево", 450m, "Local"),
            (1, "Одеса", "Київ", 8, 0, 7, 0, "Умань", 750m, "Local"),
            (1, "Харків", "Київ", 7, 0, 5, 0, "Полтава", 550m, "Local"),
            (1, "Дніпро", "Київ", 9, 0, 6, 0, "Полтава", 600m, "Local"),
            (1, "Дніпро", "Одеса", 10, 0, 6, 0, "Миколаїв", 650m, "Local"),
            (1, "Чернівці", "Львів", 8, 0, 6, 0, "Івано-Франківськ", 500m, "Local"),

            // Міжнародні рейси
            (1, "Київ", "Варшава", 5, 0, 10, 0, "Житомир, Люблін", 1800m, "International"),
            (1, "Київ", "Краків", 6, 0, 11, 0, "Львів, Жешув", 1900m, "International"),
            (1, "Київ", "Прага", 7, 0, 16, 0, "Львів, Краків", 2600m, "International"),
            (1, "Київ", "Берлін", 5, 0, 19, 0, "Варшава, Познань", 2800m, "International"),
            (1, "Київ", "Будапешт", 7, 0, 14, 0, "Львів, Ужгород", 2200m, "International"),
            (1, "Київ", "Кишинів", 8, 0, 10, 0, "Вінниця, Одеса", 1600m, "International"),
            (1, "Львів", "Варшава", 8, 0, 7, 0, "Люблін", 1200m, "International"),
            (1, "Львів", "Прага", 9, 0, 10, 0, "Краків, Брно", 1700m, "International"),
            (1, "Львів", "Відень", 10, 0, 11, 0, "Краків, Брно", 1800m, "International"),
            (1, "Ужгород", "Будапешт", 8, 0, 5, 0, "Без зупинок", 900m, "International"),
            (1, "Одеса", "Кишинів", 9, 0, 7, 0, "Без зупинок", 850m, "International"),
            (1, "Київ", "Братислава", 6, 0, 16, 0, "Львів, Краків", 2500m, "International"),
            (1, "Варшава", "Берлін", 8, 0, 6, 0, "Познань", 1400m, "International"),
            (1, "Прага", "Відень", 10, 0, 5, 0, "Брно", 900m, "International"),
            (1, "Краків", "Будапешт", 12, 0, 7, 0, "Кошице", 1300m, "International")
        };

        int index = 0;

        foreach (var route in routes)
        {
            DateTime departure = tomorrow
                .AddDays(route.Item1 - 1)
                .AddHours(route.Item4)
                .AddMinutes(route.Item5);

            DateTime arrival = departure
                .AddHours(route.Item6)
                .AddMinutes(route.Item7);

            bool exists = await context.Trips.AnyAsync(t =>
                t.FromCity == route.Item2 &&
                t.ToCity == route.Item3 &&
                t.DepartureAt == departure &&
                t.TripType == route.Item10);

            if (exists)
                continue;

            index++;

            var trip = new Trip
            {
                FromCity = route.Item2,
                ToCity = route.Item3,
                DepartureAt = departure,
                ArrivalAt = arrival,
                Stops = route.Item8,
                Platform = $"Платформа {(index % 6) + 1}",
                Price = route.Item9,
                TripType = route.Item10,
                Seats = Enumerable.Range(1, 10)
                    .Select(number => new Seat
                    {
                        SeatNumber = number.ToString(),
                        IsAvailable = true
                    })
                    .ToList()
            };

            context.Trips.Add(trip);
        }

        await context.SaveChangesAsync();
    }
}
