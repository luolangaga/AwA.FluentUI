namespace AwA.FluentUI.QuickStart;

internal static class QuickStartSource
{
    public const string RunCommand = "dotnet run --project samples/AwA.FluentUI.QuickStart -c Release";
    static readonly Lazy<string> CardSource = new(() => Read("NotificationPreferences.cs"));
    static readonly Lazy<string> CardMarkupSource = new(() => Read("NotificationPreferences.awaui"));
    static readonly Lazy<string> HostSource = new(() => Read("Program.cs"));

    public static string Card => CardSource.Value;
    public static string CardMarkup => CardMarkupSource.Value;
    public static string Host => HostSource.Value;

    static string Read(string name)
    {
        using var stream = typeof(QuickStartSource).Assembly.GetManifestResourceStream("QuickStart/" + name)
            ?? throw new InvalidOperationException("Quick Start source not embedded: " + name);
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd().TrimEnd();
    }
}
