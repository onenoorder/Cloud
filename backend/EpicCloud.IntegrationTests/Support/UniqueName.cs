namespace EpicCloud.IntegrationTests.Support;

public static class UniqueName
{
    public static string For(string prefix) => prefix + "-" + Guid.NewGuid().ToString("N")[..8];
}
