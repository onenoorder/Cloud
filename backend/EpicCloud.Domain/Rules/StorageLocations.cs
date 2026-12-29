using EpicCloud.Domain.Contracts.Gateways;

namespace EpicCloud.Domain.Rules;

/// <summary>Pure helpers to derive related storage locations.</summary>
internal static class StorageLocations
{
    public static StorageLocation Child(StorageLocation parent, string name) =>
        parent with { FolderNames = [.. parent.FolderNames, name] };

    public static StorageLocation Parent(StorageLocation location) =>
        location with { FolderNames = location.FolderNames.Take(location.FolderNames.Count - 1).ToList() };

    public static StorageLocation Renamed(StorageLocation location, string newName) => Child(Parent(location), newName);

    public static string NameOf(StorageLocation location) => location.FolderNames[^1];
}
