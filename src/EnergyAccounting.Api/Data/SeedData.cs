
using EnergyAccounting.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace EnergyAccounting.Api.Data;

//доповнення лр4
public static class SeedData
{
    public static async Task InitializeAsync(AppDbContext context)
    {
        if (await context.Trips.AnyAsync())
        {
            return;
        }

        DateTime tomorrow = DateTime.Today.AddDays(1);
        DateTime dayAfterTomorrow = DateTime.Today.AddDays(2);

        var trips = new List<Trip>
        {
            new Trip
            {
                Id = 1,
                FromCity = "Київ",
                ToCity = "Львів",
                DepartureAt = tomorrow.AddHours(8),
                ArrivalAt = tomorrow.AddHours(14),
                Stops = "Житомир, Рівне",
                Platform = "Платформа 1",
                Price = 650,
                Seats = new List<Seat>
                {
                    new Seat { Id = 1, TripId = 1, SeatNumber = "1", IsAvailable = true },
                    new Seat { Id = 2, TripId = 1, SeatNumber = "2", IsAvailable = true },
                    new Seat { Id = 3, TripId = 1, SeatNumber = "3", IsAvailable = false }
                }
            },

            new Trip
            {
                Id = 2,
                FromCity = "Київ",
                ToCity = "Львів",
                DepartureAt = tomorrow.AddHours(15),
                ArrivalAt = tomorrow.AddHours(21),
                Stops = "Житомир, Дубно",
                Platform = "Платформа 2",
                Price = 720,
                Seats = new List<Seat>
                {
                    new Seat { Id = 4, TripId = 2, SeatNumber = "1", IsAvailable = true },
                    new Seat { Id = 5, TripId = 2, SeatNumber = "2", IsAvailable = true }
                }
            },

            new Trip
            {
                Id = 3,
                FromCity = "Житомир",
                ToCity = "Київ",
                DepartureAt = dayAfterTomorrow.AddHours(9),
                ArrivalAt = dayAfterTomorrow.AddHours(11),
                Stops = "Без зупинок",
                Platform = "Платформа 3",
                Price = 250,
                Seats = new List<Seat>
                {
                    new Seat { Id = 6, TripId = 3, SeatNumber = "1", IsAvailable = true },
                    new Seat { Id = 7, TripId = 3, SeatNumber = "2", IsAvailable = true }
                }
            }
        };

        context.Trips.AddRange(trips);

        await context.SaveChangesAsync();
    }
}
