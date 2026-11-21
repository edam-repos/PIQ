using System.Diagnostics;
using System.Reflection;

// PIQ's in-process test runner (WI-0073). `dotnet test` cannot start the VSTest host in this environment: the
// testhost is denied the right to watch its parent's exit event (Win32Exception (5) at
// SetParentProcessExitCallback), so the run aborts before a single test executes. This tool replaces it: the
// built suite is loaded by reflection and every [Fact]/[Theory] is invoked in process, with the xUnit fixtures
// constructed the way xUnit would construct them.
//
// It reads the suite's own output folder, so the assembly it runs is exactly the one `dotnet build` produced:
// no rebuild, no shadow copy, no second copy of the test code. Supported entry point: tools/Run-PiqTests.ps1,
// which supplies the `.env` values the host needs and the native SQL client library.
//
// Limitations are deliberate and reported rather than hidden: MemberData/ClassData theories are skipped with a
// reason (PIQ's suites use InlineData), and a method filter is a case-insensitive substring of
// `Namespace.Class.Method` rather than xUnit's filter expression language.

if (args.Length == 0)
{
    Console.Error.WriteLine("usage: Piq.TestRunner <test-assembly.dll> [name-filter]");
    return 2;
}

var assemblyPath = Path.GetFullPath(args[0]);
var filter = args.Length > 1 && !string.IsNullOrWhiteSpace(args[1]) ? args[1] : null;

if (!File.Exists(assemblyPath))
{
    Console.Error.WriteLine($"test assembly not found: {assemblyPath}");
    return 2;
}

Directory.SetCurrentDirectory(Path.GetDirectoryName(assemblyPath)!);
var assembly = Assembly.LoadFrom(assemblyPath);

Type[] assemblyTypes;
try
{
    assemblyTypes = assembly.GetTypes();
}
catch (ReflectionTypeLoadException exception)
{
    assemblyTypes = exception.Types.Where(type => type is not null).Select(type => type!).ToArray();
    Console.WriteLine($"WARN  some types could not be loaded: {exception.LoaderExceptions.FirstOrDefault()?.Message}");
}

var passed = 0;
var failed = 0;
var skipped = 0;
var filtered = 0;
var failures = new List<string>();
var clock = new Stopwatch();
clock.Start();

foreach (var type in assemblyTypes.OrderBy(type => type.FullName, StringComparer.Ordinal))
{
    if (!type.IsClass || type.IsAbstract || type.IsGenericTypeDefinition)
    {
        continue;
    }

    var discovered = type.GetMethods(BindingFlags.Public | BindingFlags.Instance)
        .Select(method => (Method: method, Kind: KindOf(method)))
        .Where(candidate => candidate.Kind != TestKind.None)
        .OrderBy(candidate => candidate.Method.Name, StringComparer.Ordinal)
        .ToArray();

    if (discovered.Length == 0)
    {
        continue;
    }

    // A filtered run still reports how much it did not run, so a green line can never be mistaken for the whole
    // suite: the count of what the filter excluded is printed in the summary.
    var tests = discovered.Where(candidate => MatchesFilter(type, candidate.Method, filter)).ToArray();
    filtered += discovered.Length - tests.Length;

    if (tests.Length == 0)
    {
        continue;
    }

    var fixtures = CreateFixtures(type);
    var fixtureLifetime = fixtures.Values.ToArray();
    try
    {
        foreach (var (method, kind) in tests)
        {
            foreach (var (arguments, skipReason) in EnumerateCases(method, kind))
            {
                if (skipReason is not null)
                {
                    skipped++;
                    Console.WriteLine($"SKIP  {type.Name}.{method.Name}: {skipReason}");
                    continue;
                }

                var exception = Invoke(type, method, arguments, fixtures);

                if (exception is null)
                {
                    passed++;
                    continue;
                }

                failed++;
                var detail = $"{type.FullName}.{method.Name}";
                if (arguments.Length > 0)
                {
                    detail += $"({string.Join(", ", arguments.Select(Format))})";
                }

                failures.Add($"{detail}\n    {exception.GetType().Name}: {exception.Message}");
                Console.WriteLine($"FAIL  {detail}");
                Console.WriteLine($"      {exception.GetType().Name}: {exception.Message}");
                if (exception.StackTrace is { } stack)
                {
                    foreach (var line in stack.Split('\n').Take(12))
                    {
                        Console.WriteLine($"      {line.Trim()}");
                    }
                }
            }
        }
    }
    finally
    {
        foreach (var fixture in fixtureLifetime)
        {
            Dispose(fixture);
        }
    }
}

clock.Stop();
Console.WriteLine();
Console.WriteLine($"assembly   {assembly.GetName().Name}");
Console.WriteLine($"built      {File.GetLastWriteTime(assemblyPath):yyyy-MM-dd HH:mm:ss}");
if (filter is not null)
{
    Console.WriteLine($"filter     {filter} (excluded {filtered} test method(s))");
}

Console.WriteLine($"elapsed    {clock.Elapsed.TotalSeconds:0.0}s");
Console.WriteLine($"passed     {passed}");
Console.WriteLine($"failed     {failed}");
Console.WriteLine($"skipped    {skipped}");
Console.WriteLine($"total      {passed + failed + skipped}");

if (failed > 0)
{
    Console.WriteLine();
    Console.WriteLine("failures:");
    foreach (var failure in failures)
    {
        Console.WriteLine("  " + failure);
    }

    return 1;
}

return 0;

// A discovered method is one carrying [Fact] or [Theory]. Attributes are matched by full name because this tool
// has no compile-time reference to xUnit: it loads whatever the suite was built against.
TestKind KindOf(MethodInfo method)
{
    var names = method.GetCustomAttributes(inherit: false)
        .Select(attribute => attribute.GetType().FullName)
        .ToArray();

    if (names.Contains("Xunit.TheoryAttribute"))
    {
        return TestKind.Theory;
    }

    return names.Contains("Xunit.FactAttribute") ? TestKind.Fact : TestKind.None;
}

bool MatchesFilter(Type type, MethodInfo method, string? candidate) =>
    candidate is null
    || $"{type.FullName}.{method.Name}".Contains(candidate, StringComparison.OrdinalIgnoreCase);

IEnumerable<(object?[] Arguments, string? SkipReason)> EnumerateCases(MethodInfo method, TestKind kind)
{
    var attributes = method.GetCustomAttributes(inherit: false);
    var own = kind == TestKind.Theory
        ? attributes.First(attribute => attribute.GetType().FullName == "Xunit.TheoryAttribute")
        : attributes.First(attribute => attribute.GetType().FullName == "Xunit.FactAttribute");

    var skip = own.GetType().GetProperty("Skip")?.GetValue(own) as string;
    if (!string.IsNullOrWhiteSpace(skip))
    {
        yield return (Array.Empty<object?>(), skip);
        yield break;
    }

    if (kind == TestKind.Fact)
    {
        yield return (Array.Empty<object?>(), null);
        yield break;
    }

    var inline = attributes.Where(attribute => attribute.GetType().FullName == "Xunit.InlineDataAttribute").ToArray();
    var memberData = attributes.Any(attribute => attribute.GetType().FullName == "Xunit.MemberDataAttribute");
    var classData = attributes.Any(attribute => attribute.GetType().FullName == "Xunit.ClassDataAttribute");

    if (inline.Length == 0)
    {
        var reason = memberData || classData
            ? "MemberData/ClassData theories are not supported by this runner"
            : "theory has no InlineData";
        yield return (Array.Empty<object?>(), reason);
        yield break;
    }

    foreach (var attribute in inline)
    {
        var data = attribute.GetType().GetMethod("GetData", [typeof(MethodInfo)])?.Invoke(attribute, [method]);
        if (data is IEnumerable<object?[]> rows)
        {
            foreach (var row in rows)
            {
                yield return (row, null);
            }
        }
        else
        {
            Console.WriteLine($"SKIP  {method.Name}: InlineData could not be read");
        }
    }
}

// Fixtures are built once per class and shared by every test in it, which is what IClassFixture and
// ICollectionFixture promise. A fixture that cannot be constructed fails the class, not the run.
Dictionary<Type, object> CreateFixtures(Type type)
{
    var fixtures = new Dictionary<Type, object>();

    foreach (var contract in type.GetInterfaces())
    {
        if (!contract.IsGenericType)
        {
            continue;
        }

        var definition = contract.GetGenericTypeDefinition();
        if (definition.FullName is not ("Xunit.IClassFixture`1" or "Xunit.ICollectionFixture`1"))
        {
            continue;
        }

        var fixtureType = contract.GetGenericArguments()[0];
        if (fixtures.ContainsKey(fixtureType))
        {
            continue;
        }

        var fixture = Activator.CreateInstance(fixtureType)
                      ?? throw new InvalidOperationException($"could not create fixture {fixtureType}");

        InitializeAsync(fixture).GetAwaiter().GetResult();
        fixtures[fixtureType] = fixture;
    }

    return fixtures;
}

Exception? Invoke(Type type, MethodInfo method, object?[] arguments, Dictionary<Type, object> fixtures)
{
    object? instance = null;
    try
    {
        instance = CreateInstance(type, fixtures);

        var parameters = method.GetParameters();
        if (parameters.Length != arguments.Length)
        {
            // xunit fills default parameter values; mirror that for a theory row with trailing defaults.
            var padded = new object?[parameters.Length];
            Array.Copy(arguments, padded, Math.Min(arguments.Length, parameters.Length));
            for (var index = arguments.Length; index < parameters.Length; index++)
            {
                padded[index] = parameters[index].HasDefaultValue ? parameters[index].DefaultValue : null;
            }

            arguments = padded;
        }

        if (instance is not null)
        {
            InitializeAsync(instance).GetAwaiter().GetResult();
        }

        var result = method.Invoke(instance, arguments);
        AwaitResult(result);

        return null;
    }
    catch (Exception exception)
    {
        return Unwrap(exception);
    }
    finally
    {
        if (instance is not null)
        {
            Dispose(instance);
        }
    }
}

object? CreateInstance(Type type, Dictionary<Type, object> fixtures)
{
    if (type.IsAbstract || type.IsInterface)
    {
        return null;
    }

    var constructor = type.GetConstructors().OrderByDescending(candidate => candidate.GetParameters().Length).FirstOrDefault();
    if (constructor is null)
    {
        return Activator.CreateInstance(type);
    }

    var arguments = constructor.GetParameters()
        .Select(parameter =>
        {
            if (fixtures.TryGetValue(parameter.ParameterType, out var fixture))
            {
                return fixture;
            }

            if (parameter.HasDefaultValue)
            {
                return parameter.DefaultValue;
            }

            throw new InvalidOperationException(
                $"{type.FullName} needs '{parameter.ParameterType.Name}' and the runner has no fixture for it");
        })
        .ToArray();

    return constructor.Invoke(arguments);
}

Task InitializeAsync(object instance)
{
    var contract = instance.GetType().GetInterfaces()
        .FirstOrDefault(candidate => candidate.FullName == "Xunit.IAsyncLifetime");

    if (contract is null)
    {
        return Task.CompletedTask;
    }

    var method = contract.GetMethod("InitializeAsync");
    var result = method?.Invoke(instance, null) as Task;

    if (result is null)
    {
        result = instance.GetType().GetMethod("InitializeAsync")?.Invoke(instance, null) as Task;
    }

    return result ?? Task.CompletedTask;
}

void Dispose(object instance)
{
    try
    {
        var contract = instance.GetType().GetInterfaces()
            .FirstOrDefault(candidate => candidate.FullName == "Xunit.IAsyncLifetime");

        if (contract?.GetMethod("DisposeAsync") is { } disposeAsync)
        {
            AwaitResult(disposeAsync.Invoke(instance, null));
        }

        if (instance is IAsyncDisposable asynchronous)
        {
            asynchronous.DisposeAsync().AsTask().GetAwaiter().GetResult();
        }
        else if (instance is IDisposable disposable)
        {
            disposable.Dispose();
        }
    }
    catch (Exception exception)
    {
        Console.WriteLine($"WARN  disposing {instance.GetType().Name} failed: {Unwrap(exception).Message}");
    }
}

void AwaitResult(object? result)
{
    switch (result)
    {
        case null:
            return;
        case Task task:
            task.GetAwaiter().GetResult();
            return;
        case ValueTask valueTask:
            valueTask.AsTask().GetAwaiter().GetResult();
            return;
    }

    var type = result.GetType();
    if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(ValueTask<>))
    {
        var asTask = type.GetMethod("AsTask")!.Invoke(result, null) as Task;
        asTask?.GetAwaiter().GetResult();
    }
}

Exception Unwrap(Exception exception) =>
    exception is TargetInvocationException { InnerException: { } inner } ? inner : exception;

string Format(object? value) => value switch
{
    null => "null",
    string text => $"\"{text}\"",
    DateTime date => date.ToString("yyyy-MM-dd"),
    _ => value.ToString() ?? "?",
};

enum TestKind
{
    None = 0,
    Fact = 1,
    Theory = 2,
}
