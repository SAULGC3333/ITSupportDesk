using System.Collections.Concurrent;

namespace ITSupportDesk.Api.Security;

// Bloquea 5 minutos tras 5 intentos fallidos (por IP y usuario).
// Vive en memoria: se reinicia con la aplicación y no se comparte entre instancias.
public static class LoginThrottle
{
    private const int MaxFailures = 5;
    private static readonly TimeSpan Window = TimeSpan.FromMinutes(5);

    // ConcurrentDictionary porque varias peticiones de login pueden llegar al mismo tiempo.
    // La clave la arma AuthEndpoints ("ip|usuario"); el valor es (fallos, desde cuándo).
    private static readonly ConcurrentDictionary<string, (int Count, DateTime Since)> Attempts = new();

    public static bool IsLocked(string key)
    {
        if (!Attempts.TryGetValue(key, out var entry))
            return false;

        // Si ya pasaron los 5 minutos, se perdona el historial de fallos y se desbloquea.
        if (DateTime.UtcNow - entry.Since > Window)
        {
            Attempts.TryRemove(key, out _);
            return false;
        }

        return entry.Count >= MaxFailures;
    }

    public static void RegisterFailure(string key)
    {
        Attempts.AddOrUpdate(
            key,
            _ => (1, DateTime.UtcNow),
            (_, entry) => DateTime.UtcNow - entry.Since > Window
                ? (1, DateTime.UtcNow)
                : (entry.Count + 1, entry.Since));
    }

    public static void Reset(string key) => Attempts.TryRemove(key, out _);
}
