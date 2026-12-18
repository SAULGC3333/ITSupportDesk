using ITSupportDesk.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace ITSupportDesk.Api.Data;

// Puente entre el código C# y SQLite. Todos los endpoints reciben esta clase por inyección de
// dependencias (registrada en Program.cs) y la usan para consultar y guardar datos.
public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<Ticket> Tickets => Set<Ticket>();
    public DbSet<User> Users => Set<User>();
    public DbSet<TicketHistory> TicketHistory => Set<TicketHistory>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Este pedazo de código crea índices para que las consultas frecuentes sean rápidas:
        // buscar el historial de un ticket, filtrar tickets por estado y encontrar usuarios por nombre.
        // IMPORTANTE: cualquier cambio de modelo exige una migración nueva (CI lo verifica).
        modelBuilder.Entity<TicketHistory>()
            .HasIndex(h => h.TicketId);

        modelBuilder.Entity<Ticket>()
            .HasIndex(t => t.Status);

        modelBuilder.Entity<User>()
            .HasIndex(u => u.Username)
            .IsUnique(); // la base de datos misma impide dos usuarios con el mismo nombre
    }
}
