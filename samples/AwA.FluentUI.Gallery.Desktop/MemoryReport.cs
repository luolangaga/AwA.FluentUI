using System;
using System.Diagnostics;
using System.IO;
using System.Linq;

namespace AwA.FluentUI.Gallery;

/// <summary>
/// Writes a memory breakdown next to the executable so the "why is it 200 MB" question can be answered
/// with numbers instead of guesses: managed heap, GC generations, loaded assemblies, and the process
/// working set (which also counts native render targets and font caches).
/// </summary>
internal static class MemoryReport
{
    public static void Write(string path)
    {
        try
        {
            var lines = new List<string>();
            var process = Process.GetCurrentProcess();
            process.Refresh();
            lines.Add($"workingSet={process.WorkingSet64 / 1048576.0:0.0}MB private={process.PrivateMemorySize64 / 1048576.0:0.0}MB");
            lines.Add($"managedHeap={GC.GetTotalMemory(forceFullCollection: true) / 1048576.0:0.0}MB " +
                $"gen0={GC.CollectionCount(0)} gen1={GC.CollectionCount(1)} gen2={GC.CollectionCount(2)}");
            var info = GC.GetGCMemoryInfo();
            lines.Add($"committed={info.TotalCommittedBytes / 1048576.0:0.0}MB fragmented={info.FragmentedBytes / 1048576.0:0.0}MB " +
                $"heapSize={info.HeapSizeBytes / 1048576.0:0.0}MB");
            var assemblies = AppDomain.CurrentDomain.GetAssemblies()
                .OrderByDescending(a => a.GetName().Name is { Length: > 0 } n && n.StartsWith("AwAUI", StringComparison.Ordinal) ? 1 : 0)
                .ThenBy(a => a.GetName().Name, StringComparer.Ordinal)
                .ToArray();
            lines.Add($"assemblies={assemblies.Length}");
            foreach (var group in assemblies.GroupBy(a => a.GetName().Name?.Split('.')[0] ?? "?").OrderByDescending(g => g.Count()))
                lines.Add($"  {group.Key}={group.Count()}");
            File.WriteAllLines(path, lines);
        }
        catch (Exception ex)
        {
            try { File.WriteAllText(path, "error: " + ex); } catch { }
        }
    }
}
