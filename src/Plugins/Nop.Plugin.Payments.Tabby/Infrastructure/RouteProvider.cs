using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Nop.Web.Framework;
using Nop.Web.Framework.Mvc.Routing;
using Nop.Web.Infrastructure;

namespace Nop.Plugin.Payments.Tabby.Infrastructure;

/// <summary>
/// Represents the plugin route provider
/// </summary>
public class RouteProvider : BaseRouteProvider, IRouteProvider
{
    /// <summary>
    /// Register routes
    /// </summary>
    public void RegisterRoutes(IEndpointRouteBuilder endpointRouteBuilder)
    {
        endpointRouteBuilder.MapControllerRoute(name: TabbyDefaults.Route.Configuration,
            pattern: "Admin/Tabby/Configure",
            defaults: new { controller = "Tabby", action = "Configure", area = AreaNames.ADMIN });

        endpointRouteBuilder.MapControllerRoute(name: TabbyDefaults.Route.Success,
            pattern: "Plugins/Tabby/Success/{orderGuid:guid}",
            defaults: new { controller = "TabbyPublic", action = "Success" });

        endpointRouteBuilder.MapControllerRoute(name: TabbyDefaults.Route.Cancel,
            pattern: "Plugins/Tabby/Cancel/{orderGuid:guid}",
            defaults: new { controller = "TabbyPublic", action = "Cancel" });

        endpointRouteBuilder.MapControllerRoute(name: TabbyDefaults.Route.Failure,
            pattern: "Plugins/Tabby/Failure/{orderGuid:guid}",
            defaults: new { controller = "TabbyPublic", action = "Failure" });

        endpointRouteBuilder.MapControllerRoute(name: TabbyDefaults.Route.Webhook,
            pattern: "Plugins/Tabby/Webhook",
            defaults: new { controller = "TabbyPublic", action = "Webhook" });
    }

    /// <summary>
    /// Gets a priority of route provider
    /// </summary>
    public int Priority => 0;
}
