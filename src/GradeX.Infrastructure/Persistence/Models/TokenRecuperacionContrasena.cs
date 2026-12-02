namespace GradeX.Infrastructure.Persistence.Models;

public partial class TokenRecuperacionContrasena
{
    public long IdToken { get; set; }

    public int IdUsuario { get; set; }

    public string TokenHash { get; set; } = null!;

    public DateTime FechaCreacion { get; set; }

    public DateTime FechaExpiracion { get; set; }

    public DateTime? FechaUso { get; set; }

    public virtual Usuario IdUsuarioNavigation { get; set; } = null!;
}
