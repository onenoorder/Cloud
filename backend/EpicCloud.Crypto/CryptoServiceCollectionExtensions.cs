using EpicCloud.Framework.Security;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace EpicCloud.Crypto;

public static class CryptoServiceCollectionExtensions
{
    public static IServiceCollection AddCrypto(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<CryptoOptions>(configuration.GetSection(CryptoOptions.SectionName));
        return services.AddCryptoComponents().AddCryptoServices();
    }

    private static IServiceCollection AddCryptoComponents(this IServiceCollection services) => services
        .AddSingleton<MasterKeyFile>()
        .AddSingleton<MasterKeyCodec>()
        .AddSingleton<HkdfSha3KeyDeriver>()
        .AddSingleton<Argon2Deriver>()
        .AddSingleton<TokenPayloadCodec>()
        .AddSingleton<HmacTokenSigner>();

    private static IServiceCollection AddCryptoServices(this IServiceCollection services) => services
        .AddSingleton<IClock, SystemClock>()
        .AddSingleton<IMasterKeyProvider, MasterKeyProvider>()
        .AddSingleton<IPasswordHasher, Argon2IdPasswordHasher>()
        .AddSingleton<IContentHasher, Sha3ContentHasher>()
        .AddSingleton<ITokenService, HmacTokenService>();
}
