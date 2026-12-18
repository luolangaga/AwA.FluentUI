using System.Security.Cryptography;

namespace AwA.FluentUI.Avalonia.Gallery;

/// <summary>Allowlist and read lease for the fixed, muted acceptance input.</summary>
internal sealed class MutedPlayerAcceptance : IDisposable
{
    public const string Switch = "--accept-muted-player";
    public const string NarrowSwitch = "--accept-muted-player-narrow";
    public const string LibrarySwitch = "--accept-muted-player-library";
    public const string LibraryWindowTitle = "AwA Avalonia Muted Library Player Acceptance";
    public const string WindowTitle = "AwA Avalonia Muted Player Acceptance";
    public const string PickerSwitch = "--accept-muted-player-picker";
    public const string PickerWindowTitle = "AwA Avalonia Muted Picker Acceptance";
    public const string PickerDialogTitle = "Choose approved muted video";
    private const string ArtifactRoot = @"D:\AwA.FluentUI\artifacts";
    // Native picker acceptance's binary-identical copy of WinUI Gallery Assets/SampleMedia/ladybug.wmv.
    private const string ExpectedSha256 = "E11F335F56D6DF371F10DFDBADA6BB55BBEB80324F0800096C2F4BAE439BDDFD";
    private const int ExpectedLength = 853574;
    private readonly FileStream _readLease;

    private MutedPlayerAcceptance(string filePath, FileStream readLease, bool exercisePicker, bool narrow, bool useLibraryTransport)
    {
        FilePath = filePath;
        _readLease = readLease;
        ExercisePicker = exercisePicker;
        Narrow = narrow;
        UseLibraryTransport = useLibraryTransport;
    }

    public string FilePath { get; }
    public bool ExercisePicker { get; }
    public bool Narrow { get; }
    public bool UseLibraryTransport { get; }
    public string Title => UseLibraryTransport ? LibraryWindowTitle : ExercisePicker ? PickerWindowTitle : WindowTitle;

    public static MutedPlayerAcceptance Open(string candidate, bool exercisePicker = false, bool narrow = false, bool useLibraryTransport = false)
    {
        if (useLibraryTransport && (exercisePicker || narrow))
            throw new ArgumentException("The muted library transport acceptance is a separate fixture.");
        if (!OperatingSystem.IsWindows() || !Path.IsPathFullyQualified(candidate))
            throw new ArgumentException("A fully qualified local Windows fixture path is required.");

        var path = Path.GetFullPath(candidate);
        var relative = Path.GetRelativePath(ArtifactRoot, path);
        if (relative is "." or ".." || Path.IsPathRooted(relative) ||
            relative.StartsWith(@"..\", StringComparison.Ordinal) || relative.Contains(':') ||
            !string.Equals(Path.GetExtension(path), ".wmv", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("The fixture must be a WMV inside the approved project's artifacts directory.");

        // Reject alternate destinations; keep a shared-read-only lease through the Gallery lifetime.
        for (var directory = new FileInfo(path).Directory; directory is not null; directory = directory.Parent)
            RequireOrdinaryPath(directory.FullName);
        RequireOrdinaryPath(path);

        var lease = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        try
        {
            if (lease.Length != ExpectedLength ||
                !string.Equals(Convert.ToHexString(SHA256.HashData(lease)), ExpectedSha256, StringComparison.Ordinal))
                throw new ArgumentException("The fixture does not match the approved native acceptance clip.");
            return new MutedPlayerAcceptance(path, lease, exercisePicker, narrow, useLibraryTransport);
        }
        catch
        {
            lease.Dispose();
            throw;
        }
    }

    private static void RequireOrdinaryPath(string path)
    {
        if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
            throw new ArgumentException("The fixture path must not use symbolic links, junctions, or other reparse points.");
    }

    public void Dispose() => _readLease.Dispose();
}
