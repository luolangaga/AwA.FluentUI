using System;
using System.ComponentModel;
using global::Avalonia;
using global::Avalonia.Automation;
using global::Avalonia.Automation.Peers;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Metadata;
using global::Avalonia.Media;
using NativeButton = global::Avalonia.Controls.Button;
using NativeHyperlinkButton = global::Avalonia.Controls.HyperlinkButton;

namespace AwA.FluentUI.Avalonia;

public sealed class HyperlinkNavigationRequestedEventArgs(Uri uri) : CancelEventArgs
{
    public Uri Uri { get; } = uri;
}

/// <summary>A retained hyperlink with native button input and app-owned HTTP(S) navigation.</summary>
/// <remarks>This control never launches a browser or shell. Supply <see cref="OnNavigate"/> to handle the destination.</remarks>
[PseudoClasses(":visited")]
public sealed class HyperlinkButton : NativeButton
{
    public static readonly StyledProperty<string?> NavigateUriProperty =
        AvaloniaProperty.Register<HyperlinkButton, string?>(nameof(NavigateUri));
    public static readonly StyledProperty<bool> UnderlineProperty =
        AvaloniaProperty.Register<HyperlinkButton, bool>(nameof(Underline), true);
    public static readonly StyledProperty<bool> IsVisitedProperty =
        NativeHyperlinkButton.IsVisitedProperty.AddOwner<HyperlinkButton>();

    static HyperlinkButton() => AutomationProperties.ControlTypeOverrideProperty
        .OverrideDefaultValue<HyperlinkButton>(AutomationControlType.Hyperlink);

    public HyperlinkButton()
    {
        Classes.Add("aw-fluent-hyperlink-button");
        UpdateUnderline();
    }

    public HyperlinkButton(object? content, string? navigateUri = null) : this() =>
        (Content, NavigateUri) = (content, navigateUri);

    public string? NavigateUri
    {
        get => GetValue(NavigateUriProperty);
        set => SetValue(NavigateUriProperty, value);
    }

    public bool Underline { get => GetValue(UnderlineProperty); set => SetValue(UnderlineProperty, value); }

    /// <summary>Indicates that the app's navigation handler was invoked successfully for this destination.</summary>
    public bool IsVisited { get => GetValue(IsVisitedProperty); set => SetValue(IsVisitedProperty, value); }

    public Action<Uri>? OnNavigate { get; set; }

    /// <summary>An optional post-click notification; cancel it to skip calling <see cref="OnNavigate"/>.</summary>
    public event EventHandler<HyperlinkNavigationRequestedEventArgs>? NavigationRequested;

    protected override Type StyleKeyOverride => typeof(NativeHyperlinkButton);

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == UnderlineProperty)
            UpdateUnderline();
        else if (change.Property == IsVisitedProperty)
            PseudoClasses.Set(":visited", change.GetNewValue<bool>());
        else if (change.Property == NavigateUriProperty && IsVisited)
            SetCurrentValue(IsVisitedProperty, false);
    }

    protected override void OnClick()
    {
        if (!IsEffectivelyEnabled)
            return;
        var destination = NavigateUri;
        base.OnClick();

        // Preserve Avalonia's ordinary Click and Command path even for unset/invalid destinations.
        if (!IsEffectivelyEnabled || !string.Equals(destination, NavigateUri, StringComparison.Ordinal)
            || !TryGetWebUri(destination, out var uri))
            return;
        var args = new HyperlinkNavigationRequestedEventArgs(uri);
        NavigationRequested?.Invoke(this, args);
        if (args.Cancel || OnNavigate is not { } navigate
            || !string.Equals(destination, NavigateUri, StringComparison.Ordinal))
            return;

        navigate(uri);
        if (string.Equals(destination, NavigateUri, StringComparison.Ordinal))
            SetCurrentValue(IsVisitedProperty, true);
    }

    private void UpdateUnderline() =>
        SetCurrentValue(TextBlock.TextDecorationsProperty, Underline ? TextDecorations.Underline : null);

    private static bool TryGetWebUri(string? input, out Uri uri)
    {
        if (Uri.TryCreate(input, UriKind.Absolute, out var candidate)
            && (candidate.Scheme == Uri.UriSchemeHttps || candidate.Scheme == Uri.UriSchemeHttp)
            && candidate.IsWellFormedOriginalString() && !string.IsNullOrEmpty(candidate.Host)
            && string.IsNullOrEmpty(candidate.UserInfo))
        {
            uri = candidate;
            return true;
        }
        uri = null!;
        return false;
    }
}
