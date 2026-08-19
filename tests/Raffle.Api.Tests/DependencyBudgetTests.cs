// Acceptance Test
// Traces to: L2-031
// Description: Verify runtime dependencies stay within the documented budget and secrets stay out of the repository.

using System.Text.Json;
using System.Text.RegularExpressions;

namespace Raffle.Api.Tests;

public class DependencyBudgetTests
{
    private static readonly string[] AllowedNuGet =
    [
        "Microsoft.EntityFrameworkCore.SqlServer",
        "Microsoft.EntityFrameworkCore.Design",
    ];

    private static readonly string[] AllowedNpm =
    [
        "react",
        "react-dom",
        "react-router-dom",
        "@microsoft/signalr",
    ];

    [Fact]
    public void Backend_runtime_packages_stay_within_the_budget()
    {
        var csproj = File.ReadAllText(Path.Combine(RepoRoot.Find(), "src", "Raffle.Api", "Raffle.Api.csproj"));
        var packages = Regex.Matches(csproj, @"PackageReference Include=""([^""]+)""")
            .Select(m => m.Groups[1].Value)
            .ToList();

        foreach (var package in packages)
            Assert.Contains(package, AllowedNuGet);
    }

    [Fact]
    public void Frontend_runtime_dependencies_stay_within_the_budget()
    {
        var packageJsonPath = Path.Combine(RepoRoot.Find(), "src", "raffle-spa", "package.json");
        using var json = JsonDocument.Parse(File.ReadAllText(packageJsonPath));
        var dependencies = json.RootElement.GetProperty("dependencies").EnumerateObject()
            .Select(p => p.Name)
            .ToList();

        foreach (var dependency in dependencies)
            Assert.Contains(dependency, AllowedNpm);
    }

    [Fact]
    public void No_event_pin_value_exists_in_committed_configuration()
    {
        var apiDir = Path.Combine(RepoRoot.Find(), "src", "Raffle.Api");
        foreach (var settings in Directory.EnumerateFiles(apiDir, "appsettings*.json"))
        {
            using var json = JsonDocument.Parse(File.ReadAllText(settings));
            Assert.False(json.RootElement.TryGetProperty("EventPin", out _),
                $"{Path.GetFileName(settings)} contains an EventPin value; the PIN is environment-only.");
        }
    }
}
