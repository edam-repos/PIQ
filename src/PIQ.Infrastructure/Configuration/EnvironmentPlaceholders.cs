using Microsoft.Extensions.Configuration;

namespace PIQ.Infrastructure.Configuration;

/// <summary>
/// Resolves <c>${NAME}</c> placeholders in configuration values from the process environment.
/// <para>
/// Development connection strings need a password that must not live in the repository. The JSON keeps the
/// shape of the DSN and the secret arrives through the environment (<c>.env</c> for the compose group, the same
/// variables the containers use), so one file owns the value and git never sees it.
/// </para>
/// <para>
/// Two strengths are offered, because the platform distinguishes secrets it cannot run without from provider
/// credentials it can run without. A connection string is required: a missing value is a configuration defect
/// and must fail at startup. A free-tier provider key is optional: its absence is a narrowed capability, which
/// the capability router already reports (PIQ 07 §6), so the placeholder resolves to empty and the connector
/// stays unconfigured instead of the host refusing to start.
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

      lookup ??= Environment.GetEnvironmentVariable;

      if (TryExpandCore(value, lookup, out var expanded, out var missing))
      {
         return expanded;
      }

      throw new InvalidOperationException(
         missing is null
            ? $"Unterminated environment placeholder in configuration value '{value}'."
            : $"Configuration value '{value}' refers to environment variable '{missing}', which is not set.");
   }

   /// <summary>
   /// Expands placeholders, reporting rather than throwing when a variable is not set. Used for optional
   /// provider credentials: an absent key must leave the connector unconfigured, not stop the host.
   /// </summary>
   /// <param name="value">Raw configuration value.</param>
   /// <param name="expanded">The expanded value, or the input when a placeholder could not be resolved.</param>
   /// <param name="lookup">Resolves a variable name; the process environment by default.</param>
   /// <returns><c>true</c> when every placeholder resolved.</returns>
   public static bool TryExpand(string value, out string expanded, Func<string, string?>? lookup = null)
   {
      ArgumentNullException.ThrowIfNull(value);

      lookup ??= Environment.GetEnvironmentVariable;

      return TryExpandCore(value, lookup, out expanded, out _);
   }

   /// <summary>
   /// Expands placeholders in the named keys and registers the results as the highest-precedence
   /// configuration source. Keys without a placeholder are left untouched.
   /// </summary>
   /// <param name="configuration">Configuration being built.</param>
   /// <param name="keys">Keys whose values may contain placeholders.</param>
   /// <param name="lookup">Resolves a variable name; the process environment by default.</param>
   /// <returns>The number of keys whose value was rewritten.</returns>
   /// <exception cref="InvalidOperationException">A placeholder names a variable that is not set.</exception>
   public static int ApplyTo(IConfigurationBuilder configuration, IEnumerable<string> keys, Func<string, string?>? lookup = null)
   {
      ArgumentNullException.ThrowIfNull(configuration);
      ArgumentNullException.ThrowIfNull(keys);

      lookup ??= Environment.GetEnvironmentVariable;
      var existing = configuration.Build();
      var expansions = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);

      foreach (var key in keys)
      {
         if (RawValue(existing, key) is not { } raw)
         {
            continue;
         }

         expansions[key] = Expand(raw, lookup);
      }

      return Register(configuration, expansions);
   }

   /// <summary>
   /// Expands placeholders in the named keys, treating an unset variable as an empty value. Keys whose value
   /// carries no placeholder are left untouched.
   /// </summary>
   /// <param name="configuration">Configuration being built.</param>
   /// <param name="keys">Keys whose values may contain placeholders.</param>
   /// <param name="lookup">Resolves a variable name; the process environment by default.</param>
   /// <returns>The number of keys whose value was rewritten.</returns>
   public static int ApplyOptionalTo(
      IConfigurationBuilder configuration,
      IEnumerable<string> keys,
      Func<string, string?>? lookup = null)
   {
      ArgumentNullException.ThrowIfNull(configuration);
      ArgumentNullException.ThrowIfNull(keys);

      lookup ??= Environment.GetEnvironmentVariable;
      var existing = configuration.Build();
      var expansions = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);

      foreach (var key in keys)
      {
         if (RawValue(existing, key) is not { } raw)
         {
            continue;
         }

         expansions[key] = TryExpand(raw, out var expanded, lookup) ? expanded : string.Empty;
      }

      return Register(configuration, expansions);
   }

   private static string? RawValue(IConfiguration configuration, string key)
   {
      var raw = configuration[key];

      return string.IsNullOrEmpty(raw) || raw.IndexOf(Prefix, StringComparison.Ordinal) < 0 ? null : raw;
   }

   private static int Register(IConfigurationBuilder configuration, Dictionary<string, string?> expansions)
   {
      if (expansions.Count == 0)
      {
         return 0;
      }

      configuration.AddInMemoryCollection(expansions);

      return expansions.Count;
   }

   private static bool TryExpandCore(
      string value,
      Func<string, string?> lookup,
      out string expanded,
      out string? missingVariable)
   {
      expanded = value;
      missingVariable = null;

      while (expanded.IndexOf(Prefix, StringComparison.Ordinal) is var start && start >= 0)
      {
         var end = expanded.IndexOf(Suffix, start);
         if (end < 0)
         {
            // An unterminated placeholder is a configuration defect, not something to pass through silently.
            expanded = value;
            return false;
         }

         var name = expanded[(start + Prefix.Length)..end];
         var replacement = lookup(name);

         if (string.IsNullOrEmpty(replacement))
         {
            expanded = value;
            missingVariable = name;
            return false;
         }

         expanded = expanded[..start] + replacement + expanded[(end + 1)..];
      }

      return true;
   }
}
