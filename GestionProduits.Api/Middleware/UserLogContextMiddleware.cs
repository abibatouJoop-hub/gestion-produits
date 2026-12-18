using System.Threading.Tasks;
using Serilog.Context;

namespace GestionProduits.Api.Middleware;

public class UserLogContextMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var user = context.User;

        if (user.Identity?.IsAuthenticated != true)
        {
            await next(context);
            return;
        }

        using (LogContext.PushProperty("UserId", user.FindFirst("sub")?.Value))
        using (LogContext.PushProperty("UserName", user.Identity.Name))
        {
            await next(context);
        }
    }
}