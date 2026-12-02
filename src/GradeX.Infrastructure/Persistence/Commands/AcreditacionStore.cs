using System.Data;
using System.Security.Cryptography;
using GradeX.Application.Acreditaciones;
using GradeX.Application.Workflow;
using GradeX.Infrastructure.Persistence;
using GradeX.Infrastructure.Persistence.Models;
using Microsoft.EntityFrameworkCore;

namespace GradeX.Infrastructure.Persistence.Commands;

public sealed class AcreditacionStore(
    GradeXDbContext db,
    IDocumentoAcreditacionStorage almacenamiento,
    NotificacionWriter notificaciones) : IAcreditacionStore
{
    private const long TamanoMaximoDocumento = 10 * 1024 * 1024;
    private static readonly string[] ExtensionesPermitidas = [".pdf", ".jpg", ".jpeg", ".png"];

    public async Task<AcreditacionEspecialistaDto?> ObtenerAsync(
        int idUsuario, CancellationToken cancellationToken)
    {
        var especialista = await CargarPorUsuarioAsync(idUsuario, false, cancellationToken);
        return especialista is null ? null : Mapear(especialista);
    }

    public async Task<ResultadoAcreditacion> GuardarPerfilAsync(
        int idUsuario, PerfilEspecialistaDatos datos,
        CancellationToken cancellationToken)
    {
        var especialista = await CargarPorUsuarioAsync(idUsuario, true, cancellationToken);
        if (especialista is null)
            return NoEncontrado();

        if (especialista.EstadoAcreditacion is EstadosAcreditacion.PendienteRevision or
            EstadosAcreditacion.EnRevision)
            return new ResultadoAcreditacion(
                EstadoOperacionAcreditacion.Conflicto,
                Detalle: "La solicitud está en revisión y no admite cambios en este momento.");

        var validacion = ValidarPerfil(datos);
        if (validacion is not null)
            return validacion;

        var categoriaIds = datos.Categorias.Distinct().ToList();
        var categoriasValidas = await db.Categoria
            .AsNoTracking()
            .Where(c => categoriaIds.Contains(c.IdCategoria) && c.Activa)
            .Select(c => c.IdCategoria)
            .ToListAsync(cancellationToken);
        if (categoriasValidas.Count != categoriaIds.Count)
            return new ResultadoAcreditacion(
                EstadoOperacionAcreditacion.DatosInvalidos, "categorias",
                "Una de las categorías no existe o está inactiva.");

        especialista.Profesion = Limpiar(datos.Profesion, 150);
        especialista.FormacionAcademica = Limpiar(datos.FormacionAcademica, 300);
        especialista.Institucion = Limpiar(datos.Institucion, 200);
        especialista.AniosExperiencia = datos.AniosExperiencia;
        especialista.DescripcionProfesional = Limpiar(datos.DescripcionProfesional, 1000);

        var actuales = especialista.AcreditacionCategoria.ToList();
        foreach (var categoria in actuales)
        {
            if (categoriaIds.Contains(categoria.IdCategoria)) continue;
            if (categoria.Estado == EstadosAcreditacionCategoria.Solicitada)
                db.AcreditacionCategorias.Remove(categoria);
        }

        foreach (var idCategoria in categoriaIds)
        {
            var actual = actuales.FirstOrDefault(c => c.IdCategoria == idCategoria);
            if (actual is null)
            {
                db.AcreditacionCategorias.Add(new AcreditacionCategoria
                {
                    IdEspecialista = especialista.IdEspecialista,
                    IdCategoria = idCategoria,
                    Estado = EstadosAcreditacionCategoria.Solicitada,
                    FechaSolicitud = DateTime.UtcNow
                });
            }
            else if (actual.Estado == EstadosAcreditacionCategoria.Rechazada)
            {
                actual.Estado = EstadosAcreditacionCategoria.Solicitada;
                actual.FechaSolicitud = DateTime.UtcNow;
                actual.FechaResolucion = null;
                actual.Observaciones = null;
            }
        }

        if (especialista.EstadoAcreditacion is EstadosAcreditacion.PerfilIncompleto or
            EstadosAcreditacion.Rechazado or EstadosAcreditacion.RequiereCorrecciones)
            especialista.EstadoAcreditacion = EstadosAcreditacion.PerfilIncompleto;

        especialista.IdUsuarioNavigation.FechaActualizacion = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return new ResultadoAcreditacion(
            EstadoOperacionAcreditacion.Exito,
            Datos: await ObtenerAsync(idUsuario, cancellationToken));
    }

    public async Task<ResultadoAcreditacion> AgregarDocumentoAsync(
        int idUsuario, DatosDocumentoAcreditacion datos,
        CancellationToken cancellationToken)
    {
        var especialista = await CargarPorUsuarioAsync(idUsuario, true, cancellationToken);
        if (especialista is null)
            return NoEncontrado();

        if (!TiposDocumentoAcreditacion.Todos.Contains(datos.TipoDocumento))
            return new ResultadoAcreditacion(
                EstadoOperacionAcreditacion.DatosInvalidos, "tipoDocumento",
                "Selecciona un tipo de documento válido.");

        var nombre = Path.GetFileName(datos.NombreOriginal ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(nombre) || nombre.Length > 255 ||
            nombre.Any(char.IsControl))
            return new ResultadoAcreditacion(
                EstadoOperacionAcreditacion.DatosInvalidos, "archivo",
                "El nombre del archivo no es válido.");

        var extension = Path.GetExtension(nombre).ToLowerInvariant();
        if (!ExtensionesPermitidas.Contains(extension))
            return new ResultadoAcreditacion(
                EstadoOperacionAcreditacion.DatosInvalidos, "archivo",
                "Solo se permiten archivos PDF, JPG o PNG.");

        if (datos.TamanoBytes is <= 0 or > TamanoMaximoDocumento)
            return new ResultadoAcreditacion(
                EstadoOperacionAcreditacion.DatosInvalidos, "archivo",
                "El documento debe pesar entre 1 byte y 10 MB.");

        if (datos.IdCategoria is not null)
        {
            var categoriaSolicitada = especialista.AcreditacionCategoria
                .Any(c => c.IdCategoria == datos.IdCategoria);
            if (!categoriaSolicitada)
                return new ResultadoAcreditacion(
                    EstadoOperacionAcreditacion.DatosInvalidos, "idCategoria",
                    "El documento debe asociarse a una categoría solicitada.");
        }

        await using var memoria = new MemoryStream();
        await datos.Contenido.CopyToAsync(memoria, cancellationToken);
        if (memoria.Length != datos.TamanoBytes || memoria.Length == 0)
            return new ResultadoAcreditacion(
                EstadoOperacionAcreditacion.DatosInvalidos, "archivo",
                "El archivo recibido no coincide con el tamaño declarado.");

        var bytes = memoria.ToArray();
        if (!FirmaValida(extension, bytes))
            return new ResultadoAcreditacion(
                EstadoOperacionAcreditacion.DatosInvalidos, "archivo",
                "El contenido del archivo no corresponde a un PDF, JPG o PNG válido.");

        memoria.Position = 0;
        var clave = await almacenamiento.GuardarAsync(memoria, extension, cancellationToken);
        var tipoContenido = TipoContenido(extension);
        var documento = new DocumentoAcreditacion
        {
            IdEspecialista = especialista.IdEspecialista,
            IdCategoria = datos.IdCategoria,
            TipoDocumento = datos.TipoDocumento!,
            NombreOriginal = nombre,
            ClaveAlmacenamiento = clave,
            TipoContenido = tipoContenido,
            TamanoBytes = memoria.Length,
            HashSha256 = Convert.ToHexString(SHA256.HashData(bytes)),
            FechaCarga = DateTime.UtcNow,
            Activo = true
        };
        db.DocumentoAcreditacions.Add(documento);
        await db.SaveChangesAsync(cancellationToken);

        return new ResultadoAcreditacion(
            EstadoOperacionAcreditacion.Exito,
            Datos: await ObtenerAsync(idUsuario, cancellationToken));
    }

    public async Task<DocumentoAcreditacionContenido?> AbrirDocumentoAsync(
        int idUsuario, long idDocumento, CancellationToken cancellationToken)
    {
        var especialista = await db.Especialista
            .AsNoTracking()
            .Where(e => e.IdUsuario == idUsuario)
            .Select(e => new { e.IdEspecialista })
            .SingleOrDefaultAsync(cancellationToken);
        if (especialista is null) return null;

        var documento = await db.DocumentoAcreditacions
            .AsNoTracking()
            .Where(d => d.IdDocumento == idDocumento && d.Activo &&
                d.IdEspecialista == especialista.IdEspecialista)
            .Select(d => new { d.ClaveAlmacenamiento, d.TipoContenido, d.NombreOriginal })
            .SingleOrDefaultAsync(cancellationToken);
        return documento is null
            ? null
            : await AbrirAsync(documento.ClaveAlmacenamiento, documento.TipoContenido,
                documento.NombreOriginal, cancellationToken);
    }

    public async Task<ResultadoAcreditacion> EliminarDocumentoAsync(
        int idUsuario, long idDocumento, CancellationToken cancellationToken)
    {
        var especialista = await CargarPorUsuarioAsync(idUsuario, true, cancellationToken);
        if (especialista is null) return NoEncontrado();
        if (especialista.EstadoAcreditacion is EstadosAcreditacion.PendienteRevision or
            EstadosAcreditacion.EnRevision)
            return new ResultadoAcreditacion(
                EstadoOperacionAcreditacion.Conflicto,
                Detalle: "No puedes eliminar documentos mientras la solicitud está en revisión.");

        var documento = especialista.DocumentoAcreditacion
            .SingleOrDefault(d => d.IdDocumento == idDocumento && d.Activo);
        if (documento is null) return NoEncontrado();

        documento.Activo = false;
        await db.SaveChangesAsync(cancellationToken);
        await almacenamiento.EliminarAsync(documento.ClaveAlmacenamiento, cancellationToken);
        return new ResultadoAcreditacion(
            EstadoOperacionAcreditacion.Exito,
            Datos: await ObtenerAsync(idUsuario, cancellationToken));
    }

    public async Task<ResultadoAcreditacion> EnviarAsync(
        int idUsuario, CancellationToken cancellationToken)
    {
        var especialista = await CargarPorUsuarioAsync(idUsuario, true, cancellationToken);
        if (especialista is null) return NoEncontrado();

        if (especialista.EstadoAcreditacion == EstadosAcreditacion.Acreditado)
            return new ResultadoAcreditacion(
                EstadoOperacionAcreditacion.Conflicto,
                Detalle: "Tu perfil ya está acreditado. Las nuevas categorías se revisan desde el panel administrativo.");

        if (especialista.EstadoAcreditacion is EstadosAcreditacion.PendienteRevision or
            EstadosAcreditacion.EnRevision)
            return new ResultadoAcreditacion(
                EstadoOperacionAcreditacion.Conflicto,
                Detalle: "La solicitud ya está en revisión.");

        var dto = Mapear(especialista);
        if (!dto.PerfilCompleto)
            return new ResultadoAcreditacion(
                EstadoOperacionAcreditacion.DatosInvalidos, "perfil",
                "Completa tu profesión, formación, experiencia, descripción y al menos una categoría.");
        if (dto.Documentos.Count == 0)
            return new ResultadoAcreditacion(
                EstadoOperacionAcreditacion.DatosInvalidos, "documentos",
                "Adjunta al menos un documento probatorio antes de enviar la solicitud.");

        var anterior = especialista.EstadoAcreditacion;
        especialista.EstadoAcreditacion = EstadosAcreditacion.PendienteRevision;
        especialista.FechaSolicitudAcreditacion = DateTime.UtcNow;
        especialista.ObservacionesAdmin = null;
        AgregarHistorial(especialista, anterior, especialista.EstadoAcreditacion,
            "ENVIO", "Solicitud enviada por el especialista.", null);
        await notificaciones.CrearAsync(
            idUsuario, null, FlujoGradeX.TiposNotificacion.Acreditacion,
            "Solicitud de acreditación recibida",
            "Tu expediente fue enviado. El administrador revisará tus documentos y categorías.",
            cancellationToken);
        await NotificarAdminsAsync(
            "Nueva solicitud de acreditación",
            $"{especialista.IdUsuarioNavigation.NombreCompleto} envió su expediente para revisión.",
            cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        return new ResultadoAcreditacion(
            EstadoOperacionAcreditacion.Exito,
            Datos: await ObtenerAsync(idUsuario, cancellationToken));
    }

    public async Task<ListadoAcreditaciones> ListarAdminAsync(
        string? estado, int? idCategoria, string? buscar,
        int pagina, int tamanoPagina, CancellationToken cancellationToken)
    {
        pagina = Math.Max(1, pagina);
        tamanoPagina = Math.Clamp(tamanoPagina, 1, 50);
        var consulta = db.Especialista.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(estado))
            consulta = consulta.Where(e => e.EstadoAcreditacion == estado);
        if (idCategoria is > 0)
            consulta = consulta.Where(e => e.AcreditacionCategoria
                .Any(c => c.IdCategoria == idCategoria));
        if (!string.IsNullOrWhiteSpace(buscar))
        {
            var filtro = buscar.Trim();
            consulta = consulta.Where(e =>
                e.IdUsuarioNavigation.NombreCompleto.Contains(filtro) ||
                e.IdUsuarioNavigation.Correo.Contains(filtro) ||
                (e.Profesion != null && e.Profesion.Contains(filtro)));
        }

        var total = await consulta.CountAsync(cancellationToken);
        var filas = await consulta
            .OrderBy(e => e.IdUsuarioNavigation.NombreCompleto)
            .ThenBy(e => e.IdEspecialista)
            .Skip((pagina - 1) * tamanoPagina)
            .Take(tamanoPagina)
            .Select(e => new
            {
                e.IdEspecialista,
                e.IdUsuarioNavigation.NombreCompleto,
                e.IdUsuarioNavigation.Correo,
                e.Estado,
                e.EstadoAcreditacion,
                e.OrigenDemo,
                e.Profesion,
                e.AniosExperiencia,
                e.FechaSolicitudAcreditacion,
                e.ObservacionesAdmin,
                CategoriasSolicitadas = e.AcreditacionCategoria.Count,
                CategoriasAprobadas = e.AcreditacionCategoria.Count(c =>
                    c.Estado == EstadosAcreditacionCategoria.Aprobada)
            })
            .ToListAsync(cancellationToken);

        var elementos = filas.Select(f => new AcreditacionAdminResumen(
            f.IdEspecialista, f.NombreCompleto, f.Correo, f.Estado,
            f.EstadoAcreditacion, f.OrigenDemo, f.Profesion, f.AniosExperiencia,
            f.CategoriasSolicitadas, f.CategoriasAprobadas,
            f.FechaSolicitudAcreditacion, f.ObservacionesAdmin)).ToList();
        return new ListadoAcreditaciones(elementos, total, pagina, tamanoPagina);
    }

    public async Task<AcreditacionAdminDetalle?> ObtenerAdminAsync(
        int idEspecialista, CancellationToken cancellationToken)
    {
        var especialista = await CargarPorIdAsync(idEspecialista, false, cancellationToken);
        if (especialista is null) return null;
        return new AcreditacionAdminDetalle(
            especialista.IdEspecialista,
            especialista.IdUsuario,
            especialista.IdUsuarioNavigation.NombreCompleto,
            especialista.IdUsuarioNavigation.Correo,
            especialista.Estado,
            Mapear(especialista));
    }

    public async Task<DocumentoAcreditacionContenido?> AbrirDocumentoAdminAsync(
        int idEspecialista, long idDocumento, CancellationToken cancellationToken)
    {
        var documento = await db.DocumentoAcreditacions
            .AsNoTracking()
            .Where(d => d.IdDocumento == idDocumento && d.Activo &&
                d.IdEspecialista == idEspecialista)
            .Select(d => new { d.ClaveAlmacenamiento, d.TipoContenido, d.NombreOriginal })
            .SingleOrDefaultAsync(cancellationToken);
        return documento is null
            ? null
            : await AbrirAsync(documento.ClaveAlmacenamiento, documento.TipoContenido,
                documento.NombreOriginal, cancellationToken);
    }

    public async Task<ResultadoAcreditacion> ResolverAdminAsync(
        int idEspecialista, int idAdmin, AccionAcreditacionAdmin accion,
        DatosResolucionAcreditacion datos, CancellationToken cancellationToken)
    {
        var especialista = await CargarPorIdAsync(idEspecialista, true, cancellationToken);
        if (especialista is null) return NoEncontrado();

        var adminExiste = await db.Usuarios
            .AsNoTracking()
            .AnyAsync(u => u.IdUsuario == idAdmin && u.Activo, cancellationToken);
        if (!adminExiste)
            return new ResultadoAcreditacion(
                EstadoOperacionAcreditacion.NoPermitido,
                Detalle: "El administrador no está activo.");

        var observaciones = Limpiar(datos.Observaciones, 1000);
        if (accion is AccionAcreditacionAdmin.SolicitarCorrecciones or
            AccionAcreditacionAdmin.Rechazar or AccionAcreditacionAdmin.Suspender
            && observaciones is null)
            return new ResultadoAcreditacion(
                EstadoOperacionAcreditacion.DatosInvalidos, "observaciones",
                "Indica el motivo de la acción administrativa.");

        var anterior = especialista.EstadoAcreditacion;
        var permitida = accion switch
        {
            AccionAcreditacionAdmin.IniciarRevision =>
                anterior is EstadosAcreditacion.PendienteRevision or
                    EstadosAcreditacion.RequiereCorrecciones,
            AccionAcreditacionAdmin.SolicitarCorrecciones =>
                anterior is EstadosAcreditacion.PendienteRevision or
                    EstadosAcreditacion.EnRevision,
            AccionAcreditacionAdmin.Aprobar =>
                anterior is EstadosAcreditacion.PendienteRevision or
                    EstadosAcreditacion.EnRevision or
                    EstadosAcreditacion.RequiereCorrecciones or
                    EstadosAcreditacion.Acreditado,
            AccionAcreditacionAdmin.Rechazar =>
                anterior is EstadosAcreditacion.PendienteRevision or
                    EstadosAcreditacion.EnRevision or
                    EstadosAcreditacion.RequiereCorrecciones,
            AccionAcreditacionAdmin.Suspender =>
                anterior is EstadosAcreditacion.Acreditado or
                    EstadosAcreditacion.EnRevision,
            AccionAcreditacionAdmin.Reactivar =>
                anterior is EstadosAcreditacion.Suspendido,
            _ => false
        };
        if (!permitida)
            return new ResultadoAcreditacion(
                EstadoOperacionAcreditacion.Conflicto,
                Detalle: "La acción no es válida para el estado actual de la acreditación.");

        var ahora = DateTime.UtcNow;
        await using var transaccion = await db.Database.BeginTransactionAsync(
            IsolationLevel.Serializable, cancellationToken);

        switch (accion)
        {
            case AccionAcreditacionAdmin.IniciarRevision:
                especialista.EstadoAcreditacion = EstadosAcreditacion.EnRevision;
                especialista.ObservacionesAdmin = observaciones;
                AgregarHistorial(especialista, anterior, especialista.EstadoAcreditacion,
                    "REVISION", observaciones, idAdmin);
                await NotificarEspecialistaAsync(especialista,
                    "Tu acreditación está en revisión",
                    "El administrador comenzó la revisión de tu expediente.", cancellationToken);
                break;

            case AccionAcreditacionAdmin.SolicitarCorrecciones:
                especialista.EstadoAcreditacion = EstadosAcreditacion.RequiereCorrecciones;
                especialista.ObservacionesAdmin = observaciones;
                AgregarHistorial(especialista, anterior, especialista.EstadoAcreditacion,
                    "CORRECCIONES", observaciones, idAdmin);
                await NotificarEspecialistaAsync(especialista,
                    "Tu acreditación requiere correcciones",
                    $"Revisa las observaciones del administrador: {observaciones}",
                    cancellationToken);
                break;

            case AccionAcreditacionAdmin.Aprobar:
            {
                var solicitadas = especialista.AcreditacionCategoria
                    .Select(c => c.IdCategoria).Distinct().ToList();
                var aprobadas = (datos.Categorias ?? []).Distinct().ToList();
                if (aprobadas.Count == 0 || aprobadas.Any(c => !solicitadas.Contains(c)))
                    return new ResultadoAcreditacion(
                        EstadoOperacionAcreditacion.DatosInvalidos, "categorias",
                        "Selecciona al menos una categoría solicitada por el especialista.");
                var activas = await db.Categoria
                    .AsNoTracking()
                    .Where(c => aprobadas.Contains(c.IdCategoria) && c.Activa)
                    .Select(c => c.IdCategoria)
                    .ToListAsync(cancellationToken);
                if (activas.Count != aprobadas.Count)
                    return new ResultadoAcreditacion(
                        EstadoOperacionAcreditacion.DatosInvalidos, "categorias",
                        "Una de las categorías aprobadas no existe o está inactiva.");

                foreach (var categoria in especialista.AcreditacionCategoria)
                {
                    var aprobada = aprobadas.Contains(categoria.IdCategoria);
                    categoria.Estado = aprobada
                        ? EstadosAcreditacionCategoria.Aprobada
                        : EstadosAcreditacionCategoria.Rechazada;
                    categoria.FechaResolucion = ahora;
                    categoria.IdAdminResolucion = idAdmin;
                    categoria.Observaciones = aprobada
                        ? observaciones
                        : "Categoría no aprobada en esta resolución.";
                }
                SincronizarEspecialidades(especialista, aprobadas);
                especialista.EstadoAcreditacion = EstadosAcreditacion.Acreditado;
                especialista.Estado = FlujoGradeX.EstadosEspecialista.Activo;
                especialista.FechaResolucionAcreditacion = ahora;
                especialista.IdAdminResolucion = idAdmin;
                especialista.ObservacionesAdmin = observaciones;
                AgregarHistorial(especialista, anterior, especialista.EstadoAcreditacion,
                    "APROBACION", observaciones, idAdmin);
                await NotificarEspecialistaAsync(especialista,
                    "Acreditación aprobada",
                    "Tu perfil fue acreditado. Ya puedes recibir asignaciones de las categorías aprobadas.",
                    cancellationToken);
                break;
            }

            case AccionAcreditacionAdmin.Rechazar:
                especialista.EstadoAcreditacion = EstadosAcreditacion.Rechazado;
                especialista.Estado = FlujoGradeX.EstadosEspecialista.Pendiente;
                especialista.FechaResolucionAcreditacion = ahora;
                especialista.IdAdminResolucion = idAdmin;
                especialista.ObservacionesAdmin = observaciones;
                foreach (var categoria in especialista.AcreditacionCategoria)
                {
                    categoria.Estado = EstadosAcreditacionCategoria.Rechazada;
                    categoria.FechaResolucion = ahora;
                    categoria.IdAdminResolucion = idAdmin;
                    categoria.Observaciones = observaciones;
                }
                foreach (var especialidad in especialista.EspecialidadEspecialista)
                    especialidad.Activa = false;
                AgregarHistorial(especialista, anterior, especialista.EstadoAcreditacion,
                    "RECHAZO", observaciones, idAdmin);
                await NotificarEspecialistaAsync(especialista,
                    "Acreditación rechazada",
                    $"El administrador rechazó tu solicitud: {observaciones}",
                    cancellationToken);
                break;

            case AccionAcreditacionAdmin.Suspender:
                especialista.EstadoAcreditacion = EstadosAcreditacion.Suspendido;
                especialista.Estado = FlujoGradeX.EstadosEspecialista.Suspendido;
                especialista.FechaResolucionAcreditacion = ahora;
                especialista.IdAdminResolucion = idAdmin;
                especialista.ObservacionesAdmin = observaciones;
                foreach (var especialidad in especialista.EspecialidadEspecialista)
                    especialidad.Activa = false;
                await LiberarAsignacionesPendientesAsync(especialista.IdEspecialista,
                    ahora, cancellationToken);
                AgregarHistorial(especialista, anterior, especialista.EstadoAcreditacion,
                    "SUSPENSION", observaciones, idAdmin);
                await NotificarEspecialistaAsync(especialista,
                    "Acreditación suspendida",
                    $"Tu acreditación fue suspendida: {observaciones}",
                    cancellationToken);
                break;

            case AccionAcreditacionAdmin.Reactivar:
                especialista.EstadoAcreditacion = EstadosAcreditacion.Acreditado;
                especialista.Estado = FlujoGradeX.EstadosEspecialista.Activo;
                especialista.FechaResolucionAcreditacion = ahora;
                especialista.IdAdminResolucion = idAdmin;
                especialista.ObservacionesAdmin = observaciones;
                var aprobadasReactivar = especialista.AcreditacionCategoria
                    .Where(c => c.Estado == EstadosAcreditacionCategoria.Aprobada)
                    .Select(c => c.IdCategoria).Distinct().ToList();
                SincronizarEspecialidades(especialista, aprobadasReactivar);
                AgregarHistorial(especialista, anterior, especialista.EstadoAcreditacion,
                    "REACTIVACION", observaciones, idAdmin);
                await NotificarEspecialistaAsync(especialista,
                    "Acreditación reactivada",
                    "Tu acreditación fue reactivada. Ya puedes recibir asignaciones.",
                    cancellationToken);
                break;
        }

        await db.SaveChangesAsync(cancellationToken);
        await transaccion.CommitAsync(cancellationToken);
        return new ResultadoAcreditacion(
            EstadoOperacionAcreditacion.Exito,
            Datos: Mapear(especialista));
    }

    private async Task<Especialistum?> CargarPorUsuarioAsync(
        int idUsuario, bool tracking, CancellationToken cancellationToken)
    {
        var consulta = db.Especialista
            .Include(e => e.IdUsuarioNavigation)
            .Include(e => e.AcreditacionCategoria)
                .ThenInclude(c => c.IdCategoriaNavigation)
            .Include(e => e.DocumentoAcreditacion)
                .ThenInclude(d => d.IdCategoriaNavigation)
            .Include(e => e.HistorialAcreditacion)
                .ThenInclude(h => h.IdAdminNavigation)
            .Include(e => e.EspecialidadEspecialista)
            .Where(e => e.IdUsuario == idUsuario);
        if (!tracking) consulta = consulta.AsNoTracking();
        return await consulta.SingleOrDefaultAsync(cancellationToken);
    }

    private async Task<Especialistum?> CargarPorIdAsync(
        int idEspecialista, bool tracking, CancellationToken cancellationToken)
    {
        var consulta = db.Especialista
            .Include(e => e.IdUsuarioNavigation)
            .Include(e => e.AcreditacionCategoria)
                .ThenInclude(c => c.IdCategoriaNavigation)
            .Include(e => e.DocumentoAcreditacion)
                .ThenInclude(d => d.IdCategoriaNavigation)
            .Include(e => e.HistorialAcreditacion)
                .ThenInclude(h => h.IdAdminNavigation)
            .Include(e => e.EspecialidadEspecialista)
            .Where(e => e.IdEspecialista == idEspecialista);
        if (!tracking) consulta = consulta.AsNoTracking();
        return await consulta.SingleOrDefaultAsync(cancellationToken);
    }

    private static AcreditacionEspecialistaDto Mapear(Especialistum especialista)
    {
        var documentos = especialista.DocumentoAcreditacion
            .Where(d => d.Activo)
            .OrderByDescending(d => d.FechaCarga)
            .Select(d => new DocumentoAcreditacionDto(
                d.IdDocumento, d.IdCategoria,
                d.IdCategoriaNavigation?.Nombre,
                d.TipoDocumento, d.NombreOriginal, d.TipoContenido,
                d.TamanoBytes, d.FechaCarga))
            .ToList();
        var categorias = especialista.AcreditacionCategoria
            .OrderBy(c => c.IdCategoriaNavigation.Nombre)
            .Select(c => new CategoriaAcreditacionDto(
                c.IdCategoria, c.IdCategoriaNavigation.Nombre,
                c.Estado, c.Observaciones))
            .ToList();
        var historial = especialista.HistorialAcreditacion
            .OrderByDescending(h => h.Fecha)
            .Select(h => new HistorialAcreditacionDto(
                h.EstadoAnterior, h.EstadoNuevo, h.Accion, h.Observaciones,
                h.IdAdminNavigation?.NombreCompleto, h.Fecha))
            .ToList();
        var perfilCompleto =
            !string.IsNullOrWhiteSpace(especialista.Profesion) &&
            !string.IsNullOrWhiteSpace(especialista.FormacionAcademica) &&
            !string.IsNullOrWhiteSpace(especialista.DescripcionProfesional) &&
            especialista.AniosExperiencia is >= 0 &&
            categorias.Count > 0;
        var puedeEnviar = perfilCompleto && documentos.Count > 0 &&
            especialista.EstadoAcreditacion is EstadosAcreditacion.PerfilIncompleto or
                EstadosAcreditacion.RequiereCorrecciones or EstadosAcreditacion.Rechazado;

        return new AcreditacionEspecialistaDto(
            especialista.IdEspecialista,
            especialista.Estado,
            especialista.EstadoAcreditacion,
            especialista.Profesion,
            especialista.FormacionAcademica,
            especialista.Institucion,
            especialista.AniosExperiencia,
            especialista.DescripcionProfesional,
            especialista.OrigenDemo,
            especialista.FechaSolicitudAcreditacion,
            especialista.FechaResolucionAcreditacion,
            especialista.ObservacionesAdmin,
            categorias,
            documentos,
            historial,
            perfilCompleto,
            puedeEnviar);
    }

    private static ResultadoAcreditacion? ValidarPerfil(PerfilEspecialistaDatos datos)
    {
        if (string.IsNullOrWhiteSpace(datos.Profesion) || datos.Profesion.Trim().Length > 150)
            return new ResultadoAcreditacion(
                EstadoOperacionAcreditacion.DatosInvalidos, "profesion",
                "La profesión es obligatoria y admite hasta 150 caracteres.");
        if (string.IsNullOrWhiteSpace(datos.FormacionAcademica) ||
            datos.FormacionAcademica.Trim().Length > 300)
            return new ResultadoAcreditacion(
                EstadoOperacionAcreditacion.DatosInvalidos, "formacionAcademica",
                "La formación académica es obligatoria y admite hasta 300 caracteres.");
        if (datos.AniosExperiencia is null or < 0 or > 80)
            return new ResultadoAcreditacion(
                EstadoOperacionAcreditacion.DatosInvalidos, "aniosExperiencia",
                "Indica años de experiencia entre 0 y 80.");
        if (string.IsNullOrWhiteSpace(datos.DescripcionProfesional) ||
            datos.DescripcionProfesional.Trim().Length > 1000)
            return new ResultadoAcreditacion(
                EstadoOperacionAcreditacion.DatosInvalidos, "descripcionProfesional",
                "La descripción profesional es obligatoria y admite hasta 1000 caracteres.");
        if (datos.Categorias.Count == 0)
            return new ResultadoAcreditacion(
                EstadoOperacionAcreditacion.DatosInvalidos, "categorias",
                "Selecciona al menos una categoría para solicitar acreditación.");
        if (datos.Institucion?.Trim().Length > 200)
            return new ResultadoAcreditacion(
                EstadoOperacionAcreditacion.DatosInvalidos, "institucion",
                "La institución admite hasta 200 caracteres.");
        return null;
    }

    private static void SincronizarEspecialidades(
        Especialistum especialista, IReadOnlyList<int> categoriasAprobadas)
    {
        var aprobadas = categoriasAprobadas.ToHashSet();
        foreach (var actual in especialista.EspecialidadEspecialista)
        {
            if (actual.IdMarca is null && aprobadas.Contains(actual.IdCategoria))
                actual.Activa = true;
            else if (actual.IdMarca is null)
                actual.Activa = false;
        }
        foreach (var idCategoria in aprobadas)
        {
            var existe = especialista.EspecialidadEspecialista.Any(e =>
                e.IdCategoria == idCategoria && e.IdMarca == null);
            if (!existe)
            {
                especialista.EspecialidadEspecialista.Add(new EspecialidadEspecialistum
                {
                    IdEspecialista = especialista.IdEspecialista,
                    IdCategoria = idCategoria,
                    IdMarca = null,
                    Nivel = FlujoGradeX.NivelesEspecialista.General,
                    Activa = true,
                    FechaRegistro = DateTime.UtcNow
                });
            }
        }
    }

    private async Task LiberarAsignacionesPendientesAsync(
        int idEspecialista, DateTime ahora, CancellationToken cancellationToken)
    {
        var asignaciones = await db.AsignacionEspecialista
            .Where(a => a.IdEspecialista == idEspecialista && a.Activa &&
                a.IdSolicitudNavigation.IdEstadoSolicitudNavigation.Codigo ==
                    FlujoGradeX.EstadosSolicitud.Asignada &&
                a.IdSolicitudNavigation.Evaluacion == null)
            .ToListAsync(cancellationToken);
        if (asignaciones.Count == 0) return;

        var idsSolicitud = asignaciones.Select(a => a.IdSolicitud).ToList();
        foreach (var asignacion in asignaciones)
            asignacion.Activa = false;
        var estadoPendiente = await db.EstadoSolicituds
            .AsNoTracking()
            .Where(e => e.Codigo == FlujoGradeX.EstadosSolicitud.PendienteAsignacion)
            .Select(e => (int?)e.IdEstadoSolicitud)
            .SingleOrDefaultAsync(cancellationToken);
        if (estadoPendiente is not null)
        {
            await db.SolicitudEvaluacions
                .Where(s => idsSolicitud.Contains(s.IdSolicitud) &&
                    s.IdEstadoSolicitud == estadoPendiente.Value)
                .ExecuteUpdateAsync(update => update
                    .SetProperty(s => s.FechaUltimoCambio, ahora), cancellationToken);
            await db.SolicitudEvaluacions
                .Where(s => idsSolicitud.Contains(s.IdSolicitud))
                .ExecuteUpdateAsync(update => update
                    .SetProperty(s => s.IdEstadoSolicitud, estadoPendiente.Value)
                    .SetProperty(s => s.FechaUltimoCambio, ahora), cancellationToken);
        }
    }

    private async Task NotificarEspecialistaAsync(
        Especialistum especialista, string titulo, string mensaje,
        CancellationToken cancellationToken) =>
        await notificaciones.CrearAsync(
            especialista.IdUsuario, null, FlujoGradeX.TiposNotificacion.Acreditacion,
            titulo, mensaje, cancellationToken);

    private async Task NotificarAdminsAsync(
        string titulo, string mensaje, CancellationToken cancellationToken)
    {
        var ids = await db.Usuarios
            .AsNoTracking()
            .Where(u => u.Activo && u.UsuarioRols.Any(ur =>
                ur.IdRolNavigation.Nombre == "Administrador" &&
                ur.IdRolNavigation.Activo))
            .Select(u => u.IdUsuario)
            .ToListAsync(cancellationToken);
        foreach (var id in ids)
            await notificaciones.CrearAsync(
                id, null, FlujoGradeX.TiposNotificacion.Acreditacion,
                titulo, mensaje, cancellationToken);
    }

    private static void AgregarHistorial(
        Especialistum especialista, string anterior, string nuevo,
        string accion, string? observaciones, int? idAdmin) =>
        especialista.HistorialAcreditacion.Add(new HistorialAcreditacion
        {
            IdEspecialista = especialista.IdEspecialista,
            EstadoAnterior = anterior,
            EstadoNuevo = nuevo,
            Accion = accion,
            Observaciones = Limpiar(observaciones, 1000),
            IdAdmin = idAdmin,
            Fecha = DateTime.UtcNow
        });

    private async Task<DocumentoAcreditacionContenido?> AbrirAsync(
        string clave, string tipoContenido, string nombre,
        CancellationToken cancellationToken)
    {
        var stream = await almacenamiento.AbrirAsync(clave, cancellationToken);
        return stream is null
            ? null
            : new DocumentoAcreditacionContenido(stream, tipoContenido, nombre);
    }

    private static bool FirmaValida(string extension, byte[] bytes) => extension switch
    {
        ".pdf" => bytes.Length >= 5 && bytes[0] == 0x25 && bytes[1] == 0x50 &&
            bytes[2] == 0x44 && bytes[3] == 0x46 && bytes[4] == 0x2D,
        ".png" => bytes.Length >= 8 && bytes[0] == 0x89 && bytes[1] == 0x50 &&
            bytes[2] == 0x4E && bytes[3] == 0x47 && bytes[4] == 0x0D &&
            bytes[5] == 0x0A && bytes[6] == 0x1A && bytes[7] == 0x0A,
        ".jpg" or ".jpeg" => bytes.Length >= 3 && bytes[0] == 0xFF &&
            bytes[1] == 0xD8 && bytes[2] == 0xFF,
        _ => false
    };

    private static string TipoContenido(string extension) => extension switch
    {
        ".pdf" => "application/pdf",
        ".png" => "image/png",
        _ => "image/jpeg"
    };

    private static string? Limpiar(string? valor, int maximo)
    {
        var limpio = valor?.Trim();
        if (string.IsNullOrWhiteSpace(limpio)) return null;
        return limpio.Length <= maximo ? limpio : limpio[..maximo];
    }

    private static ResultadoAcreditacion NoEncontrado() =>
        new(EstadoOperacionAcreditacion.NoEncontrado,
            Detalle: "No existe un perfil de especialista para esta cuenta.");
}
