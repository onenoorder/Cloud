using EpicCloud.Api.Grpc;
using Google.Protobuf;

namespace EpicCloud.IntegrationTests.Support;

/// <summary>Two registered users: a victim owning a folder, a file and an unfinished upload, and an attacker owning a folder and a file.</summary>
public sealed class TwoUserWorld
{
    public static readonly byte[] SecretContent = "victim secret"u8.ToArray();

    private TwoUserWorld(TestUser attacker, TestUser victim)
    {
        Attacker = attacker;
        Victim = victim;
    }

    public TestUser Attacker { get; }

    public TestUser Victim { get; }

    public Folder VictimRoot { get; private set; } = new();

    public Folder VictimFolder { get; private set; } = new();

    public FileItem VictimFile { get; private set; } = new();

    public UploadSession VictimSession { get; private set; } = new();

    public Folder AttackerFolder { get; private set; } = new();

    public FileItem AttackerFile { get; private set; } = new();

    public static async Task<TwoUserWorld> CreateAsync(EpicCloudFactory factory)
    {
        TestUser attacker = await TestUser.RegisterAsync(factory.CreateGrpcChannel(), UniqueName.For("attacker"));
        TestUser victim = await TestUser.RegisterAsync(factory.CreateGrpcChannel(), UniqueName.For("victim"));
        TwoUserWorld world = new(attacker, victim);
        await world.PopulateVictimAsync();
        await world.PopulateAttackerAsync();
        return world;
    }

    public async Task<List<FolderContent>> VictimListingsAsync()
    {
        FolderContent root = await Victim.Folders.ListFolderAsync(new ListFolderRequest { FolderId = VictimRoot.Id }, Victim.Headers);
        FolderContent folder = await Victim.Folders.ListFolderAsync(new ListFolderRequest { FolderId = VictimFolder.Id }, Victim.Headers);
        return [root, folder];
    }

    private async Task PopulateVictimAsync()
    {
        VictimRoot = await Victim.RootAsync();
        VictimFolder = await Victim.Folders.CreateFolderAsync(new CreateFolderRequest { ParentId = VictimRoot.Id, Name = "Secrets" }, Victim.Headers);
        VictimFile = await Victim.UploadAsync(VictimFolder.Id, "secret.txt", SecretContent);
        VictimSession = await StartUnfinishedUploadAsync();
    }

    private async Task PopulateAttackerAsync()
    {
        Folder root = await Attacker.RootAsync();
        AttackerFolder = await Attacker.Folders.CreateFolderAsync(new CreateFolderRequest { ParentId = root.Id, Name = "Mine" }, Attacker.Headers);
        AttackerFile = await Attacker.UploadAsync(AttackerFolder.Id, "mine.txt", "mine"u8.ToArray());
    }

    private async Task<UploadSession> StartUnfinishedUploadAsync()
    {
        UploadSession session = await Victim.Files.StartUploadAsync(new StartUploadRequest { FolderId = VictimFolder.Id, Name = "pending.txt", Size = 10, ContentType = "text/plain" }, Victim.Headers);
        await Victim.Files.UploadChunkAsync(new UploadChunkRequest { SessionId = session.SessionId, Offset = 0, Data = ByteString.CopyFrom("12345"u8.ToArray()) }, Victim.Headers);
        return session;
    }
}
