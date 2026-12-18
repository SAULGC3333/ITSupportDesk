using System.Security.Cryptography;

namespace ITSupportDesk.Api.Security;

// Genera contraseñas aleatorias para los usuarios iniciales
public static class PasswordGenerator
{
    // Se omiten a propósito los caracteres que se confunden al leerlos (l, 1, I, O, 0), porque
    // esta contraseña se imprime en consola y la persona la tiene que copiar o teclear.
    private const string Chars = "abcdefghijkmnpqrstuvwxyzABCDEFGHJKLMNPQRSTUVWXYZ23456789";

    public static string Create(int length = 14)
    {
        var chars = new char[length];

        for (var i = 0; i < length; i++)
            // RandomNumberGenerator es criptográficamente seguro (Random normal sería predecible).
            chars[i] = Chars[RandomNumberGenerator.GetInt32(Chars.Length)];

        return new string(chars);
    }
}
