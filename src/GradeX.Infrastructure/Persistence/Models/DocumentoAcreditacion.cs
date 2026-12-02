namespace GradeX.Infrastructure.Persistence.Models;

public partial class DocumentoAcreditacion
{
    public long IdDocumento { get; set; }

    public int IdEspecialista { get; set; }

    public int? IdCategoria { get; set; }

    public string TipoDocumento { get; set; } = null!;

    public string NombreOriginal { get; set; } = null!;

    public string ClaveAlmacenamiento { get; set; } = null!;

    public string TipoContenido { get; set; } = null!;

    public long TamanoBytes { get; set; }

    public string HashSha256 { get; set; } = null!;

    public DateTime FechaCarga { get; set; }

    public bool Activo { get; set; }

    public virtual Categorium? IdCategoriaNavigation { get; set; }

    public virtual Especialistum IdEspecialistaNavigation { get; set; } = null!;
}
