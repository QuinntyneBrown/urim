// Acceptance Test
// Traces to: L2-030
// Description: Verify the solution stays at one web project, one test project, one React app, with no repository/mediator layers.

using System.Text.RegularExpressions;

namespace Raffle.Api.Tests;

public class SolutionStructureTests
{
    [Fact]
    public void Solution_references_exactly_one_web_and_one_test_project()
    {
        var root = RepoRoot.Find();
        var sln = File.ReadAllText(Path.Combine(root, "Raffle.sln"));
        var projects = Regex.Matches(sln, @"""[^""]+\.csproj""")
            .Select(m => m.Value.Trim('"'))
            .ToList();

        Assert.Equal(2, projects.Count);
        Assert.Contains(projects, p => p.EndsWith("Raffle.Api.csproj"));
        Assert.Contains(projects, p => p.EndsWith("Raffle.Api.Tests.csproj"));
    }

    [Fact]
    public void Repository_contains_exactly_one_react_application()
    {
        var root = RepoRoot.Find();
        var packageFiles = Directory.EnumerateFiles(Path.Combine(root, "src"), "package.json", SearchOption.AllDirectories)
            .Where(p => !p.Contains($"{Path.DirectorySeparatorChar}node_modules{Path.DirectorySeparatorChar}"))
            .ToList();

        var apps = packageFiles.Where(p => File.ReadAllText(p).Contains("\"react\"")).ToList();
        Assert.Single(apps);
        Assert.EndsWith(Path.Combine("raffle-spa", "package.json"), apps[0]);
    }

    [Fact]
    public void Api_uses_the_dbcontext_directly_with_no_repository_or_mediator_layer()
    {
        var root = RepoRoot.Find();
        var apiSources = Directory.EnumerateFiles(Path.Combine(root, "src", "Raffle.Api"), "*.cs", SearchOption.AllDirectories)
            .Where(p => !p.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}"));

        foreach (var file in apiSources)
        {
            var name = Path.GetFileName(file);
            Assert.DoesNotContain("Repository", name);
            Assert.DoesNotContain("Mediator", File.ReadAllText(file));
        }

        var csproj = File.ReadAllText(Path.Combine(root, "src", "Raffle.Api", "Raffle.Api.csproj"));
        Assert.DoesNotContain("MediatR", csproj);
    }
}
