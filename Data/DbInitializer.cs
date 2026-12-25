using Курсовой_проект.Models;

namespace Курсовой_проект.Data;

// Статический класс начальной инициализации базы.
public static class DbInitializer
{
    // Метод вызывается при старте приложения из App.xaml.cs.
    public static void Initialize()
    {
        // using гарантирует, что подключение закроется после работы.
        using var db = new AppDbContext();
        // Создаёт базу и таблицы, если их ещё нет.
        // Если база уже есть, ничего не делает.
        db.Database.EnsureCreated();

        // Проверяем, есть ли хотя бы один протокол.
        if (!db.Protocols.Any())
        {
            // Добавляем сразу несколько протоколов.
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