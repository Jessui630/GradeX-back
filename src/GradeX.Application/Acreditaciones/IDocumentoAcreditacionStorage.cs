namespace GradeX.Application.Acreditaciones;

public interface IDocumentoAcreditacionStorage
{
    string Root { get; }

    Task<string> GuardarAsync(
        Stream contenido, string extension, CancellationToken cancellationToken);

    Task<Stream?> AbrirAsync(string clave, CancellationToken cancellationToken);

    Task EliminarAsync(string clave, CancellationToken cancellationToken);
}
