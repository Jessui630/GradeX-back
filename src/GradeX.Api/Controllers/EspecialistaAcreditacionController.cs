using GradeX.Api.Security;
using GradeX.Application.Acreditaciones;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace GradeX.Api.Controllers;

public sealed record PerfilEspecialistaRequest(
    string? Profesion,
    string? FormacionAcademica,
    string? Institucion,
    short? AniosExperiencia,
    string? DescripcionProfesional,
    IReadOnlyList<int>? Categorias);

public sealed record DocumentoAcreditacionRequest(
    int? IdCategoria,
    string? TipoDocumento,
    IFormFile? Archivo);

[ApiController]
[Authorize(Policy = "Especialista")]
[Route("api/especialista/acreditacion")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class EspecialistaAcreditacionController(
    IAcreditacionStore acreditaciones) : ApiControllerBase
{
    [HttpGet]
    [ProducesResponseType<AcreditacionEspecialistaDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Obtener(CancellationToken cancellationToken)
    {
        if (!TryObtenerUsuario(out var idUsuario))
            return NoAutenticado();
        var datos = await acreditaciones.ObtenerAsync(idUsuario, cancellationToken);
        return datos is null
            ? Problema(StatusCodes.Status404NotFound, "Perfil no encontrado",
                "La cuenta no tiene un perfil de especialista.")
            : Ok(datos);
    }

    [HttpPut("perfil")]
    [ValidateCsrf]
    [EnableRateLimiting("asignaciones")]
    [Consumes("application/json")]
    [RequestSizeLimit(16_384)]
    [ProducesResponseType<AcreditacionEspecialistaDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GuardarPerfil(
        [FromBody] PerfilEspecialistaRequest? request,
        CancellationToken cancellationToken)
    {
        if (!TryObtenerUsuario(out var idUsuario))
            return NoAutenticado();
        if (request is null)
            return Validacion("perfil", "La solicitud no contiene datos.");

        var resultado = await acreditaciones.GuardarPerfilAsync(
            idUsuario,
            new PerfilEspecialistaDatos(
                request.Profesion, request.FormacionAcademica, request.Institucion,
                request.AniosExperiencia, request.DescripcionProfesional,
                request.Categorias ?? []),
            cancellationToken);
        return Resultado(resultado);
    }

    [HttpPost("documentos")]
    [ValidateCsrf]
    [EnableRateLimiting("asignaciones")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(11 * 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = 11 * 1024 * 1024)]
    [ProducesResponseType<AcreditacionEspecialistaDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> SubirDocumento(
        [FromForm] DocumentoAcreditacionRequest? request,
        CancellationToken cancellationToken)
    {
        if (!TryObtenerUsuario(out var idUsuario))
            return NoAutenticado();
        if (request?.Archivo is null)
            return Validacion("archivo", "Selecciona un documento PDF, JPG o PNG.");

        await using var stream = request.Archivo.OpenReadStream();
        var resultado = await acreditaciones.AgregarDocumentoAsync(
            idUsuario,
            new DatosDocumentoAcreditacion(
                request.IdCategoria, request.TipoDocumento, request.Archivo.FileName,
                request.Archivo.ContentType, request.Archivo.Length, stream),
            cancellationToken);
        if (resultado.Estado == EstadoOperacionAcreditacion.Exito)
            return StatusCode(StatusCodes.Status201Created, resultado.Datos);
        return Resultado(resultado);
    }

    [HttpGet("documentos/{id:long}/archivo")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DescargarDocumento(
        long id, CancellationToken cancellationToken)
    {
        if (!TryObtenerUsuario(out var idUsuario))
            return NoAutenticado();
        var documento = await acreditaciones.AbrirDocumentoAsync(
            idUsuario, id, cancellationToken);
        return documento is null
            ? Problema(StatusCodes.Status404NotFound, "Documento no encontrado",
                "El documento no existe o no te pertenece.")
            : File(documento.Contenido, documento.TipoContenido, documento.NombreOriginal);
    }

    [HttpDelete("documentos/{id:long}")]
    [ValidateCsrf]
    [EnableRateLimiting("asignaciones")]
    [ProducesResponseType<AcreditacionEspecialistaDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> EliminarDocumento(
        long id, CancellationToken cancellationToken)
    {
        if (!TryObtenerUsuario(out var idUsuario))
            return NoAutenticado();
        return Resultado(await acreditaciones.EliminarDocumentoAsync(
            idUsuario, id, cancellationToken));
    }

    [HttpPost("enviar")]
    [ValidateCsrf]
    [EnableRateLimiting("asignaciones")]
    [ProducesResponseType<AcreditacionEspecialistaDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Enviar(CancellationToken cancellationToken)
    {
        if (!TryObtenerUsuario(out var idUsuario))
            return NoAutenticado();
        return Resultado(await acreditaciones.EnviarAsync(idUsuario, cancellationToken));
    }

    private ActionResult Resultado(ResultadoAcreditacion resultado) =>
        resultado.Estado switch
        {
            EstadoOperacionAcreditacion.Exito => Ok(resultado.Datos),
            EstadoOperacionAcreditacion.NoEncontrado => Problema(
                StatusCodes.Status404NotFound, "No encontrado",
                resultado.Detalle ?? "El perfil o documento no existe."),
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
