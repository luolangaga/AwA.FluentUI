using System.Runtime.InteropServices;

namespace AwA.FluentUI.Gallery;

internal static class TaskbarAcceptanceIdentity
{
    const string Argument = "--acceptance-taskbar=";
    const string Prefix = "AwA.FluentUI.Acceptance.";

    public static string? FromArguments(string[] args)
    {
        if (!OperatingSystem.IsWindows()) return null;
        var argument = args.FirstOrDefault(x => x.StartsWith(Argument, StringComparison.Ordinal));
        if (argument == null) return null;
        var nonce = argument[Argument.Length..];
        if (nonce.Length != 16 || !nonce.All(char.IsAsciiHexDigit))
            throw new ArgumentException("The acceptance taskbar identity must have 16 hex digits.", nameof(args));
        Marshal.ThrowExceptionForHR(SetCurrentProcessExplicitAppUserModelID(Prefix + nonce));
        return $"AwA Gallery Taskbar Test {nonce}";
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    static extern int SetCurrentProcessExplicitAppUserModelID(string appId);
}
