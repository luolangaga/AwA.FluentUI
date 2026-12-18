using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace AwA.FluentUI.Gallery;

/// <summary>
/// Turns a control's public surface into a beginner friendly cheat sheet: the properties declared on the
/// type itself (the ones that make this control different from every other one), with their value types.
/// </summary>
internal static class GalleryApi
{
    static readonly Assembly Library = typeof(FluentControls).Assembly;

    public sealed record Member(string Name, string Type, bool? Required);

    [System.Diagnostics.CodeAnalysis.UnconditionalSuppressMessage("Trimming", "IL2026",
        Justification = "The API cheat sheet is a convenience: when trimming removes a type the card is simply omitted.")]
    public static Type? TypeOf(string name) => Library.GetType("AwA.FluentUI." + name, throwOnError: false);

    // Reflection is cached per control: the detail page is rebuilt on every navigation and every theme
    // change, and re-walking the metadata each time both costs CPU and keeps the type info alive.
    static readonly Dictionary<string, Member[]> s_cache = new(StringComparer.Ordinal);

    public static IReadOnlyList<Member> Members(string name, int limit = 24)
    {
        if (!s_cache.TryGetValue(name, out var all)) s_cache[name] = all = Read(name);
        return limit >= all.Length ? all : [.. all.Take(limit)];
    }

    static Member[] Read(string name)
    {
        if (TypeOf(name) is not { } type) return [];
        return [.. type
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => p.DeclaringType == type && p.CanWrite && p.GetIndexParameters().Length == 0)
            .Select(p => new Member(p.Name, Describe(p.PropertyType), null))
            .OrderBy(m => m.Name, StringComparer.Ordinal)];
    }

    public static int MemberCount(string name) => Members(name, int.MaxValue).Count;

    /// <summary>Friendlier type names than <see cref="Type.Name"/> (which prints generics awkwardly).</summary>
    static string Describe(Type type)
    {
        if (type == typeof(string)) return "string";
        if (type == typeof(bool)) return "bool";
        if (type == typeof(double)) return "double";
        if (type == typeof(int)) return "int";
        if (type == typeof(float)) return "float";
        var underlying = Nullable.GetUnderlyingType(type);
        if (underlying is not null) return Describe(underlying) + "?";
        if (type.IsEnum) return type.Name;
        if (type.IsGenericType)
        {
            var name = type.Name[..type.Name.IndexOf('`')];
            var args = string.Join(", ", type.GetGenericArguments().Select(Describe));
            return $"{name}<{args}>";
        }
        if (type.IsArray) return Describe(type.GetElementType()!) + "[]";
        if (typeof(AwAUI.UI.Node).IsAssignableFrom(type)) return "Node";
        if (typeof(Delegate).IsAssignableFrom(type)) return "事件";
        return type.Name;
    }

    /// <summary>One line that explains how a control is created, derived from its primary constructor.</summary>
    public static string Usage(string name)
    {
        if (TypeOf(name) is not { } type) return $"new {name}()";
        var ctor = type.GetConstructors()
            .Select(c => (Ctor: c, Args: c.GetParameters()))
            .Where(x => x.Args.Length > 0)
            .OrderByDescending(x => x.Args.Length)
            .FirstOrDefault();
        if (ctor.Ctor is null) return $"new {name}()";
        var args = string.Join(", ", ctor.Args.Select(p => $"{Describe(p.ParameterType)} {p.Name}"));
        return $"new {name}({args})";
    }
}
