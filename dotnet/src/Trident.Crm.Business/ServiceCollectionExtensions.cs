using Microsoft.Extensions.DependencyInjection;
using Trident.Crm.Business.Approval;
using Trident.Crm.Business.Events;
using Trident.Crm.Business.Services;

namespace Trident.Crm.Business;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddCrmBusiness(this IServiceCollection services)
    {
        services.AddScoped<ReferenceData>();
        services.AddScoped<FxService>();
        services.AddSingleton<ApprovalEngine>();
        services.AddScoped<IEventPublisher, OutboxEventPublisher>();
        services.AddScoped<QuoteAccess>();
        services.AddScoped<PermissionService>();
        services.AddScoped<QuoteService>();
        services.AddScoped<QuoteEditService>();
        services.AddScoped<QuoteTemplateService>();
        services.AddScoped<ApproverDirectoryLoader>();
        services.AddScoped<ApprovalService>();
        services.AddScoped<DelegationService>();
        services.AddScoped<EntityService>();
        services.AddScoped<RateService>();
        services.AddScoped<WebhookDispatchService>();
        services.AddHttpClient(WebhookDispatchService.HttpClientName, c => c.Timeout = TimeSpan.FromSeconds(15));
        return services;
    }
}
