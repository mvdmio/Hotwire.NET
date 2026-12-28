using FluentAssertions;
using mvdmio.Hotwire.NET.Tests._Helpers;
using Xunit;

namespace mvdmio.Hotwire.NET.Tests.Examples;

public sealed class TailwindConfigTests
{
   // The bug: on Linux, every build replaced the committed config of both examples with the Tailwind package's default.
   // Only a case-sensitive file system shows it, so on Windows this test cannot fail for that reason.
   [Theory]
   [InlineData("Example.ASP.NetCore.MVC")]
   [InlineData("Example.ASP.NetCore.RazorPages")]
   public async Task Build_ShouldLeaveTheConfigOfTheExampleAsItIs(string example)
   {
      using var app = new TemporaryExampleApp(example);

      // A line the package's default never has: the checkout may already hold that default from an earlier build.
      await File.AppendAllTextAsync(app.TailwindConfigFile, "// Only in this example\n");
      var configBeforeBuild = await File.ReadAllLinesAsync(app.TailwindConfigFile);

      var (exitCode, output) = await app.BuildTailwindAsync();

      exitCode.Should().Be(0, "the build should succeed, but it printed {0}", output);
      (await File.ReadAllLinesAsync(app.TailwindConfigFile)).Should().Equal(configBeforeBuild);
   }
}
