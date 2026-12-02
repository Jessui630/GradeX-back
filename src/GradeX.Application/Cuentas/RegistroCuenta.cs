namespace GradeX.Application.Cuentas;

public sealed class RegistroCuenta(
    string? nombreCompleto,
    string? correo,
    string? contrasena,
    string? tipoCuenta = null)
{
    public string? NombreCompleto { get; } = nombreCompleto;
    public string? Correo { get; } = correo;
    public string? Contrasena { get; } = contrasena;
    public string? TipoCuenta { get; } = tipoCuenta;
}

public enum EstadoRegistroCuenta
{
    Exito,
    NombreInvalido,
    CorreoInvalido,
    ContrasenaInvalida,
    TipoCuentaInvalido,
    CorreoDuplicado,
    RolNoDisponible,
    ComprobacionContrasenaNoDisponible
}

public sealed record ResultadoRegistroCuenta(EstadoRegistroCuenta Estado, int? IdUsuario = null);
