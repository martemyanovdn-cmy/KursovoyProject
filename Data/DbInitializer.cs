using Курсовой_проект.Models;

namespace Курсовой_проект.Data;

public static class DbInitializer
{
    public static void Initialize()
    {
        using var db = new AppDbContext();
        db.Database.EnsureCreated();

        if (!db.Protocols.Any())
        {
            db.Protocols.AddRange(
                new Protocol { Name = "TCP", Layer = 4 },
                new Protocol { Name = "UDP", Layer = 4 },
                new Protocol { Name = "ICMP", Layer = 3 },
                new Protocol { Name = "DNS", Layer = 7, DefaultPort = 53 },
                new Protocol { Name = "HTTP", Layer = 7, DefaultPort = 80 }
            );
            db.SaveChanges();
        }
    }
}