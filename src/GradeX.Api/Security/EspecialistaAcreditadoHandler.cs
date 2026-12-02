using System.Security.Claims;
using GradeX.Application.Acreditaciones;
using GradeX.Application.Workflow;
using GradeX.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;

namespace GradeX.Api.Security;

public sealed class EspecialistaAcreditadoRequirement : IAuthorizationRequirement;

public sealed class EspecialistaAcreditadoHandler(GradeXDbContext db)
    : AuthorizationHandler<EspecialistaAcreditadoRequirement>
{
    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        EspecialistaAcreditadoRequirement requirement)
    {
        if (context.User.Identity?.IsAuthenticated != true ||
            !context.User.IsInRole("Especialista"))
            return;

        var valor = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(valor, out var idUsuario) || idUsuario <= 0)
            return;

        var acreditado = await db.Especialista
            .AsNoTracking()
            .AnyAsync(e =>
                e.IdUsuario == idUsuario &&
                e.Estado == FlujoGradeX.EstadosEspecialista.Activo &&
                e.EstadoAcreditacion == EstadosAcreditacion.Acreditado &&
                e.IdUsuarioNavigation.Activo);
        if (acreditado)
            context.Succeed(requirement);
    }
}
