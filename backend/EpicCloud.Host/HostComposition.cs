using EpicCloud.Persistence.Configurations;
using EpicCloud.Persistence.Gateways;
using EpicCloud.Persistence.Infrastructure;
using EpicCloud.Persistence.Mappers;
using EpicCloud.Persistence.Records;
using EpicCloud.Api.Errors;
using EpicCloud.Api.Mapping;
using EpicCloud.Api.RateLimiting;
using EpicCloud.Api.Security;
using EpicCloud.Api.Services;
using EpicCloud.Api;
using EpicCloud.Crypto;
using EpicCloud.Domain;
using EpicCloud.Domain.Contracts;
using EpicCloud.Persistence;
using EpicCloud.Services;
using EpicCloud.Storage;

namespace EpicCloud.Host;

public static class HostComposition
{
    public static WebApplicationBuilder AddEpicCloud(this WebApplicationBuilder builder)
    {
        builder.Services.AddSingleton(DomainOptionsFrom(builder.Configuration));
        builder.Services.AddSingleton(TransportOptionsFrom(builder.Configuration));
        builder.Services.AddCrypto(builder.Configuration).AddDomain().AddPersistence(builder.Configuration);
        builder.Services.AddStorage(builder.Configuration).AddServices().AddApi(builder.Configuration);
        return builder.AddDevelopmentTools();
    }

    private static WebApplicationBuilder AddDevelopmentTools(this WebApplicationBuilder builder)
    {
        if (builder.Environment.IsDevelopment())
        {
            builder.Services.AddGrpcReflection();
        }

        return builder;
    }

    private static DomainOptions DomainOptionsFrom(IConfiguration configuration) =>
        configuration.GetSection("Domain").Get<DomainOptions>() ?? new DomainOptions();

    private static TransportOptions TransportOptionsFrom(IConfiguration configuration) =>
        configuration.GetSection("Transport").Get<TransportOptions>() ?? new TransportOptions();
}
