using GradeX.Application.Cuentas;

namespace GradeX.Application.Sesiones;

public sealed record TokenRecuperacionCreado(
    string Token,
    string Correo,
    string NombreCompleto);

public enum EstadoRestablecerContrasena
{
    Exito,
    TokenInvalido,
    ContrasenaInvalida,
    ServicioNoDisponible
}

public sealed record ResultadoRestablecerContrasena(
    EstadoRestablecerContrasena Estado,
    string? Detalle = null);

public interface IRecuperacionContrasenaStore
{
    Task<TokenRecuperacionCreado?> CrearTokenAsync(
        string correo, TimeSpan vigencia, CancellationToken cancellationToken);

    Task<EstadoRestablecerContrasena> RestablecerAsync(
        string token, string passwordHash, CancellationToken cancellationToken);
}

public sealed record DatosSolicitudRecuperacion(string? Correo);

public sealed record DatosRestablecimiento(string? Token, string? Contrasena);

public sealed class SolicitarRecuperacionContrasena(
    IRecuperacionContrasenaStore store,
    IEmailSender correos)
{
    public async Task EjecutarAsync(
        DatosSolicitudRecuperacion datos, string enlaceBase,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(datos);
        var correo = NormalizarCorreo(datos.Correo);
        if (correo is null)
            return;

        var token = await store.CrearTokenAsync(
            correo, TimeSpan.FromMinutes(30), cancellationToken);
        if (token is null)
            return;

        var enlace = $"{enlaceBase.TrimEnd('/')}/restablecer?token={Uri.EscapeDataString(token.Token)}";
        await correos.EnviarRecuperacionAsync(
            token.Correo, token.NombreCompleto, enlace, cancellationToken);
    }

    private static string? NormalizarCorreo(string? valor)
    {
        var correo = valor?.Trim();
        if (string.IsNullOrEmpty(correo) || correo.Length > 254)
            return null;
        return correo.Contains('@', StringComparison.Ordinal)
            ? correo.ToLowerInvariant()
            : null;
    }
}

public sealed class RestablecerContrasena(
    IRecuperacionContrasenaStore store,
    IContrasenaHasher hasher,
    IContrasenaComprometida contrasenas)
{
    public async Task<ResultadoRestablecerContrasena> EjecutarAsync(
        DatosRestablecimiento datos, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(datos);
        var token = datos.Token?.Trim();
        if (string.IsNullOrWhiteSpace(token) || token.Length > 256)
            return new ResultadoRestablecerContrasena(
                EstadoRestablecerContrasena.TokenInvalido);

        var contrasena = NormalizarContrasena(datos.Contrasena);
        if (contrasena is null)
            return new ResultadoRestablecerContrasena(
                EstadoRestablecerContrasena.ContrasenaInvalida,
                "La contraseña debe tener entre 15 y 128 caracteres.");

        var comprobacion = await contrasenas.EstaComprometidaAsync(
            contrasena, cancellationToken);
        if (comprobacion == EstadoContrasenaComprometida.Comprometida)
            return new ResultadoRestablecerContrasena(
                EstadoRestablecerContrasena.ContrasenaInvalida,
                "La contraseña no cumple las reglas de seguridad.");
        if (comprobacion != EstadoContrasenaComprometida.NoEncontrada)
            return new ResultadoRestablecerContrasena(
                EstadoRestablecerContrasena.ServicioNoDisponible,
                "No fue posible verificar la contraseña en este momento.");

        var estado = await store.RestablecerAsync(
            token, hasher.Hash(contrasena), cancellationToken);
        return new ResultadoRestablecerContrasena(estado);
    }

    private static string? NormalizarContrasena(string? valor)
    {
        if (string.IsNullOrWhiteSpace(valor)) return null;
        try
        {
            var normalizada = valor.Normalize(System.Text.NormalizationForm.FormC);
            var longitud = normalizada.EnumerateRunes().Count();
            return longitud is < 15 or > 128 ||
                normalizada.EnumerateRunes().Any(System.Text.Rune.IsControl)
                ? null
                : normalizada;
        }
        catch (ArgumentException)
        {
            return null;
        }
    }
}
