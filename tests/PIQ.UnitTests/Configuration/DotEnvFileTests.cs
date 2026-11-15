using PIQ.Infrastructure.Configuration;

namespace PIQ.UnitTests.Configuration;

public sealed class DotEnvFileTests
{
    [Fact]
    public void Apply_SetsValuesAndSkipsCommentsBlankLinesAndQuotes()
    {
        var name = "PIQ_DOTENV_TEST_" + Guid.NewGuid().ToString("N");

        try
        {
            var applied = DotEnvFile.Apply(
            [
                "# a comment",
                string.Empty,
                $"{name} = \"quoted-value\"",
                "not-a-pair",
            ]);

            Assert.Equal(1, applied);
            Assert.Equal("quoted-value", Environment.GetEnvironmentVariable(name));
        }
        finally
        {
            Environment.SetEnvironmentVariable(name, null);
        }
    }

    [Fact]
    public void Apply_DoesNotOverrideAVariableThatIsAlreadySet()
    {
        var name = "PIQ_DOTENV_TEST_" + Guid.NewGuid().ToString("N");
        Environment.SetEnvironmentVariable(name, "from-shell");

        try
        {
            var applied = DotEnvFile.Apply([$"{name}=from-file"]);

            Assert.Equal(0, applied);
            Assert.Equal("from-shell", Environment.GetEnvironmentVariable(name));
        }
        finally
        {
            Environment.SetEnvironmentVariable(name, null);
        }
    }

    [Fact]
    public void Load_ReturnsNullWhenThereIsNoEnvFileUpwards()
    {
        var directory = Directory.CreateTempSubdirectory("piq-dotenv-none-");

        try
        {
            Assert.Null(DotEnvFile.Load(directory.FullName, depth: 0));
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }
}
