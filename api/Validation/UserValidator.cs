using ITSupportDesk.Api.Contracts;
using ITSupportDesk.Api.Domain;

namespace ITSupportDesk.Api.Validation;

public static class UserValidator
{
    public static string? Validate(CreateUserRequest? request)
    {
        if (request == null)
            return "La solicitud está vacía.";

        var username = request.Username?.Trim() ?? "";

        if (username.Length < 3 || username.Length > 30 ||
            !username.All(c => char.IsLetterOrDigit(c) || c is '.' or '_' or '-'))
        {
            return "El usuario debe tener de 3 a 30 caracteres: letras, números, punto, guion o guion bajo.";
        }

        if (string.IsNullOrWhiteSpace(request.DisplayName) ||
            request.DisplayName.Trim().Length > 60)
        {
            return "El nombre es obligatorio y no puede pasar de 60 caracteres.";
        }

        if (request.Password == null || request.Password.Length < 8 || request.Password.Length > 100)
            return "La contraseña debe tener entre 8 y 100 caracteres.";

        if (!Roles.All.Contains(request.Role?.Trim()))
            return "Rol no válido.";

        return null;
    }
}
