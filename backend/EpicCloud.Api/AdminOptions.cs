namespace EpicCloud.Api;

public sealed class AdminOptions
{
    public const string SectionName = "Admin";

    public static readonly IReadOnlyList<string> DefaultLocalHosts = ["localhost", "127.0.0.1", "[::1]"];

    /// <summary>Host names that count as local; empty means <see cref="DefaultLocalHosts"/> (array binding appends to defaults).</summary>
    public string[] LocalHosts { get; set; } = [];

    public IReadOnlyList<string> EffectiveLocalHosts => LocalHosts.Length == 0 ? DefaultLocalHosts : LocalHosts;
}
