using System;
using System.Collections.Generic;

namespace GradeX.Infrastructure.Persistence.Models;

public partial class Especialistum
{
    public int IdEspecialista { get; set; }

    public int IdUsuario { get; set; }

    public short? AniosExperiencia { get; set; }

    public string Estado { get; set; } = null!;

    public string? Biografia { get; set; }

    public string? Profesion { get; set; }

    public string? FormacionAcademica { get; set; }

    public string? Institucion { get; set; }

    public string? DescripcionProfesional { get; set; }

    public string EstadoAcreditacion { get; set; } = "PERFIL_INCOMPLETO";

    public DateTime? FechaSolicitudAcreditacion { get; set; }

    public DateTime? FechaResolucionAcreditacion { get; set; }

    public int? IdAdminResolucion { get; set; }

    public string? ObservacionesAdmin { get; set; }

    public bool OrigenDemo { get; set; }

    public DateTime FechaAlta { get; set; }

    public virtual ICollection<AcreditacionCategoria> AcreditacionCategoria { get; set; } = new List<AcreditacionCategoria>();

    public virtual ICollection<AsignacionEspecialistum> AsignacionEspecialista { get; set; } = new List<AsignacionEspecialistum>();

    public virtual ICollection<DocumentoAcreditacion> DocumentoAcreditacion { get; set; } = new List<DocumentoAcreditacion>();

    public virtual ICollection<EspecialidadEspecialistum> EspecialidadEspecialista { get; set; } = new List<EspecialidadEspecialistum>();

    public virtual ICollection<Evaluacion> Evaluacions { get; set; } = new List<Evaluacion>();

    public virtual ICollection<HistorialAcreditacion> HistorialAcreditacion { get; set; } = new List<HistorialAcreditacion>();

    public virtual Usuario? IdAdminResolucionNavigation { get; set; }

    public virtual Usuario IdUsuarioNavigation { get; set; } = null!;
}
