using System;
using System.Collections.Generic;
using System.Linq;

namespace AwA.FluentUI.Gallery;

/// <summary>Public API cheat sheet populated at compile time from the referenced control library.</summary>
internal static partial class GalleryApi
{
    public sealed record Member(string Name, string Type, bool? Required);

    static readonly Dictionary<string, Member[]> s_cache = new(StringComparer.Ordinal);
    public static IReadOnlyList<Member> Members(string name, int limit = 24)
    {
        if (!s_cache.TryGetValue(name, out var all)) s_cache[name] = all = Read(name);
        return limit >= all.Length ? all : [.. all.Take(limit)];
    }
    public static int MemberCount(string name) => Members(name, int.MaxValue).Count;
    public static string Usage(string name) => ReadUsage(name);

    private static partial Member[] Read(string name);
    private static partial string ReadUsage(string name);
}
