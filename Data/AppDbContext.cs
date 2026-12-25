using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Diagnostics;
using System.IO;
using Курсовой_проект.Models;

namespace Курсовой_проект.Data;

public class AppDbContext : DbContext
{
    // Таблица пакетов.
    public DbSet<Packet> Packets => Set<Packet>();
    // Таблица протоколов.
    public DbSet<Protocol> Protocols => Set<Protocol>();
    // Таблица сессий.
    public DbSet<Capture> Captures => Set<Capture>();
    // Таблица журнала импорта.
    public DbSet<ImportLog> ImportLogs => Set<ImportLog>();

    // Вызывается один раз при создании контекста.
    protected override void OnConfiguring(DbContextOptionsBuilder options)
    {
        // Собираем полный путь к файлу traffic.db.
        string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "traffic.db");

        // Настройка контекста.
        options

            // Указываем, что используем SQLite и файл по собранному пути.
            .UseSqlite($"Data Source={path}")

            // Включаем вывод SQL-запросов в окно Debug.
            .LogTo(message => Debug.WriteLine(message), LogLevel.Information)

            // Разрешаем EF Core показывать значения параметров в логах.
            .EnableSensitiveDataLogging();
    }

    // Метод настройки связей между таблицами.
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Настраиваем связь Packet -> Protocol
        modelBuilder.Entity<Packet>()
            // У одного пакета есть один протокол.
            .HasOne(p => p.Protocol)
            // У протокола может быть много пакетов.
            .WithMany()
            // Внешний ключ в Packet — это ProtocolId.
            .HasForeignKey(p => p.ProtocolId)
            // Запрещаем удалять протокол, если на него ссылаются пакеты.
            .OnDelete(DeleteBehavior.Restrict);

        // Настраиваем связь Packet -> Capture.
        modelBuilder.Entity<Packet>()
            // У одного пакета есть одна сессия.
            .HasOne(p => p.Capture)
            // У сессии много пакетов.
            .WithMany(c => c.Packets)
            // Внешний ключ в Packet — это CaptureId.
            .HasForeignKey(p => p.CaptureId)
            // При удалении сессии удаляем все её пакеты.
            .OnDelete(DeleteBehavior.Cascade);
    }
}