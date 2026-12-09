using System.Security.Cryptography;

namespace ITSupportDesk.Api.Security;

// Genera contraseñas aleatorias para los usuarios iniciales
public static class PasswordGenerator
{
    private const string Chars = "abcdefghijkmnpqrstuvwxyzABCDEFGHJKLMNPQRSTUVWXYZ23456789";

    public static string Create(int length = 14)
    {
        var chars = new char[length];

        for (var i = 0; i < length; i++)
            chars[i] = Chars[RandomNumberGenerator.GetInt32(Chars.Length)];

        return new string(chars);
    }
}
