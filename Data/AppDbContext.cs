using System.IO;
using Microsoft.EntityFrameworkCore;
using Курсовой_проект.Models;

namespace Курсовой_проект.Data;

public class AppDbContext : DbContext
{
    public DbSet<Packet> Packets => Set<Packet>();
    public DbSet<Protocol> Protocols => Set<Protocol>();
    public DbSet<Capture> Captures => Set<Capture>();
    public DbSet<ImportLog> ImportLogs => Set<ImportLog>();

    protected override void OnConfiguring(DbContextOptionsBuilder options)
    {
        string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "traffic.db");
        options.UseSqlite($"Data Source={path}");
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Packet>()
            .HasOne(p => p.Protocol)
            .WithMany()
            .HasForeignKey(p => p.ProtocolId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Packet>()
            .HasOne(p => p.Capture)
            .WithMany(c => c.Packets)
            .HasForeignKey(p => p.CaptureId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}