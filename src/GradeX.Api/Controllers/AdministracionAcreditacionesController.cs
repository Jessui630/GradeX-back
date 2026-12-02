using GradeX.Api.Security;
using GradeX.Application.Acreditaciones;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace GradeX.Api.Controllers;

public sealed record ResolucionAcreditacionRequest(
    IReadOnlyList<int>? Categorias,
    string? Observaciones);

[ApiController]
[Authorize(Policy = "Administrador")]
[Route("api/administracion/acreditaciones")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AdministracionAcreditacionesController(
    IAcreditacionStore acreditaciones) : ApiControllerBase
{
    [HttpGet]
    [ProducesResponseType<ListadoAcreditaciones>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Listar(
        [FromQuery] string? estado,
        [FromQuery] int? idCategoria,
        [FromQuery] string? buscar,
        [FromQuery] int pagina = 1,
        [FromQuery] int tamanoPagina = 15,
        CancellationToken cancellationToken = default) =>
        Ok(await acreditaciones.ListarAdminAsync(
            estado, idCategoria, buscar, pagina, tamanoPagina, cancellationToken));

    [HttpGet("{id:int}")]
    [ProducesResponseType<AcreditacionAdminDetalle>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Detalle(int id, CancellationToken cancellationToken)
    {
        var detalle = await acreditaciones.ObtenerAdminAsync(id, cancellationToken);
        return detalle is null
            ? Problema(StatusCodes.Status404NotFound, "Acreditación no encontrada",
                "El perfil de especialista no existe.")
            : Ok(detalle);
    }

    [HttpGet("{id:int}/documentos/{idDocumento:long}/archivo")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DescargarDocumento(
        int id, long idDocumento, CancellationToken cancellationToken)
    {
        var documento = await acreditaciones.AbrirDocumentoAdminAsync(
            id, idDocumento, cancellationToken);
        return documento is null
            ? Problema(StatusCodes.Status404NotFound, "Documento no encontrado",
                "El documento no existe o no pertenece a la acreditación.")
            : File(documento.Contenido, documento.TipoContenido, documento.NombreOriginal);
    }

    [HttpPost("{id:int}/revision")]
    [ValidateCsrf]
    [EnableRateLimiting("asignaciones")]
    public Task<IActionResult> IniciarRevision(
        int id, [FromBody] ResolucionAcreditacionRequest? request,
        CancellationToken cancellationToken) =>
        Resolver(id, AccionAcreditacionAdmin.IniciarRevision, request, cancellationToken);

    [HttpPost("{id:int}/correcciones")]
    [ValidateCsrf]
    [EnableRateLimiting("asignaciones")]
    public Task<IActionResult> SolicitarCorrecciones(
        int id, [FromBody] ResolucionAcreditacionRequest? request,
        CancellationToken cancellationToken) =>
        Resolver(id, AccionAcreditacionAdmin.SolicitarCorrecciones, request, cancellationToken);

    [HttpPost("{id:int}/aprobar")]
    [ValidateCsrf]
    [EnableRateLimiting("asignaciones")]
    public Task<IActionResult> Aprobar(
        int id, [FromBody] ResolucionAcreditacionRequest? request,
        CancellationToken cancellationToken) =>
        Resolver(id, AccionAcreditacionAdmin.Aprobar, request, cancellationToken);

    [HttpPost("{id:int}/rechazar")]
    [ValidateCsrf]
    [EnableRateLimiting("asignaciones")]
    public Task<IActionResult> Rechazar(
        int id, [FromBody] ResolucionAcreditacionRequest? request,
        CancellationToken cancellationToken) =>
        Resolver(id, AccionAcreditacionAdmin.Rechazar, request, cancellationToken);

    [HttpPost("{id:int}/suspender")]
    [ValidateCsrf]
    [EnableRateLimiting("asignaciones")]
    public Task<IActionResult> Suspender(
        int id, [FromBody] ResolucionAcreditacionRequest? request,
        CancellationToken cancellationToken) =>
        Resolver(id, AccionAcreditacionAdmin.Suspender, request, cancellationToken);

    [HttpPost("{id:int}/reactivar")]
    [ValidateCsrf]
    [EnableRateLimiting("asignaciones")]
    public Task<IActionResult> Reactivar(
        int id, [FromBody] ResolucionAcreditacionRequest? request,
        CancellationToken cancellationToken) =>
        Resolver(id, AccionAcreditacionAdmin.Reactivar, request, cancellationToken);

    private async Task<IActionResult> Resolver(
        int id, AccionAcreditacionAdmin accion,
        ResolucionAcreditacionRequest? request, CancellationToken cancellationToken)
    {
        if (!TryObtenerUsuario(out var idAdmin))
            return NoAutenticado();

        var resultado = await acreditaciones.ResolverAdminAsync(
            id, idAdmin, accion,
            new DatosResolucionAcreditacion(request?.Categorias, request?.Observaciones),
            cancellationToken);
        return resultado.Estado switch
        {
            EstadoOperacionAcreditacion.Exito => Ok(resultado.Datos),
            EstadoOperacionAcreditacion.NoEncontrado => Problema(
                StatusCodes.Status404NotFound, "Acreditación no encontrada",
                resultado.Detalle ?? "El perfil de especialista no existe."),
            EstadoOperacionAcreditacion.DatosInvalidos => Validacion(
                resultado.Campo ?? "solicitud",
                resultado.Detalle ?? "Los datos no son válidos."),
            EstadoOperacionAcreditacion.Conflicto => Problema(
                StatusCodes.Status409Conflict, "Conflicto",
                resultado.Detalle ?? "La operación no está disponible en el estado actual."),
            EstadoOperacionAcreditacion.NoPermitido => Problema(
                StatusCodes.Status403Forbidden, "No permitido",
                resultado.Detalle ?? "La operación no está permitida."),
            _ => Problema(StatusCodes.Status500InternalServerError, "Error interno",
                "No fue posible completar la operación.")
        };
    }
}
