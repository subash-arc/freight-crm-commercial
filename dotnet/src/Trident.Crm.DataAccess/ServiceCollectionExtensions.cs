using Microsoft.Extensions.DependencyInjection;
using Trident.Crm.DataAccess.Core;
using Trident.Crm.DataAccess.Repositories;

namespace Trident.Crm.DataAccess;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddCrmDataAccess(this IServiceCollection services, Action<OracleOptions> configure)
    {
        services.Configure(configure);
        services.AddScoped<IDbSession, OracleDbSession>();
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<IEntityClock, EntityClock>();
        services.AddScoped(typeof(ICrudRepository<>), typeof(CrudRepository<>));
        services.AddScoped<IQuoteRepository, QuoteRepository>();
        services.AddScoped<ITemplateRepository, TemplateRepository>();
        services.AddScoped<IMasterRepository, MasterRepository>();
        services.AddScoped<IApprovalRepository, ApprovalRepository>();
        services.AddScoped<IRateRepository, RateRepository>();
        services.AddScoped<IIntegrationRepository, IntegrationRepository>();
        return services;
    }
}
