using EpicCloud.Domain.Contracts;
using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.Gateways;
using EpicCloud.Domain.Contracts.ValueObjects;
using EpicCloud.Domain.Files;
using EpicCloud.Domain.Folders;
using EpicCloud.Domain.Rules;
using EpicCloud.Domain.Users;
using EpicCloud.Framework.Security;

namespace EpicCloud.Domain.Tests.Support;

/// <summary>Per-test fixture: substituted gateways, a small folder tree and factories for the real domain classes.</summary>
internal sealed class DomainTestContext
{
    private readonly Dictionary<Guid, List<Folder>> paths = [];

    public DomainTestContext()
    {
        Transactions.BeginAsync(Arg.Any<CancellationToken>()).Returns(Transaction);
        Clock.UtcNow.Returns(TestClock.Now);
        Root = AddRoot();
        AddUser(1_000);
    }

    public Guid OwnerId { get; } = Guid.NewGuid();

    public IUserGateway Users { get; } = Substitute.For<IUserGateway>();

    public IRefreshTokenGateway RefreshTokens { get; } = Substitute.For<IRefreshTokenGateway>();

    public IFolderGateway Folders { get; } = Substitute.For<IFolderGateway>();

    public IFileGateway Files { get; } = Substitute.For<IFileGateway>();

    public ISessionGateway Sessions { get; } = Substitute.For<ISessionGateway>();

    public IFileStorageGateway Storage { get; } = Substitute.For<IFileStorageGateway>();

    public ITransactionGateway Transactions { get; } = Substitute.For<ITransactionGateway>();

    public IDomainTransaction Transaction { get; } = Substitute.For<IDomainTransaction>();

    public IClock Clock { get; } = Substitute.For<IClock>();

    public DomainOptions Options { get; set; } = new();

    public Folder Root { get; }

    public OwnedResourceFinder Finder => new(Users, Folders, Files, Sessions);

    public StorageLocationResolver Locations => new(Folders);

    public NameUniquenessSpecification Names => new(Folders, Files);

    public FolderSubtreeGuard SubtreeGuard => new(Finder, Folders);

    public QuotaGuard Quota => new(Finder, Files);

    public StorageApprovalGuard Approval => new(Finder);

    public FolderDepthGuard DepthGuard => new(Options);

    public DomainTransactionRunner Runner => new(Transactions);

    public UploadDiscarder Discarder => new(Sessions, Storage, Runner);

    public UploadExpiryGuard ExpiryGuard => new(Clock, Discarder);

    public UploadIntegrityVerifier Verifier => new(Storage, Discarder);

    public UploadCommitter Committer => new(Locations, Files, Sessions, Storage, Clock, Runner);

    public FolderCreator FolderCreator => new(Approval, Finder, Names, Locations, Folders, Storage, Runner);

    public FolderRenamer FolderRenamer => new(Finder, Names, Locations, Folders, Storage, Runner);

    public FolderMover FolderMover => new(Finder, Names, SubtreeGuard, Locations, Folders, Storage, Runner);

    public FolderDeleter FolderDeleter => new(Finder, Locations, Folders, Storage, Runner);

    public UserRegistrar Registrar => new(Users, Folders, Storage, Clock, Options, Runner);

    public FolderPathWalker PathWalker => new(Names, Folders, Storage);

    public FolderPathEnsurer PathEnsurer => new(Approval, Finder, Locations, DepthGuard, PathWalker, Storage, Runner);

    public UserLister Lister => new(Users, Files);

    public QuotaSetter QuotaSetter => new(Finder, Users, Files);

    public StorageAccessSetter AccessSetter => new(Finder, Users, Files, Sessions, Storage, Runner);

    public UserDeleter UserDeleter => new(Finder, Users, Sessions, Storage, Runner);

    public Folder AddFolder(string name, Folder parent)
    {
        Folder folder = Folder.CreateChild(OwnerId, parent.Id, ItemName.Create(name));
        Register(folder, [.. paths[parent.Id], folder]);
        return folder;
    }

    public FileItem AddFile(string name, Folder folder)
    {
        FileItem file = new FileItemBuilder().InFolder(OwnerId, folder.Id).Named(name).Build();
        Files.FindAsync(OwnerId, file.Id, Arg.Any<CancellationToken>()).Returns(file);
        return file;
    }

    public UploadSession AddSession(Func<UploadSessionBuilder, UploadSessionBuilder> configure, Folder folder)
    {
        UploadSession session = configure(new UploadSessionBuilder().InFolder(OwnerId, folder.Id)).Build();
        Sessions.FindAsync(OwnerId, session.Id, Arg.Any<CancellationToken>()).Returns(session);
        return session;
    }

    public User AddUser(long quotaBytes)
    {
        User user = new UserBuilder().WithId(OwnerId).WithQuota(quotaBytes).WithRootFolder(Root.Id).Build();
        Users.FindByIdAsync(OwnerId, Arg.Any<CancellationToken>()).Returns(user);
        return user;
    }

    public User AddUnapprovedUser()
    {
        User user = new UserBuilder().WithId(OwnerId).Unapproved().WithRootFolder(Root.Id).Build();
        Users.FindByIdAsync(OwnerId, Arg.Any<CancellationToken>()).Returns(user);
        return user;
    }

    public StorageLocation MatchLocation(params string[] folderNames) =>
        Arg.Is<StorageLocation>(location => location.OwnerId == OwnerId && location.FolderNames.SequenceEqual(folderNames));

    private Folder AddRoot()
    {
        Folder root = Folder.CreateRoot(OwnerId);
        Register(root, []);
        return root;
    }

    private void Register(Folder folder, List<Folder> path)
    {
        paths[folder.Id] = path;
        Folders.FindAsync(OwnerId, folder.Id, Arg.Any<CancellationToken>()).Returns(folder);
        Folders.GetPathAsync(OwnerId, folder.Id, Arg.Any<CancellationToken>()).Returns(path);
    }
}
