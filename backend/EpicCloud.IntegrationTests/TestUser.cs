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
using EpicCloud.IntegrationTests.Support;
using Google.Protobuf;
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
        Account = new AuthService.AuthServiceClient(channel);
        Session = auth;
        Headers = new Metadata { { "authorization", "Bearer " + auth.AccessToken } };
    }

    public const string Password = "a-long-unique-passphrase-42";

    public FolderService.FolderServiceClient Folders { get; }

    public FileService.FileServiceClient Files { get; }

    public AuthService.AuthServiceClient Account { get; }

    public AuthResponse Session { get; }

    public Metadata Headers { get; }

    public static async Task<TestUser> RegisterAsync(GrpcChannel channel, string userName)
    {
        AuthService.AuthServiceClient auth = new AuthService.AuthServiceClient(channel);
        AuthResponse response = await auth.RegisterAsync(new RegisterRequest { UserName = userName, Password = Password });
        return new TestUser(channel, response);
    }

    /// <summary>Registers the user and lets the admin approve storage access, as a normal installation would.</summary>
    public static async Task<TestUser> RegisterApprovedAsync(EpicCloudFactory factory, string userName)
    {
        TestUser user = await RegisterAsync(factory.CreateGrpcChannel(), userName);
        AdminSession admin = await AdminSession.SignInAsync(factory);
        await admin.SetStorageAccessAsync(userName, true);
        return user;
    }

    public async Task<Folder> RootAsync() => await Folders.GetRootAsync(new Empty(), Headers);

    public async Task<FileItem> UploadAsync(string folderId, string name, byte[] content)
    {
        UploadSession session = await Files.StartUploadAsync(new StartUploadRequest { FolderId = folderId, Name = name, Size = content.Length, ContentType = "text/plain" }, Headers);
        await Files.UploadChunkAsync(new UploadChunkRequest { SessionId = session.SessionId, Offset = 0, Data = ByteString.CopyFrom(content) }, Headers);
        return await Files.CompleteUploadAsync(new CompleteUploadRequest { SessionId = session.SessionId, Sha3256 = Sha3(content) }, Headers);
    }

    public async Task<byte[]> DownloadAsync(string fileId)
    {
        using AsyncServerStreamingCall<FileChunk> call = Files.Download(new DownloadRequest { FileId = fileId }, Headers);
        List<byte[]> chunks = await call.ResponseStream.ReadAllAsync().Select(chunk => chunk.Data.ToByteArray()).ToListAsync();
        return chunks.SelectMany(chunk => chunk).ToArray();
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
