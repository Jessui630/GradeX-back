namespace GradeX.Infrastructure.Persistence.Models;

public partial class AcreditacionCategoria
{
    public int IdAcreditacionCategoria { get; set; }

    public int IdEspecialista { get; set; }

    public int IdCategoria { get; set; }

    public string Estado { get; set; } = null!;

    public string? Observaciones { get; set; }

    public DateTime FechaSolicitud { get; set; }

    public DateTime? FechaResolucion { get; set; }

    public int? IdAdminResolucion { get; set; }

    public virtual Categorium IdCategoriaNavigation { get; set; } = null!;

    public virtual Especialistum IdEspecialistaNavigation { get; set; } = null!;
}
