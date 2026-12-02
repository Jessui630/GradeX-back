namespace GradeX.Application.Acreditaciones;

public static class EstadosAcreditacion
{
    public const string PerfilIncompleto = "PERFIL_INCOMPLETO";
    public const string PendienteRevision = "PENDIENTE_REVISION";
    public const string EnRevision = "EN_REVISION";
    public const string RequiereCorrecciones = "REQUIERE_CORRECCIONES";
    public const string Acreditado = "ACREDITADO";
    public const string Rechazado = "RECHAZADO";
    public const string Suspendido = "SUSPENDIDO";

    public static readonly string[] Todos =
    [
        PerfilIncompleto, PendienteRevision, EnRevision, RequiereCorrecciones,
        Acreditado, Rechazado, Suspendido
    ];

    public static string Etiqueta(string? estado) => estado switch
    {
        PerfilIncompleto => "Perfil incompleto",
        PendienteRevision => "Pendiente de revisión",
        EnRevision => "En revisión",
        RequiereCorrecciones => "Requiere correcciones",
        Acreditado => "Acreditado",
        Rechazado => "Rechazado",
        Suspendido => "Suspendido",
        _ => "Sin estado"
    };
}

public static class EstadosAcreditacionCategoria
{
    public const string Solicitada = "SOLICITADA";
    public const string Aprobada = "APROBADA";
    public const string Rechazada = "RECHAZADA";
}

public static class TiposDocumentoAcreditacion
{
    public const string Titulo = "TITULO";
    public const string Cedula = "CEDULA";
    public const string ConstanciaEstudios = "CONSTANCIA_ESTUDIOS";
    public const string CertificadoTecnico = "CERTIFICADO_TECNICO";
    public const string Diploma = "DIPLOMA";
    public const string Certificacion = "CERTIFICACION";
    public const string Experiencia = "EXPERIENCIA";
    public const string Otro = "OTRO";

    public static readonly string[] Todos =
    [
        Titulo, Cedula, ConstanciaEstudios, CertificadoTecnico,
        Diploma, Certificacion, Experiencia, Otro
    ];

    public static string Etiqueta(string? tipo) => tipo switch
    {
        Titulo => "Título profesional",
        Cedula => "Cédula profesional",
        ConstanciaEstudios => "Constancia de estudios",
        CertificadoTecnico => "Certificado técnico",
        Diploma => "Diploma",
        Certificacion => "Certificación relacionada",
        Experiencia => "Constancia de experiencia",
        Otro => "Otro documento",
        _ => "Documento"
    };
}

public enum AccionAcreditacionAdmin
{
    IniciarRevision,
    SolicitarCorrecciones,
    Aprobar,
    Rechazar,
    Suspender,
    Reactivar
}

public sealed record PerfilEspecialistaDatos(
    string? Profesion,
    string? FormacionAcademica,
    string? Institucion,
    short? AniosExperiencia,
    string? DescripcionProfesional,
    IReadOnlyList<int> Categorias);

public sealed record CategoriaAcreditacionDto(
    int IdCategoria,
    string Categoria,
    string Estado,
    string? Observaciones);

public sealed record DocumentoAcreditacionDto(
    long IdDocumento,
    int? IdCategoria,
    string? Categoria,
    string TipoDocumento,
    string NombreOriginal,
    string TipoContenido,
    long TamanoBytes,
    DateTime FechaCarga);

public sealed record HistorialAcreditacionDto(
    string EstadoAnterior,
    string EstadoNuevo,
    string Accion,
    string? Observaciones,
    string? Administrador,
    DateTime Fecha);

public sealed record AcreditacionEspecialistaDto(
    int? IdEspecialista,
    string Estado,
    string EstadoAcreditacion,
    string? Profesion,
    string? FormacionAcademica,
    string? Institucion,
    short? AniosExperiencia,
    string? DescripcionProfesional,
    bool OrigenDemo,
    DateTime? FechaSolicitud,
    DateTime? FechaResolucion,
    string? ObservacionesAdmin,
    IReadOnlyList<CategoriaAcreditacionDto> Categorias,
    IReadOnlyList<DocumentoAcreditacionDto> Documentos,
    IReadOnlyList<HistorialAcreditacionDto> Historial,
    bool PerfilCompleto,
    bool PuedeEnviar);

public sealed record AcreditacionAdminResumen(
    int IdEspecialista,
    string Nombre,
    string Correo,
    string Estado,
    string EstadoAcreditacion,
    bool OrigenDemo,
    string? Profesion,
    short? AniosExperiencia,
    int CategoriasSolicitadas,
    int CategoriasAprobadas,
    DateTime? FechaSolicitud,
    string? ObservacionesAdmin);

public sealed record ListadoAcreditaciones(
    IReadOnlyList<AcreditacionAdminResumen> Elementos,
    int Total,
    int Pagina,
    int TamanoPagina);

public sealed record AcreditacionAdminDetalle(
    int IdEspecialista,
    int IdUsuario,
    string Nombre,
    string Correo,
    string Estado,
    AcreditacionEspecialistaDto Acreditacion);

public sealed record DatosDocumentoAcreditacion(
    int? IdCategoria,
    string? TipoDocumento,
    string? NombreOriginal,
    string? TipoContenido,
    long TamanoBytes,
    Stream Contenido);

public sealed record DocumentoAcreditacionContenido(
    Stream Contenido,
    string TipoContenido,
    string NombreOriginal);

public sealed record DatosResolucionAcreditacion(
    IReadOnlyList<int>? Categorias,
    string? Observaciones);

public enum EstadoOperacionAcreditacion
{
    Exito,
    NoEncontrado,
    DatosInvalidos,
    Conflicto,
    NoPermitido
}

public sealed record ResultadoAcreditacion(
    EstadoOperacionAcreditacion Estado,
    string? Campo = null,
    string? Detalle = null,
    AcreditacionEspecialistaDto? Datos = null);

public interface IAcreditacionStore
{
    Task<AcreditacionEspecialistaDto?> ObtenerAsync(
        int idUsuario, CancellationToken cancellationToken);

    Task<ResultadoAcreditacion> GuardarPerfilAsync(
        int idUsuario, PerfilEspecialistaDatos datos,
        CancellationToken cancellationToken);

    Task<ResultadoAcreditacion> AgregarDocumentoAsync(
        int idUsuario, DatosDocumentoAcreditacion datos,
        CancellationToken cancellationToken);

    Task<DocumentoAcreditacionContenido?> AbrirDocumentoAsync(
        int idUsuario, long idDocumento, CancellationToken cancellationToken);

    Task<ResultadoAcreditacion> EliminarDocumentoAsync(
        int idUsuario, long idDocumento, CancellationToken cancellationToken);

    Task<ResultadoAcreditacion> EnviarAsync(
        int idUsuario, CancellationToken cancellationToken);

    Task<ListadoAcreditaciones> ListarAdminAsync(
        string? estado, int? idCategoria, string? buscar,
        int pagina, int tamanoPagina, CancellationToken cancellationToken);

    Task<AcreditacionAdminDetalle?> ObtenerAdminAsync(
        int idEspecialista, CancellationToken cancellationToken);

    Task<DocumentoAcreditacionContenido?> AbrirDocumentoAdminAsync(
        int idEspecialista, long idDocumento, CancellationToken cancellationToken);

    Task<ResultadoAcreditacion> ResolverAdminAsync(
        int idEspecialista, int idAdmin, AccionAcreditacionAdmin accion,
        DatosResolucionAcreditacion datos, CancellationToken cancellationToken);
}
