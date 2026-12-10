using MultiTenant.Application.Authorization;
using MultiTenant.Application.Services;

namespace MultiTenant.Api.Endpoints;

public static class ReportEndpoints
{
    public static IEndpointRouteBuilder MapReportEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/reports/order-summary", async (IReportService reports, CancellationToken cancellationToken) =>
            {
                var summary = await reports.GetOrderSummaryAsync(cancellationToken);
                return Results.Ok(summary);
            })
            .WithTags("Reports")
            .RequireAuthorization(AuthPolicies.TenantMember);

        return endpoints;
    }
}
