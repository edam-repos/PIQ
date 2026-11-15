namespace PIQ.Infrastructure.Configuration;

/// <summary>
/// Loads a local <c>.env</c> file into the process environment so a developer can run the API with
/// <c>dotnet run</c> and have exactly the secrets the compose group uses.
/// <para>
/// The file is git-ignored by design. Values already present in the environment win, so a shell export or a CI
/// secret always overrides the file.
/// </para>
/// </summary>
public static class DotEnvFile
{
   private const string FileName = ".env";

   /// <summary>Loads the nearest <c>.env</c> file found walking up from <paramref name="startDirectory"/>.</summary>
   /// <param name="startDirectory">Directory to start from; the current directory by default.</param>
   /// <param name="depth">How many parent directories to inspect at most.</param>
   /// <returns>The full path of the file that was loaded, or <c>null</c> when none was found.</returns>
   public static string? Load(string? startDirectory = null, int depth = 6)
   {
      var directory = new DirectoryInfo(startDirectory ?? Directory.GetCurrentDirectory());
      var visited = 0;

      while (directory is not null && visited++ <= depth)
      {
         var candidate = Path.Combine(directory.FullName, FileName);
         if (File.Exists(candidate))
         {
            Apply(File.ReadAllLines(candidate));

            return candidate;
         }

         directory = directory.Parent;
      }

      return null;
   }

   /// <summary>Applies <c>KEY=VALUE</c> lines, ignoring comments, blanks and variables that are already set.</summary>
   /// <param name="lines">File content split into lines.</param>
   /// <returns>The number of variables actually set.</returns>
   public static int Apply(IEnumerable<string> lines)
   {
      ArgumentNullException.ThrowIfNull(lines);
      var applied = 0;

      foreach (var line in lines)
      {
         var trimmed = line.Trim();
         if (trimmed.Length == 0 || trimmed[0] == '#')
         {
            continue;
         }

         var separator = trimmed.IndexOf('=');
         if (separator <= 0)
         {
            continue;
         }

         var name = trimmed[..separator].Trim();
         var value = trimmed[(separator + 1)..].Trim().Trim('"', '\'');

         if (name.Length == 0 || !string.IsNullOrEmpty(Environment.GetEnvironmentVariable(name)))
         {
            continue;
         }

         Environment.SetEnvironmentVariable(name, value);
         applied++;
      }

      return applied;
   }
}
