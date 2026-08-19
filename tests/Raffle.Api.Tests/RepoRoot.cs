namespace Raffle.Api.Tests;

public static class RepoRoot
{
    /// <summary>Walks up from the test binaries to the folder holding Raffle.sln.</summary>
    public static string Find()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Raffle.sln")))
            dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("Raffle.sln not found above test binaries.");
    }
}
