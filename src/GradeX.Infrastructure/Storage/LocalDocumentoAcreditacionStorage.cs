using GradeX.Application.Acreditaciones;

namespace GradeX.Infrastructure.Storage;

public static class DocumentoAcreditacionStoragePath
{
    private const string RutaPredeterminada = "App_Data/documentos-acreditacion";
    private const string RutaPersistenteAppService = "data/documentos-acreditacion";

    public static string Resolver(
        string? rutaConfigurada,
        string contentRoot,
        bool esDesarrollo,
        string? home)
    {
        if (!string.IsNullOrWhiteSpace(rutaConfigurada))
        {
            return Path.IsPathRooted(rutaConfigurada)
                ? Path.GetFullPath(rutaConfigurada)
                : Path.GetFullPath(Path.Combine(contentRoot, rutaConfigurada));
        }

        if (!esDesarrollo &&
            !string.IsNullOrWhiteSpace(home) &&
            RutaAlmacenamiento.EstaDentro(home, contentRoot))
        {
            return Path.GetFullPath(Path.Combine(home, RutaPersistenteAppService));
        }

        return Path.GetFullPath(Path.Combine(contentRoot, RutaPredeterminada));
    }
}

public sealed class LocalDocumentoAcreditacionStorage : IDocumentoAcreditacionStorage
{
    private readonly string root;

    public LocalDocumentoAcreditacionStorage(string root)
    {
        if (string.IsNullOrWhiteSpace(root))
            throw new ArgumentException("La ruta de documentos es obligatoria.", nameof(root));
        this.root = Path.GetFullPath(root);
    }

    public string Root => root;

    public async Task<string> GuardarAsync(
        Stream contenido, string extension, CancellationToken cancellationToken)
    {
        if (!EsExtensionPermitida(extension))
            throw new ArgumentException("Extensión de documento no permitida.", nameof(extension));

        var ahora = DateTime.UtcNow;
        var relativa = Path.Combine(
            ahora.ToString("yyyy", System.Globalization.CultureInfo.InvariantCulture),
            ahora.ToString("MM", System.Globalization.CultureInfo.InvariantCulture),
            $"{Guid.NewGuid():N}{extension}");
        var destino = Resolver(relativa);
        Directory.CreateDirectory(root);
        Directory.CreateDirectory(Path.GetDirectoryName(destino)!);

        await using var archivo = new FileStream(
            destino, FileMode.CreateNew, FileAccess.Write, FileShare.None,
            bufferSize: 81920, FileOptions.Asynchronous);
        await contenido.CopyToAsync(archivo, cancellationToken);
        return relativa.Replace('\\', '/');
    }

    public Task<Stream?> AbrirAsync(string clave, CancellationToken cancellationToken)
    {
        if (!Directory.Exists(root))
            return Task.FromResult<Stream?>(null);

        var destino = Resolver(clave);
        if (!File.Exists(destino))
            return Task.FromResult<Stream?>(null);
        Stream stream = new FileStream(
            destino, FileMode.Open, FileAccess.Read, FileShare.Read,
            bufferSize: 81920, FileOptions.Asynchronous | FileOptions.SequentialScan);
        return Task.FromResult<Stream?>(stream);
    }

    public Task EliminarAsync(string clave, CancellationToken cancellationToken)
    {
        if (!Directory.Exists(root))
            return Task.CompletedTask;

        var destino = Resolver(clave);
        if (File.Exists(destino))
            File.Delete(destino);
        return Task.CompletedTask;
    }

    private string Resolver(string clave)
    {
        var normalizada = clave.Replace('/', Path.DirectorySeparatorChar);
        var destino = Path.GetFullPath(Path.Combine(root, normalizada));
        if (!RutaAlmacenamiento.EstaDentro(root, destino))
            throw new InvalidOperationException("Ruta de documento fuera del almacenamiento permitido.");
        return destino;
    }

    private static bool EsExtensionPermitida(string extension) =>
        extension is ".pdf" or ".jpg" or ".jpeg" or ".png";
}
