using System.Data;
using System.Security.Cryptography;
using System.Text;
using GradeX.Application.Sesiones;
using GradeX.Infrastructure.Persistence;
using GradeX.Infrastructure.Persistence.Models;
using Microsoft.EntityFrameworkCore;

namespace GradeX.Infrastructure.Persistence.Commands;

public sealed class RecuperacionContrasenaStore(GradeXDbContext db)
    : IRecuperacionContrasenaStore
{
    public async Task<TokenRecuperacionCreado?> CrearTokenAsync(
        string correo, TimeSpan vigencia, CancellationToken cancellationToken)
    {
        var usuario = await db.Usuarios
            .AsNoTracking()
            .Where(u => u.Correo == correo && u.Activo)
            .Select(u => new { u.IdUsuario, u.Correo, u.NombreCompleto })
            .SingleOrDefaultAsync(cancellationToken);
        if (usuario is null)
            return null;

        var token = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
            .Replace('+', '-')
            .Replace('/', '_')
            .TrimEnd('=');
        var ahora = DateTime.UtcNow;

        await using var transaction = await db.Database.BeginTransactionAsync(
            IsolationLevel.Serializable, cancellationToken);
        await db.TokenRecuperacionContrasenas
            .Where(t => t.IdUsuario == usuario.IdUsuario && t.FechaUso == null)
            .ExecuteUpdateAsync(update => update.SetProperty(t => t.FechaUso, ahora),
                cancellationToken);

        db.TokenRecuperacionContrasenas.Add(new TokenRecuperacionContrasena
        {
            IdUsuario = usuario.IdUsuario,
            TokenHash = Hash(token),
            FechaCreacion = ahora,
            FechaExpiracion = ahora.Add(vigencia)
        });
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new TokenRecuperacionCreado(token, usuario.Correo, usuario.NombreCompleto);
    }

    public async Task<EstadoRestablecerContrasena> RestablecerAsync(
        string token, string passwordHash, CancellationToken cancellationToken)
    {
        var hash = Hash(token);
        var ahora = DateTime.UtcNow;
        await using var transaction = await db.Database.BeginTransactionAsync(
            IsolationLevel.Serializable, cancellationToken);

        var registro = await db.TokenRecuperacionContrasenas
            .Where(t => t.TokenHash == hash && t.FechaUso == null &&
                t.FechaExpiracion > ahora &&
                t.IdUsuarioNavigation.Activo)
            .Select(t => new { t.IdToken, t.IdUsuario })
            .SingleOrDefaultAsync(cancellationToken);
        if (registro is null)
        {
            await transaction.RollbackAsync(cancellationToken);
            return EstadoRestablecerContrasena.TokenInvalido;
        }

        var actualizados = await db.Usuarios
            .Where(u => u.IdUsuario == registro.IdUsuario && u.Activo)
            .ExecuteUpdateAsync(update => update
                .SetProperty(u => u.PasswordHash, passwordHash)
                .SetProperty(u => u.FechaActualizacion, ahora),
                cancellationToken);
        if (actualizados == 0)
        {
            await transaction.RollbackAsync(cancellationToken);
            return EstadoRestablecerContrasena.TokenInvalido;
        }

        await db.SesionUsuarios
            .Where(s => s.IdUsuario == registro.IdUsuario && s.FechaRevocacion == null)
            .ExecuteUpdateAsync(update => update
                .SetProperty(s => s.FechaRevocacion, ahora),
                cancellationToken);

        await db.TokenRecuperacionContrasenas
            .Where(t => t.IdUsuario == registro.IdUsuario && t.FechaUso == null)
            .ExecuteUpdateAsync(update => update
                .SetProperty(t => t.FechaUso, ahora),
                cancellationToken);

        await transaction.CommitAsync(cancellationToken);
        return EstadoRestablecerContrasena.Exito;
    }

    private static string Hash(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
