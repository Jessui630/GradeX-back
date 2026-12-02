namespace GradeX.Infrastructure.Persistence.Models;

public partial class HistorialAcreditacion
{
    public long IdHistorial { get; set; }

    public int IdEspecialista { get; set; }

    public string EstadoAnterior { get; set; } = null!;

    public string EstadoNuevo { get; set; } = null!;

    public string Accion { get; set; } = null!;

    public string? Observaciones { get; set; }

    public int? IdAdmin { get; set; }

    public DateTime Fecha { get; set; }

    public virtual Usuario? IdAdminNavigation { get; set; }

    public virtual Especialistum IdEspecialistaNavigation { get; set; } = null!;
}
