using Microsoft.Extensions.Configuration;

namespace PIQ.Infrastructure.Configuration;

/// <summary>
/// Resolves <c>${NAME}</c> placeholders in configuration values from the process environment.
/// <para>
/// Development connection strings need a password that must not live in the repository. The JSON keeps the
/// shape of the DSN and the secret arrives through the environment (<c>.env</c> for the compose group, the same
/// variables the containers use), so one file owns the value and git never sees it.
/// </para>
/// </summary>
public static class EnvironmentPlaceholders
{
   private const string Prefix = "${";
   private const char Suffix = '}';

   /// <summary>Expands every <c>${NAME}</c> occurrence in <paramref name="value"/>.</summary>
   /// <param name="value">Raw configuration value.</param>
   /// <param name="lookup">Resolves a variable name; the process environment by default.</param>
   /// <returns>The expanded value, or the input when it holds no placeholder.</returns>
   /// <exception cref="InvalidOperationException">A placeholder names a variable that is not set.</exception>
   public static string Expand(string value, Func<string, string?>? lookup = null)
   {
      ArgumentNullException.ThrowIfNull(value);

      if (value.IndexOf(Prefix, StringComparison.Ordinal) < 0)
      {
         return value;
      }

      lookup ??= Environment.GetEnvironmentVariable;
      var expanded = value;

      while (expanded.IndexOf(Prefix, StringComparison.Ordinal) is var start && start >= 0)
      {
         var end = expanded.IndexOf(Suffix, start);
         if (end < 0)
         {
            // An unterminated placeholder is a configuration defect, not something to pass through silently.
            throw new InvalidOperationException(
               $"Unterminated environment placeholder in configuration value '{value}'.");
         }

         var name = expanded[(start + Prefix.Length)..end];
         var replacement = lookup(name);
         if (string.IsNullOrEmpty(replacement))
         {
            throw new InvalidOperationException(
               $"Configuration value '{value}' refers to environment variable '{name}', which is not set.");
         }

         expanded = expanded[..start] + replacement + expanded[(end + 1)..];
      }

      return expanded;
   }

   /// <summary>
   /// Expands placeholders in the named keys and registers the results as the highest-precedence
   /// configuration source. Keys without a placeholder are left untouched.
   /// </summary>
   /// <param name="configuration">Configuration being built.</param>
   /// <param name="keys">Keys whose values may contain placeholders.</param>
   /// <param name="lookup">Resolves a variable name; the process environment by default.</param>
   /// <returns>The number of keys whose value was rewritten.</returns>
   public static int ApplyTo(IConfigurationBuilder configuration, IEnumerable<string> keys, Func<string, string?>? lookup = null)
   {
      ArgumentNullException.ThrowIfNull(configuration);
      ArgumentNullException.ThrowIfNull(keys);

      lookup ??= Environment.GetEnvironmentVariable;
      var existing = configuration.Build();
      var expansions = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
      var applied = 0;

      foreach (var key in keys)
      {
         var raw = existing[key];
         if (string.IsNullOrEmpty(raw) || raw.IndexOf(Prefix, StringComparison.Ordinal) < 0)
         {
            continue;
         }

         expansions[key] = Expand(raw, lookup);
         applied++;
      }

      if (expansions.Count > 0)
      {
         configuration.AddInMemoryCollection(expansions);
      }

      return applied;
   }
}
