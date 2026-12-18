using System.Security.Cryptography;

namespace ITSupportDesk.Api.Security;

// Contraseñas con PBKDF2 + sal aleatoria. Nunca se guarda la contraseña real.
public static class PasswordHasher
{
    private const int SaltSize = 16;
    private const int HashSize = 32;
    private const int Iterations = 210_000;

    // Hash de relleno para igualar el tiempo cuando el usuario no existe
    private static readonly string DummyHash = Hash("relleno-no-usar");

    // Este pedazo de código se usa al crear usuarios (UserEndpoints y DbInitializer). El texto
    // guardado lleva versión, iteraciones, sal y hash, para poder subir la seguridad en el futuro
    // sin invalidar contraseñas viejas.
    public static string Hash(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(SaltSize);

        var hash = Rfc2898DeriveBytes.Pbkdf2(
            password, salt, Iterations, HashAlgorithmName.SHA256, HashSize);

        return $"v1.{Iterations}.{Convert.ToBase64String(salt)}.{Convert.ToBase64String(hash)}";
    }

    // Por aquí pasa cada intento de login (AuthEndpoints). Verify recibe null cuando el usuario
    // no existe y compara contra el hash de relleno: así tarda igual y no se puede adivinar
    // qué usuarios existen midiendo tiempos de respuesta.
    public static bool Verify(string password, string? storedHash)
    {
        var parts = (storedHash ?? DummyHash).Split('.');

        if (parts.Length != 4 || parts[0] != "v1" || !int.TryParse(parts[1], out var iterations))
            return false;

        var salt = Convert.FromBase64String(parts[2]);
        var expected = Convert.FromBase64String(parts[3]);

        var actual = Rfc2898DeriveBytes.Pbkdf2(
            password, salt, iterations, HashAlgorithmName.SHA256, expected.Length);

        // FixedTimeEquals compara en tiempo constante, para no filtrar información por tiempos.
        var matches = CryptographicOperations.FixedTimeEquals(actual, expected);

        // Si no había hash guardado, el resultado nunca es válido
        return storedHash != null && matches;
    }
}
