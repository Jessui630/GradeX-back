using System.Security.Cryptography;
using System.Text;
using GradeX.Application.Acreditaciones;
using GradeX.Application.Cuentas;
using GradeX.Application.Sesiones;
using GradeX.Application.Workflow;
using GradeX.Infrastructure.Persistence;
using GradeX.Infrastructure.Persistence.Commands;
using GradeX.Infrastructure.Security;
using GradeX.Infrastructure.Storage;
using Microsoft.EntityFrameworkCore;

namespace GradeX.Tests;

public sealed class AcreditacionRecuperacionSqlTests
{
    [LocalDbFact]
    public async Task EspecialistaSeRegistraPendienteYCompletaAcreditacionConCategoria()
    {
        await using var db = await SqlIntegration.AbrirContextoAsync();
        var sufijo = Guid.NewGuid().ToString("N")[..10];
        var correo = $"acreditacion-{sufijo}@example.test";
        var correoAdmin = $"admin-acreditacion-{sufijo}@example.test";
        var carpeta = Path.Combine(Path.GetTempPath(), $"gradex-acreditacion-{sufijo}");
        Directory.CreateDirectory(carpeta);
        var idUsuario = 0;
        var idAdmin = 0;

        try
        {
            var registro = await new RegistroCuentaStore(db).RegistrarAsync(
                "Especialista de prueba", correo, "hash-de-prueba",
                "ESPECIALISTA", CancellationToken.None);
            Assert.Equal(EstadoRegistroCuenta.Exito, registro.Estado);
            idUsuario = registro.IdUsuario!.Value;
            Assert.True(await db.UsuarioRols.AnyAsync(ur =>
                ur.IdUsuario == idUsuario && ur.IdRolNavigation.Nombre == "Especialista"));
            var especialista = await db.Especialista.SingleAsync(e => e.IdUsuario == idUsuario);
            Assert.Equal("PERFIL_INCOMPLETO", especialista.EstadoAcreditacion);
            Assert.Equal("PENDIENTE", especialista.Estado);

            var admin = await new RegistroCuentaStore(db, "Administrador").RegistrarAsync(
                "Administrador de prueba", correoAdmin, "hash-de-prueba",
                CancellationToken.None);
            idAdmin = admin.IdUsuario!.Value;

            var categoria = await db.Categoria.AsNoTracking()
                .FirstAsync(c => c.Activa);
            var storage = new LocalDocumentoAcreditacionStorage(carpeta);
            var store = new AcreditacionStore(db, storage, new NotificacionWriter(db));

            var perfil = await store.GuardarPerfilAsync(idUsuario,
                new PerfilEspecialistaDatos(
                    "Especialista técnico", "Certificación técnica de prueba",
                    "GradeX Test", 5, "Perfil de prueba para acreditación.", [categoria.IdCategoria]),
                CancellationToken.None);
            Assert.Equal(EstadoOperacionAcreditacion.Exito, perfil.Estado);
            Assert.True(perfil.Datos!.PerfilCompleto);

            var pdf = Encoding.UTF8.GetBytes("%PDF-1.4\nGradeX test document\n%%EOF");
            using var contenido = new MemoryStream(pdf);
            var documento = await store.AgregarDocumentoAsync(idUsuario,
                new DatosDocumentoAcreditacion(
                    categoria.IdCategoria, "CERTIFICADO_TECNICO",
                    "certificado.pdf", "application/pdf", pdf.Length, contenido),
                CancellationToken.None);
            Assert.Equal(EstadoOperacionAcreditacion.Exito, documento.Estado);
            Assert.Single(documento.Datos!.Documentos);

            var enviado = await store.EnviarAsync(idUsuario, CancellationToken.None);
            Assert.Equal(EstadoOperacionAcreditacion.Exito, enviado.Estado);
            Assert.Equal("PENDIENTE_REVISION", enviado.Datos!.EstadoAcreditacion);
            Assert.True(await db.Notificacions.AnyAsync(n => n.IdUsuario == idUsuario &&
                n.IdTipoNotificacionNavigation.Codigo == FlujoGradeX.TiposNotificacion.Acreditacion));

            var aprobado = await store.ResolverAdminAsync(
                especialista.IdEspecialista, idAdmin,
                AccionAcreditacionAdmin.Aprobar,
                new DatosResolucionAcreditacion([categoria.IdCategoria],
                    "Documentación de prueba verificada."),
                CancellationToken.None);
            Assert.Equal(EstadoOperacionAcreditacion.Exito, aprobado.Estado);
            Assert.Equal("ACREDITADO", aprobado.Datos!.EstadoAcreditacion);
            Assert.Contains(aprobado.Datos.Categorias,
                c => c.IdCategoria == categoria.IdCategoria && c.Estado == "APROBADA");
            Assert.True(await db.EspecialidadEspecialista.AnyAsync(e =>
                e.IdEspecialista == especialista.IdEspecialista &&
                e.IdCategoria == categoria.IdCategoria && e.Activa));

            var suspendido = await store.ResolverAdminAsync(
                especialista.IdEspecialista, idAdmin,
                AccionAcreditacionAdmin.Suspender,
                new DatosResolucionAcreditacion(null, "Suspensión de prueba."),
                CancellationToken.None);
            Assert.Equal(EstadoOperacionAcreditacion.Exito, suspendido.Estado);
            Assert.Equal("SUSPENDIDO", suspendido.Datos!.EstadoAcreditacion);
            Assert.False(await db.EspecialidadEspecialista.AnyAsync(e =>
                e.IdEspecialista == especialista.IdEspecialista && e.Activa));

            var reactivado = await store.ResolverAdminAsync(
                especialista.IdEspecialista, idAdmin,
                AccionAcreditacionAdmin.Reactivar,
                new DatosResolucionAcreditacion(null, "Reactivación de prueba."),
                CancellationToken.None);
            Assert.Equal(EstadoOperacionAcreditacion.Exito, reactivado.Estado);
            Assert.Equal("ACREDITADO", reactivado.Datos!.EstadoAcreditacion);
        }
        finally
        {
            if (idUsuario > 0)
                await LimpiarAsync(db, idUsuario);
            if (idAdmin > 0)
                await LimpiarAsync(db, idAdmin);
            if (Directory.Exists(carpeta))
                Directory.Delete(carpeta, true);
        }
    }

    [LocalDbFact]
    public async Task TokenDeRecuperacionEsDeUsoUnicoYVence()
    {
        await using var db = await SqlIntegration.AbrirContextoAsync();
        var sufijo = Guid.NewGuid().ToString("N")[..10];
        var correo = $"recuperacion-{sufijo}@example.test";
        var idUsuario = 0;
        try
        {
            idUsuario = await SqlIntegration.CrearUsuarioAsync(db, correo);
            var store = new RecuperacionContrasenaStore(db);
            var creado = await store.CrearTokenAsync(
                correo, TimeSpan.FromMinutes(30), CancellationToken.None);
            Assert.NotNull(creado);
            Assert.False(string.IsNullOrWhiteSpace(creado!.Token));

            var hashAnterior = await db.Usuarios.AsNoTracking()
                .Where(u => u.IdUsuario == idUsuario)
                .Select(u => u.PasswordHash)
                .SingleAsync();
            var hashNuevo = new ContrasenaHasher().Hash("Nueva-Contrasena-Segura-2026!");
            var resultado = await store.RestablecerAsync(
                creado.Token, hashNuevo, CancellationToken.None);
            Assert.Equal(EstadoRestablecerContrasena.Exito, resultado);
            Assert.NotEqual(hashAnterior, await db.Usuarios.AsNoTracking()
                .Where(u => u.IdUsuario == idUsuario)
                .Select(u => u.PasswordHash)
                .SingleAsync());

            var repetido = await store.RestablecerAsync(
                creado.Token, hashNuevo, CancellationToken.None);
            Assert.Equal(EstadoRestablecerContrasena.TokenInvalido, repetido);

            var vencido = await store.CrearTokenAsync(
                correo, TimeSpan.FromMinutes(30), CancellationToken.None);
            await db.TokenRecuperacionContrasenas
                .Where(t => t.IdUsuario == idUsuario && t.FechaUso == null)
                .ExecuteUpdateAsync(update => update.SetProperty(
                    t => t.FechaExpiracion, DateTime.UtcNow.AddMinutes(-1)));
            var expirado = await store.RestablecerAsync(
                vencido!.Token, hashNuevo, CancellationToken.None);
            Assert.Equal(EstadoRestablecerContrasena.TokenInvalido, expirado);
        }
        finally
        {
            if (idUsuario > 0)
                await SqlIntegration.LimpiarUsuarioAsync(db, correo);
        }
    }

    private static async Task LimpiarAsync(GradeXDbContext db, int idUsuario)
    {
        var idEspecialista = await db.Especialista.AsNoTracking()
            .Where(e => e.IdUsuario == idUsuario)
            .Select(e => (int?)e.IdEspecialista)
            .SingleOrDefaultAsync();
        if (idEspecialista is not null)
        {
            await db.DocumentoAcreditacions
                .Where(d => d.IdEspecialista == idEspecialista).ExecuteDeleteAsync();
            await db.HistorialAcreditacions
                .Where(h => h.IdEspecialista == idEspecialista).ExecuteDeleteAsync();
            await db.AcreditacionCategorias
                .Where(a => a.IdEspecialista == idEspecialista).ExecuteDeleteAsync();
            await db.EspecialidadEspecialista
                .Where(e => e.IdEspecialista == idEspecialista).ExecuteDeleteAsync();
            await db.Especialista
                .Where(e => e.IdEspecialista == idEspecialista).ExecuteDeleteAsync();
        }
        var correo = await db.Usuarios.AsNoTracking()
            .Where(u => u.IdUsuario == idUsuario)
            .Select(u => u.Correo)
            .SingleAsync();
        await SqlIntegration.LimpiarUsuarioAsync(db, correo);
    }
}
