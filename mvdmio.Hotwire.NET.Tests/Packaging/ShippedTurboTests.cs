using System.Text.Json;
using FluentAssertions;
using Xunit;

namespace mvdmio.Hotwire.NET.Tests.Packaging;

public sealed class ShippedTurboTests
{
   private static readonly string _folder = Path.Combine(AppContext.BaseDirectory, "Packaging");

   // Older versions let a late Turbo Frame response put back the cookies of a session that has ended: GHSA-qppm-g56g-fpvp.
   [Fact]
   public void ShippedTurbo_ShouldBeAtLeastTheVersionThatFixesStaleCookies()
   {
      ReadShippedVersion().Should().BeGreaterThanOrEqualTo(new Version(8, 0, 21));
   }

   // Security alerts read the lock file, while the package ships the committed turbo.js. Dependabot updates only the first.
   [Fact]
   public void ShippedTurbo_ShouldBeTheVersionInTheLockFile()
   {
      using var lockFile = JsonDocument.Parse(File.ReadAllText(Path.Combine(_folder, "package-lock.json")));
      var lockedVersion = lockFile.RootElement
         .GetProperty("packages")
         .GetProperty("node_modules/@hotwired/turbo")
         .GetProperty("version")
         .GetString();

      ReadShippedVersion().Should().Be(Version.Parse(lockedVersion!));
   }

   private static Version ReadShippedVersion()
   {
      var banner = File.ReadLines(Path.Combine(_folder, "turbo.js")).First(line => line.StartsWith("Turbo "));

      return Version.Parse(banner["Turbo ".Length..]);
   }
}
