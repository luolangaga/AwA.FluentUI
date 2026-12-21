using System.Globalization;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using AwA.FluentUI;

var library = typeof(FluentControls).Assembly;
var exported = library.GetExportedTypes().OrderBy(t => t.FullName, StringComparer.Ordinal).ToArray();
Type[] hostTypes =
[
    typeof(AwAUI.UI.Window), typeof(AwAUI.UI.UIHost), typeof(AwAUI.Platform.WindowOptions),
    typeof(AwAUI.Platform.WindowDecorations), typeof(AwAUI.Platform.WindowResizeEdge),
];

return args switch
{
    [] => WriteConsole(Catalog(exported)),
    ["--write", var output] => WriteFile(output, Catalog(exported)),
    ["--check", var output] => Check(output, Catalog(exported)),
    ["--type", var name] => DescribeOne(name, includeInherited: false),
    ["--type", var name, "--inherited"] => DescribeOne(name, includeInherited: true),
    _ => Fail("Usage: ApiCatalog [--write PATH | --check PATH | --type NAME [--inherited]]"),
};

int DescribeOne(string name, bool includeInherited)
{
    var matches = exported.Concat(hostTypes)
        .Where(t => string.Equals(Unadorned(t.Name), name, StringComparison.Ordinal)
            || string.Equals(QualifiedName(t), name, StringComparison.Ordinal))
        .ToArray();
    if (matches.Length != 1)
        return Fail(matches.Length == 0 ? $"No catalog type named '{name}'." :
            $"Ambiguous type '{name}': {string.Join(", ", matches.Select(QualifiedName))}");
    var output = new StringBuilder();
    var current = matches[0];
    AppendType(output, current, inherited: false);
    if (includeInherited)
    {
        for (var parent = current.BaseType; parent is not null && !IsFrameworkBase(parent); parent = parent.BaseType)
            AppendType(output, parent, inherited: true);
    }
    return WriteConsole(Newlines(output));
}

string Catalog(Type[] types)
{
    var version = library.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
        .Split('+')[0] ?? library.GetName().Version?.ToString() ?? "unknown";
    var output = new StringBuilder();
    output.AppendLine("# AwA.FluentUI exported API");
    output.AppendLine();
    output.AppendLine($"Generated from the original `AwA.FluentUI` assembly, source build **{version}**.");
    output.AppendLine($"**{types.Length} exported types**. Search for the exact type heading.");
    output.AppendLine("This source inventory is not a statement of package publication or platform support.");
    output.AppendLine("Declared public members only. See the base type for inherited members; check source for semantic defaults, nullable reference annotations, and generic constraints.");
    output.AppendLine("Regenerate or validate with [catalog maintenance](catalog-maintenance.md).");
    output.AppendLine();
    foreach (var type in types) AppendType(output, type, inherited: false);
    output.AppendLine("# Upstream AwAUI window and host APIs");
    output.AppendLine();
    output.AppendLine("These selected types come from the dependency used to build the above catalog. They are not exported by AwA.FluentUI and are excluded from the count.");
    output.AppendLine();
    foreach (var type in hostTypes) AppendType(output, type, inherited: false);
    return Newlines(output);
}

static bool IsFrameworkBase(Type type) =>
    type.Assembly == typeof(object).Assembly ||
    type.Namespace is "System" || (type.Namespace?.StartsWith("System.", StringComparison.Ordinal) ?? false);
static string Newlines(StringBuilder text) => text.ToString().Replace("\r\n", "\n", StringComparison.Ordinal);
static int WriteConsole(string text) { Console.Write(text); return 0; }
static int WriteFile(string file, string text)
{
    File.WriteAllText(file, text, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
    Console.WriteLine($"Wrote {file}");
    return 0;
}
static int Check(string file, string text)
{
    if (!File.Exists(file) ||
        !string.Equals(File.ReadAllText(file).Replace("\r\n", "\n", StringComparison.Ordinal), text, StringComparison.Ordinal))
        return Fail($"API catalog is missing or stale: {file}. Regenerate it with --write.");
    Console.WriteLine($"Catalog is current: {file}");
    return 0;
}
static int Fail(string text) { Console.Error.WriteLine(text); return 1; }

static void AppendType(StringBuilder output, Type type, bool inherited)
{
    const BindingFlags flags = BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
    var members = new List<(int Section, string Signature)>();
    output.AppendLine($"## `{Display(type)}`{(inherited ? " (inherited declarations)" : "")}");
    output.AppendLine();
    var kind = type.IsEnum ? "Enum" : type.IsInterface ? "Interface"
        : typeof(MulticastDelegate).IsAssignableFrom(type) ? "Delegate"
        : type.IsValueType ? "Struct" : type.IsAbstract && type.IsSealed ? "Static class"
        : type.IsAbstract ? "Abstract class" : "Class";
    output.Append(kind);
    if (!type.IsEnum && type.BaseType is { } parent && !IsFrameworkBase(parent))
        output.Append($"; base: `{Display(parent)}`");
    output.AppendLine(".");
    output.AppendLine();

    if (type.IsEnum)
    {
        foreach (var name in Enum.GetNames(type))
        {
            var field = type.GetField(name)!;
            output.AppendLine($"- `{name} = {Literal(field.GetRawConstantValue())}`");
        }
        output.AppendLine();
        return;
    }

    if (kind == "Delegate" && type.GetMethod("Invoke", flags) is { } invoke)
    {
        output.AppendLine($"- `{Display(invoke.ReturnType)} {Unadorned(type.Name)}({Parameters(invoke)})`");
        output.AppendLine();
        return;
    }

    if (!inherited)
        members.AddRange(type.GetConstructors(flags).Select(c => (0, $"{Unadorned(type.Name)}({Parameters(c)})")));

    foreach (var field in type.GetFields(flags))
    {
        var modifier = field.IsLiteral ? "const " : (field.IsStatic ? "static " : "") + (field.IsInitOnly ? "readonly " : "");
        var value = field.IsLiteral ? $" = {Literal(field.GetRawConstantValue())}" : "";
        members.Add((1, $"{modifier}{Display(field.FieldType)} {field.Name}{value}"));
    }
    foreach (var property in type.GetProperties(flags))
    {
        var getter = property.GetGetMethod(false);
        var setter = property.GetSetMethod(false);
        var access = getter ?? setter;
        if (access is null) continue;
        var index = property.GetIndexParameters();
        var name = index.Length == 0 ? property.Name : $"this[{string.Join(", ", index.Select(Parameter))}]";
        var init = setter?.ReturnParameter.GetRequiredCustomModifiers().Contains(typeof(IsExternalInit)) == true;
        var body = (getter is not null ? " get;" : "") + (setter is not null ? (init ? " init;" : " set;") : "");
        members.Add((2, $"{(access.IsStatic ? "static " : "")}{Display(property.PropertyType)} {name} {{{body} }}"));
    }
    foreach (var @event in type.GetEvents(flags))
    {
        if (@event.GetAddMethod(false) is not { } add || @event.EventHandlerType is not { } handler) continue;
        members.Add((3, $"{(add.IsStatic ? "static " : "")}event {Display(handler)} {@event.Name}"));
    }
    foreach (var method in type.GetMethods(flags))
    {
        if (method.IsSpecialName && !method.Name.StartsWith("op_", StringComparison.Ordinal)) continue;
        var extension = method.IsDefined(typeof(ExtensionAttribute), inherit: false);
        var generic = method.IsGenericMethod ? $"<{string.Join(", ", method.GetGenericArguments().Select(t => t.Name))}>" : "";
        members.Add((4, $"{(method.IsStatic ? "static " : "")}{Display(method.ReturnType)} {method.Name}{generic}({Parameters(method, extension)})"));
    }
    foreach (var item in members.OrderBy(x => x.Section).ThenBy(x => x.Signature, StringComparer.Ordinal))
        output.AppendLine($"- `{item.Signature}`");
    if (members.Count == 0) output.AppendLine("No declared public members.");
    output.AppendLine();
}

static string Unadorned(string name) => name.Split('`')[0];
static string QualifiedName(Type type) =>
    type.IsNested && type.DeclaringType is { } parent ? $"{QualifiedName(parent)}.{Unadorned(type.Name)}"
    : string.IsNullOrEmpty(type.Namespace) ? Unadorned(type.Name) : $"{type.Namespace}.{Unadorned(type.Name)}";
static string Display(Type type)
{
    if (type.IsByRef) return "ref " + Display(type.GetElementType()!);
    if (type.IsPointer) return Display(type.GetElementType()!) + "*";
    if (type.IsArray) return Display(type.GetElementType()!) + "[" + new string(',', type.GetArrayRank() - 1) + "]";
    if (type.IsGenericParameter) return type.Name;
    if (Nullable.GetUnderlyingType(type) is { } underlying) return Display(underlying) + "?";
    var alias = Type.GetTypeCode(type) switch
    {
        TypeCode.Boolean => "bool",
        TypeCode.Byte => "byte",
        TypeCode.Char => "char",
        TypeCode.Decimal => "decimal",
        TypeCode.Double => "double",
        TypeCode.Int16 => "short",
        TypeCode.Int32 => "int",
        TypeCode.Int64 => "long",
        TypeCode.SByte => "sbyte",
        TypeCode.Single => "float",
        TypeCode.String => "string",
        TypeCode.UInt16 => "ushort",
        TypeCode.UInt32 => "uint",
        TypeCode.UInt64 => "ulong",
        _ => null,
    };
    if (!type.IsEnum && alias is not null) return alias;
    if (type == typeof(void)) return "void";
    if (type == typeof(object)) return "object";
    return QualifiedName(type) + (type.IsGenericType ? $"<{string.Join(", ", type.GetGenericArguments().Select(Display))}>" : "");
}

static string Parameters(MethodBase method, bool extension = false) =>
    string.Join(", ", method.GetParameters().Select((p, i) => (extension && i == 0 ? "this " : "") + Parameter(p)));

static string Parameter(ParameterInfo parameter)
{
    var type = parameter.ParameterType;
    var modifier = type.IsByRef ? parameter.IsOut ? "out " : parameter.IsIn ? "in " : "ref "
        : parameter.IsDefined(typeof(ParamArrayAttribute), inherit: false) ? "params " : "";
    if (type.IsByRef) type = type.GetElementType()!;
    var value = parameter.HasDefaultValue
        ? " = " + (parameter.DefaultValue is null && type.IsValueType && Nullable.GetUnderlyingType(type) is null
            ? "default" : Literal(parameter.DefaultValue))
        : "";
    return $"{modifier}{Display(type)} {parameter.Name}{value}";
}

static string Literal(object? value) => value switch
{
    null => "null",
    bool b => b ? "true" : "false",
    string s => JsonSerializer.Serialize(s),
    char c => JsonSerializer.Serialize(c.ToString()),
    Enum e => Display(e.GetType()) + "." + e.ToString(),
    IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
    _ => value.ToString() ?? "null",
};
