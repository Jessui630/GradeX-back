namespace GradeX.Application.Sesiones;

public interface IEmailSender
{
    bool Habilitado { get; }

    Task<bool> EnviarRecuperacionAsync(
        string correo, string nombreCompleto, string enlace,
        CancellationToken cancellationToken);
}
