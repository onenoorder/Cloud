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
using EpicCloud.Api.Grpc;
using Grpc.Core;
using Grpc.Net.Client;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Org.BouncyCastle.Crypto.Digests;

namespace EpicCloud.IntegrationTests;

public sealed class TestUser
{
    private TestUser(GrpcChannel channel, AuthResponse auth)
    {
        Folders = new FolderService.FolderServiceClient(channel);
        Files = new FileService.FileServiceClient(channel);
        Headers = new Metadata { { "authorization", "Bearer " + auth.AccessToken } };
    }

    public FolderService.FolderServiceClient Folders { get; }

    public FileService.FileServiceClient Files { get; }

    public Metadata Headers { get; }

    public static async Task<TestUser> RegisterAsync(GrpcChannel channel, string userName)
    {
        AuthService.AuthServiceClient auth = new AuthService.AuthServiceClient(channel);
        AuthResponse response = await auth.RegisterAsync(new RegisterRequest { UserName = userName, Password = "a-long-unique-passphrase-42" });
        return new TestUser(channel, response);
    }

    public static string Sha3(byte[] data)
    {
        Sha3Digest digest = new Sha3Digest(256);
        byte[] hash = new byte[digest.GetDigestSize()];
        digest.BlockUpdate(data, 0, data.Length);
        digest.DoFinal(hash, 0);
        return Convert.ToHexStringLower(hash);
    }
}
