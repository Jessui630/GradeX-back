using GradeX.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;

namespace GradeX.Api.Security;

/// <summary>
/// Despierta Azure SQL Serverless antes de un POST/PUT/PATCH/DELETE.
/// Usa una conexión nueva por intento: una conexión que falló durante 40613
/// no siempre puede reabrirse. No reintenta la escritura, solo la apertura.
/// </summary>
public sealed class DatabaseWarmupMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, IConfiguration configuration)
    {
        var cadena = configuration.GetConnectionString("GradeX");
        var esAzureSql = cadena?.Contains(
            "database.windows.net", StringComparison.OrdinalIgnoreCase) == true;
        if (esAzureSql &&
            context.Request.Path.StartsWithSegments("/api") &&
            context.Request.Method is not ("GET" or "HEAD" or "OPTIONS") &&
            !context.Request.Path.StartsWithSegments("/api/health"))
        {
            for (var intento = 1; ; intento++)
            {
                try
                {
                    await using var conexion = new SqlConnection(cadena);
                    await conexion.OpenAsync(context.RequestAborted);
                    break;
                }
                catch (SqlException exception) when (
                    intento < 5 && SqlRetry.EsTransitorio(exception))
                {
                    var espera = exception.Errors.Cast<SqlError>().Any(error =>
                        error.Number is 40613 or 40540)
                        ? TimeSpan.FromSeconds(Math.Min(20, intento * 5))
                        : TimeSpan.FromMilliseconds(250 * intento);
                    await Task.Delay(espera, context.RequestAborted);
                }
            }
        }

        await next(context);
    }
}
