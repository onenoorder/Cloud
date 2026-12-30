using EpicCloud.Domain.Contracts.Gateways;
using EpicCloud.Framework.Security;
using Microsoft.Extensions.Options;
using Org.BouncyCastle.Crypto.Digests;

namespace EpicCloud.Storage.Tests;

/// <summary>Builds a real temp storage root per test and removes it on dispose.</summary>
public sealed class StorageFixture : IDisposable
{
    public StorageFixture()
    {
        Root = Path.Combine(Path.GetTempPath(), "epiccloud-storage-" + Guid.NewGuid().ToString("N"));
        Options = Microsoft.Extensions.Options.Options.Create(new StorageOptions { RootPath = Root });
        Resolver = new SafePathResolver(Options, new PathContainment(), new ReparsePointGuard(new PathContainment()));
        Gateway = BuildGateway();
        Directory.CreateDirectory(Root);
    }

    public string Root { get; }

    public IOptions<StorageOptions> Options { get; }

    public SafePathResolver Resolver { get; }

    public FileStorageGateway Gateway { get; }

    public Guid UserId { get; } = Guid.NewGuid();

    public string UserRoot => Path.Combine(Root, UserId.ToString("D"));

    public string UserPath(params string[] names) => Path.Combine([UserRoot, .. names]);

    public StorageLocation Loc(params string[] names) => new(UserId, names);

    public StorageLocation LocOf(Guid owner, params string[] names) => new(owner, names);

    public StorageFixture WithUserRoot()
    {
        Directory.CreateDirectory(UserRoot);
        return this;
    }

    public StorageFixture WithFolder(params string[] names)
    {
        Directory.CreateDirectory(UserPath(names));
        return this;
    }

    public StorageFixture WithFile(string content, params string[] names)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(UserPath(names))!);
        File.WriteAllText(UserPath(names), content);
        return this;
    }

    public StorageFixture WithPart(Guid sessionId, string content)
    {
        Directory.CreateDirectory(Path.Combine(Root, ".uploads"));
        File.WriteAllText(PartPath(sessionId), content);
        return this;
    }

    public string PartPath(Guid sessionId) => Path.Combine(Root, ".uploads", sessionId + ".part");

    public void Dispose()
    {
        if (Directory.Exists(Root))
        {
            Directory.Delete(Root, true);
        }
    }

    private FileStorageGateway BuildGateway()
    {
        FileSystemGuard guard = new FileSystemGuard();
        ReadStreamOpener opener = new ReadStreamOpener();
        FolderOperations folders = new FolderOperations(Resolver, guard, new PathContainment());
        UploadPartStore uploads = new UploadPartStore(Resolver, guard, opener, new Sha3TestHasher());
        return new FileStorageGateway(folders, new FileOperations(Resolver, guard, opener), uploads, new UserRootRemover(Resolver, uploads), new StorageExceptionTranslator());
    }
}
