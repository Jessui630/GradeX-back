using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using GradeX.Application.Sesiones;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace GradeX.Infrastructure.Correos;

public sealed class BrevoEmailOptions
{
    public bool Enabled { get; set; }
    public string? ApiKey { get; set; }
    public string? From { get; set; }
    public string? FromName { get; set; } = "GradeX";
    public string ApiUrl { get; set; } = "https://api.brevo.com/v3/smtp/email";
}

public sealed class BrevoEmailSender(
    HttpClient httpClient,
    IOptions<BrevoEmailOptions> options,
    ILogger<BrevoEmailSender> logger) : IEmailSender
{
    private static readonly Action<ILogger, Exception?> LogSinConfigurar =
        LoggerMessage.Define(
            LogLevel.Warning,
            new EventId(4101, "CorreoNoConfigurado"),
            "El correo transaccional no está configurado; se omitió el envío de recuperación.");

    private static readonly Action<ILogger, int, Exception?> LogRechazoProveedor =
        LoggerMessage.Define<int>(
            LogLevel.Warning,
            new EventId(4102, "CorreoRechazado"),
            "El proveedor de correo rechazó el envío de recuperación con estado {Status}.");

    private static readonly Action<ILogger, string, Exception?> LogErrorEnvio =
        LoggerMessage.Define<string>(
            LogLevel.Warning,
            new EventId(4103, "CorreoError"),
            "No fue posible enviar el correo de recuperación: {Tipo}.");

    private readonly BrevoEmailOptions config = options.Value;

    public bool Habilitado =>
        config.Enabled &&
        !string.IsNullOrWhiteSpace(config.ApiKey) &&
        !string.IsNullOrWhiteSpace(config.From);

    public async Task<bool> EnviarRecuperacionAsync(
        string correo, string nombreCompleto, string enlace,
        CancellationToken cancellationToken)
    {
        if (!Habilitado)
        {
            LogSinConfigurar(logger, null);
            return false;
        }

        var html = PlantillaRecuperacion(nombreCompleto, enlace);
        var payload = new
        {
            sender = new
            {
                name = string.IsNullOrWhiteSpace(config.FromName) ? "GradeX" : config.FromName,
                email = config.From
            },
            to = new[] { new { email = correo, name = nombreCompleto } },
            subject = "Restablece tu contraseña de GradeX",
            htmlContent = html,
            textContent =
                $"Hola {nombreCompleto}. Restablece tu contraseña de GradeX en {enlace}. " +
                "El enlace vence en 30 minutos. Si no lo solicitaste, ignora este mensaje."
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, config.ApiUrl)
        {
            Content = JsonContent.Create(payload)
        };
        request.Headers.TryAddWithoutValidation("api-key", config.ApiKey);
        request.Headers.TryAddWithoutValidation("accept", "application/json");

        try
        {
            using var response = await httpClient.SendAsync(request, cancellationToken);
            if (response.IsSuccessStatusCode)
                return true;

            LogRechazoProveedor(logger, (int)response.StatusCode, null);
            return false;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            LogErrorEnvio(logger, ex.GetType().Name, ex);
            return false;
        }
    }

    private static string PlantillaRecuperacion(string nombre, string enlace)
    {
        var nombreSeguro = System.Net.WebUtility.HtmlEncode(nombre);
        var enlaceSeguro = System.Net.WebUtility.HtmlEncode(enlace);
        var builder = new StringBuilder();
        builder.Append("""
<!doctype html>
<html lang="es">
<head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"></head>
<body style="margin:0;background:#f4f1fa;font-family:Segoe UI,Arial,sans-serif;color:#1c1728">
  <table role="presentation" width="100%" cellspacing="0" cellpadding="0" style="background:#f4f1fa;padding:28px 12px">
    <tr><td align="center">
      <table role="presentation" width="100%" cellspacing="0" cellpadding="0" style="max-width:560px;background:#ffffff;border:1px solid #e8e2f2;border-radius:18px;overflow:hidden">
        <tr><td style="padding:24px 28px;background:#24143f;color:#ffffff">
          <div style="font-size:22px;font-weight:700;letter-spacing:-0.5px">GradeX</div>
          <div style="font-size:12px;opacity:.78;margin-top:4px">Evaluación y certificación de calidad</div>
        </td></tr>
        <tr><td style="padding:28px">
          <p style="margin:0 0 12px;font-size:16px">Hola, {NOMBRE}.</p>
          <p style="margin:0 0 18px;line-height:1.6;color:#3b334d">
            Recibimos una solicitud para restablecer la contraseña de tu cuenta GradeX.
            Usa el siguiente botón para crear una nueva contraseña.
          </p>
          <p style="margin:24px 0">
            <a href="{ENLACE}" style="display:inline-block;padding:13px 22px;border-radius:10px;background:#6336d8;color:#ffffff;text-decoration:none;font-weight:600">
              Restablecer contraseña
            </a>
          </p>
          <p style="margin:0 0 8px;font-size:13px;color:#635b76">
            El enlace vence en 30 minutos y solo puede utilizarse una vez.
          </p>
          <p style="margin:0;font-size:13px;color:#635b76">
            Si no solicitaste este cambio, ignora este mensaje. Tu contraseña actual permanecerá vigente.
          </p>
        </td></tr>
        <tr><td style="padding:16px 28px;background:#fbf9ff;color:#7b738d;font-size:12px">
          GradeX · Este mensaje fue generado automáticamente; no respondas a este correo.
        </td></tr>
      </table>
    </td></tr>
  </table>
</body>
</html>
""");
        return builder
            .Replace("{NOMBRE}", nombreSeguro)
            .Replace("{ENLACE}", enlaceSeguro)
            .ToString();
    }
}
