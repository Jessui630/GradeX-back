using GradeX.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace GradeX.Api.Security;

/// <summary>
/// Despierta Azure SQL Serverless antes de un POST/PUT/PATCH/DELETE.
/// No reintenta la escritura: únicamente la apertura de conexión, para que la
/// reanudación de 40613 no convierta el primer registro/cambio en un 503.
/// </summary>
public sealed class DatabaseWarmupMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(
        HttpContext context, GradeXDbContext db, IConfiguration configuration)
    {
        var cadena = configuration.GetConnectionString("GradeX");
        var esAzureSql = cadena?.Contains(
            "database.windows.net", StringComparison.OrdinalIgnoreCase) == true;
        if (esAzureSql &&
            context.Request.Path.StartsWithSegments("/api") &&
            context.Request.Method is not ("GET" or "HEAD" or "OPTIONS") &&
            !context.Request.Path.StartsWithSegments("/api/health"))
        {
            await SqlRetry.EjecutarAsync(async cancellationToken =>
            {
                await db.Database.OpenConnectionAsync(cancellationToken);
                return true;
            }, context.RequestAborted);
        }

        await next(context);
    }
}
