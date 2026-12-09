using ITSupportDesk.Api.Domain;
using ITSupportDesk.Api.Security;
using Microsoft.EntityFrameworkCore;

namespace ITSupportDesk.Api.Data;

// Contraseñas públicas del modo demo (Seed:DemoAccounts=true). Están en un repositorio
// público a propósito: sirven para que cualquiera pruebe la app, nunca para producción.
public static class DemoCredentials
{
    public const string AdminPassword = "Demo-Admin-2026";
    public const string TechnicianPassword = "Demo-Tecnico-2026";
}

public static class DbInitializer
{
    // Aplica las migraciones pendientes y crea los usuarios iniciales
    public static async Task InitializeAsync(IServiceProvider services, IConfiguration config)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        await db.Database.MigrateAsync();

        if (!await db.Users.AnyAsync())
        {
            // Contraseñas iniciales, por orden de prioridad:
            //   1) Seed:AdminPassword / Seed:TechnicianPassword (configuración o variables de entorno)
            //   2) Modo demo (Seed:DemoAccounts=true): contraseñas fijas y públicas, solo para demostraciones
            //   3) Aleatorias, mostradas una sola vez en la consola (valor por defecto)
            var demoMode = config.GetValue<bool>("Seed:DemoAccounts");

            var adminPassword = config["Seed:AdminPassword"]
                ?? (demoMode ? DemoCredentials.AdminPassword : PasswordGenerator.Create());
            var techPassword = config["Seed:TechnicianPassword"]
                ?? (demoMode ? DemoCredentials.TechnicianPassword : PasswordGenerator.Create());

            db.Users.Add(new User
            {
                Username = "admin",
                DisplayName = "Admin principal",
                Role = Roles.Admin,
                PasswordHash = PasswordHasher.Hash(adminPassword),
                CreatedAt = DateTime.Now
            });

            db.Users.Add(new User
            {
                Username = "tecnico",
                DisplayName = "Soporte nivel 1",
                Role = Roles.Technician,
                PasswordHash = PasswordHasher.Hash(techPassword),
                CreatedAt = DateTime.Now
            });

            await db.SaveChangesAsync();

            Console.WriteLine();
            Console.WriteLine("==================================================");

            if (demoMode)
            {
                Console.WriteLine(" MODO DEMO: cuentas con contraseñas PÚBLICAS (no usar en producción)");
                Console.WriteLine($"   admin   / {adminPassword}");
                Console.WriteLine($"   tecnico / {techPassword}");
            }
            else
            {
                Console.WriteLine(" USUARIOS INICIALES (esta es la única vez que se muestran)");
                Console.WriteLine($"   admin   / {adminPassword}");
                Console.WriteLine($"   tecnico / {techPassword}");
            }

            Console.WriteLine("==================================================");
            Console.WriteLine();
        }

        // Opcional: tickets de ejemplo para demostraciones (Seed:DemoTickets=true)
        if (config.GetValue<bool>("Seed:DemoTickets") && !await db.Tickets.AnyAsync())
            await SeedDemoTicketsAsync(db);
    }

    private static async Task SeedDemoTicketsAsync(AppDbContext db)
    {
        var samples = new (string Requester, string Title, string Category, string Priority, string Status, string Description)[]
        {
            ("Laura Gómez", "La computadora no enciende", "Hardware", "Urgente", "Pendiente", "Al presionar el botón de encendido no hay ninguna luz."),
            ("Carlos Ruiz", "No puedo imprimir en el piso 2", "Impresoras", "Media", "En proceso", "La impresora aparece sin conexión desde esta mañana."),
            ("Marta Díaz", "Instalar Office en equipo nuevo", "Software", "Baja", "Resuelto", "Equipo recién entregado, falta instalar la suite."),
            ("Pedro Salas", "Sin internet en sala de juntas", "Red e Internet", "Alta", "En proceso", "El Wi-Fi no conecta y el cable de red tampoco responde."),
            ("Ana Torres", "Pantalla parpadea", "Hardware", "Media", "Pendiente", "El monitor parpadea cada pocos segundos."),
            ("Luis Herrera", "Olvidé mi contraseña del correo", "Software", "Alta", "Resuelto", "No puedo entrar al correo corporativo."),
            ("Sofía Vega", "Solicitud de segundo monitor", "Hardware", "Baja", "Pendiente", "Necesito un segundo monitor para el área de diseño."),
            ("Jorge Mena", "VPN se desconecta constantemente", "Red e Internet", "Alta", "Pendiente", "Trabajo remoto y la VPN se cae cada 10 minutos."),
            ("Elena Cruz", "Escáner no es reconocido", "Impresoras", "Media", "Resuelto", "Windows no detecta el escáner multifunción."),
            ("Diego Paredes", "Consulta sobre licencias", "Otros", "Baja", "Resuelto", "¿Cuántas licencias de Adobe quedan disponibles?"),
            ("Valeria Ortiz", "El sistema contable se cierra solo", "Software", "Urgente", "En proceso", "Se cierra al generar el reporte mensual."),
            ("Raúl Campos", "Cable de red dañado", "Hardware", "Baja", "Pendiente", "El cable del puesto 14 está roto.")
        };

        var now = DateTime.Now;
        var index = 0;

        foreach (var s in samples)
        {
            var created = now.AddHours(-(samples.Length - index) * 7);
            index++;

            var ticket = new Ticket
            {
                Requester = s.Requester,
                Title = s.Title,
                Category = s.Category,
                Priority = s.Priority,
                Status = s.Status,
                Description = s.Description,
                CreatedAt = created,
                CreatedBy = "tecnico",
                UpdatedBy = "tecnico",
                UpdatedAt = created
            };

            db.Tickets.Add(ticket);
            await db.SaveChangesAsync();

            db.TicketHistory.Add(new TicketHistory
            {
                TicketId = ticket.Id,
                Username = "tecnico",
                DisplayName = "Soporte nivel 1",
                Action = "Creó",
                Detail = $"Ticket «{ticket.Title}»",
                CreatedAt = created
            });

            if (s.Status != "Pendiente")
            {
                db.TicketHistory.Add(new TicketHistory
                {
                    TicketId = ticket.Id,
                    Username = "tecnico",
                    DisplayName = "Soporte nivel 1",
                    Action = "Cambió estado",
                    Detail = $"Pendiente → {s.Status}",
                    CreatedAt = created.AddHours(2)
                });

                ticket.UpdatedAt = created.AddHours(2);
            }

            await db.SaveChangesAsync();
        }
    }
}
