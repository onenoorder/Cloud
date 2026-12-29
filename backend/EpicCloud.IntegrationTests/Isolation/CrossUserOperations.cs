using EpicCloud.Api.Grpc;
using EpicCloud.IntegrationTests.Support;
using Google.Protobuf;

namespace EpicCloud.IntegrationTests.Isolation;

/// <summary>Every call the attacker can make that targets a resource of the victim.</summary>
public static class CrossUserOperations
{
    private static readonly Dictionary<string, Func<TwoUserWorld, Task>> All = new()
    {
        ["ListVictimRoot"] = w => w.Attacker.Folders.ListFolderAsync(new ListFolderRequest { FolderId = w.VictimRoot.Id }, w.Attacker.Headers).ResponseAsync,
        ["ListVictimFolder"] = w => w.Attacker.Folders.ListFolderAsync(new ListFolderRequest { FolderId = w.VictimFolder.Id }, w.Attacker.Headers).ResponseAsync,
        ["CreateFolderInVictimFolder"] = w => w.Attacker.Folders.CreateFolderAsync(new CreateFolderRequest { ParentId = w.VictimFolder.Id, Name = "planted" }, w.Attacker.Headers).ResponseAsync,
        ["RenameVictimFolder"] = w => w.Attacker.Folders.RenameFolderAsync(new RenameFolderRequest { FolderId = w.VictimFolder.Id, NewName = "renamed" }, w.Attacker.Headers).ResponseAsync,
        ["MoveVictimFolderToOwnFolder"] = w => w.Attacker.Folders.MoveFolderAsync(new MoveFolderRequest { FolderId = w.VictimFolder.Id, NewParentId = w.AttackerFolder.Id }, w.Attacker.Headers).ResponseAsync,
        ["MoveOwnFolderIntoVictimFolder"] = w => w.Attacker.Folders.MoveFolderAsync(new MoveFolderRequest { FolderId = w.AttackerFolder.Id, NewParentId = w.VictimFolder.Id }, w.Attacker.Headers).ResponseAsync,
        ["DeleteVictimFolder"] = w => w.Attacker.Folders.DeleteFolderAsync(new DeleteFolderRequest { FolderId = w.VictimFolder.Id }, w.Attacker.Headers).ResponseAsync,
        ["DeleteVictimRoot"] = w => w.Attacker.Folders.DeleteFolderAsync(new DeleteFolderRequest { FolderId = w.VictimRoot.Id }, w.Attacker.Headers).ResponseAsync,
        ["DownloadVictimFile"] = w => w.Attacker.DownloadAsync(w.VictimFile.Id),
        ["RenameVictimFile"] = w => w.Attacker.Files.RenameFileAsync(new RenameFileRequest { FileId = w.VictimFile.Id, NewName = "stolen.txt" }, w.Attacker.Headers).ResponseAsync,
        ["MoveVictimFileToOwnFolder"] = w => w.Attacker.Files.MoveFileAsync(new MoveFileRequest { FileId = w.VictimFile.Id, NewFolderId = w.AttackerFolder.Id }, w.Attacker.Headers).ResponseAsync,
        ["MoveOwnFileIntoVictimFolder"] = w => w.Attacker.Files.MoveFileAsync(new MoveFileRequest { FileId = w.AttackerFile.Id, NewFolderId = w.VictimFolder.Id }, w.Attacker.Headers).ResponseAsync,
        ["DeleteVictimFile"] = w => w.Attacker.Files.DeleteFileAsync(new DeleteFileRequest { FileId = w.VictimFile.Id }, w.Attacker.Headers).ResponseAsync,
        ["StartUploadIntoVictimFolder"] = w => w.Attacker.Files.StartUploadAsync(new StartUploadRequest { FolderId = w.VictimFolder.Id, Name = "planted.txt", Size = 1, ContentType = "text/plain" }, w.Attacker.Headers).ResponseAsync,
        ["UploadChunkToVictimSession"] = w => w.Attacker.Files.UploadChunkAsync(new UploadChunkRequest { SessionId = w.VictimSession.SessionId, Offset = 5, Data = ByteString.CopyFrom("67890"u8.ToArray()) }, w.Attacker.Headers).ResponseAsync,
        ["CompleteVictimSession"] = w => w.Attacker.Files.CompleteUploadAsync(new CompleteUploadRequest { SessionId = w.VictimSession.SessionId, Sha3256 = TestUser.Sha3("1234567890"u8.ToArray()) }, w.Attacker.Headers).ResponseAsync,
    };

    public static TheoryData<string> Names => new(All.Keys);

    public static Func<Task> Call(string name, TwoUserWorld world) => () => All[name](world);
}
