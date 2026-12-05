using System.Text.RegularExpressions;

namespace TSQR.Learning.Tests;

public sealed class DockerfileTests
{
    private const string NonRootUserLine = "USER $APP_UID";
    private const string EntrypointKeyword = "ENTRYPOINT ";

    private static readonly Regex RuntimeFromLine = new(@"^\s*FROM\s+\S+\s+AS\s+runtime\s*$", RegexOptions.IgnoreCase);
    private static readonly Regex UserInstructionLine = new(@"^\s*USER\s", RegexOptions.IgnoreCase);

    [Fact]
    public void RuntimeStage_SetsNonRootUser_BeforeEntrypoint()
    {
        var lines = ReadDockerfileLines();
        var runtimeStart = FindRuntimeStart(lines);

        var userIndex = IndexOf(lines, runtimeStart, line => line.Trim() == NonRootUserLine);
        Assert.True(userIndex >= 0, $"The runtime stage has no line \"{NonRootUserLine}\".");

        var copyIndex = IndexOf(lines, runtimeStart, line => line.TrimStart().StartsWith("COPY --from=build", StringComparison.Ordinal));
        Assert.True(copyIndex >= 0, "The runtime stage has no \"COPY --from=build\" line.");
        Assert.True(userIndex > copyIndex, $"\"{NonRootUserLine}\" must come after the \"COPY --from=build\" line.");

        var aptIndex = IndexOf(lines, runtimeStart, line => line.Contains("apt-get", StringComparison.Ordinal));
        Assert.True(aptIndex >= 0, "The runtime stage has no \"apt-get\" line.");
        Assert.True(userIndex > aptIndex, $"\"{NonRootUserLine}\" must come after the \"apt-get\" line.");

        var nextInstruction = lines
            .Skip(userIndex + 1)
            .Select(line => line.Trim())
            .FirstOrDefault(line => line.Length > 0 && !line.StartsWith('#'));
        Assert.NotNull(nextInstruction);
        Assert.StartsWith(EntrypointKeyword, nextInstruction, StringComparison.Ordinal);
    }

    [Fact]
    public void BuildStage_HasNoUserInstruction()
    {
        var lines = ReadDockerfileLines();
        var runtimeStart = FindRuntimeStart(lines);

        var buildStage = lines.Take(runtimeStart);
        Assert.DoesNotContain(buildStage, line => UserInstructionLine.IsMatch(line));
    }

    private static string[] ReadDockerfileLines() =>
        File.ReadAllLines(Path.Combine(FindRepositoryRoot(), "Dockerfile"));

    private static int FindRuntimeStart(string[] lines)
    {
        var index = Array.FindLastIndex(lines, line => RuntimeFromLine.IsMatch(line));
        Assert.True(index >= 0, "The Dockerfile has no \"FROM ... AS runtime\" line.");
        return index;
    }

    private static int IndexOf(string[] lines, int start, Func<string, bool> predicate)
    {
        for (var index = start; index < lines.Length; index++)
        {
            if (predicate(lines[index]))
            {
                return index;
            }
        }

        return -1;
    }

    private static string FindRepositoryRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "Dockerfile"))
                && File.Exists(Path.Combine(directory.FullName, "TSQR.Learning.sln")))
            {
                return directory.FullName;
            }
        }

        throw new DirectoryNotFoundException("No folder above the test output holds both Dockerfile and TSQR.Learning.sln.");
    }
}
