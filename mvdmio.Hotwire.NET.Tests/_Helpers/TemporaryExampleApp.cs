using System.Diagnostics;

namespace mvdmio.Hotwire.NET.Tests._Helpers;

/// <summary>
///   A copy of an example app's project file and Tailwind folder in a temporary folder, so a test can run its Tailwind build
///   without touching the checkout. Deleted on dispose.
/// </summary>
public sealed class TemporaryExampleApp : IDisposable
{
   private const string LibraryProject = "mvdmio.Hotwire.NET/mvdmio.Hotwire.NET.csproj";

   private readonly DirectoryInfo _root = Directory.CreateTempSubdirectory("hotwire-example-");
   private readonly string _projectFile;

   public string TailwindConfigFile { get; }

   public TemporaryExampleApp(string name)
   {
      var checkout = FindCheckout();
      _projectFile = $"{name}/{name}.csproj";
      TailwindConfigFile = Path.Combine(_root.FullName, name, "Tailwind", "tailwind.config.js");

      // Restoring the example also reads the library project it references.
      string[] files = [_projectFile, LibraryProject, "Example.Hotwire.targets"];
      var tailwindFiles = Directory.EnumerateFiles(Path.Combine(checkout, name, "Tailwind"), "*", SearchOption.AllDirectories);

      foreach (var file in files.Concat(tailwindFiles.Select(path => Path.GetRelativePath(checkout, path))))
      {
         var destination = Path.Combine(_root.FullName, file);
         Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
         File.Copy(Path.Combine(checkout, file), destination);
      }
   }

   /// <summary>
   ///   Runs the build step that the Tailwind package adds after every build, and returns its exit code and output.
   /// </summary>
   public async Task<(int ExitCode, string Output)> BuildTailwindAsync()
   {
      // Without node reuse, no build process stays behind that keeps the temporary folder in use.
      string[] arguments = ["msbuild", _projectFile, "-restore", "-target:BuildTailwind", "-nodeReuse:false"];
      using var process = Process.Start(
         new ProcessStartInfo("dotnet", arguments) {
            WorkingDirectory = _root.FullName,
            RedirectStandardOutput = true,
            RedirectStandardError = true
         }
      )!;

      var output = process.StandardOutput.ReadToEndAsync();
      var error = process.StandardError.ReadToEndAsync();
      await process.WaitForExitAsync();

      return (process.ExitCode, await output + await error);
   }

   public void Dispose()
   {
      _root.Delete(recursive: true);
   }

   private static string FindCheckout()
   {
      var directory = new DirectoryInfo(AppContext.BaseDirectory);

      while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "mvdmio.Hotwire.NET.sln")))
      {
         directory = directory.Parent;
      }

      return directory?.FullName ?? throw new InvalidOperationException($"No checkout found above {AppContext.BaseDirectory}.");
   }
}
