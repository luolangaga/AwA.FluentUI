using System;
using System.Globalization;
using global::Avalonia;
using global::Avalonia.Automation;
using global::Avalonia.Automation.Peers;
using global::Avalonia.Controls;
using global::Avalonia.Layout;
using global::Avalonia.Media;
using global::Avalonia.Styling;
using NativePath = global::Avalonia.Controls.Shapes.Path;

namespace AwA.FluentUI.Avalonia;

/// <summary>A round contact portrait with the original AwA fallback order and optional notification badge.</summary>
public sealed class PersonPicture : Control
{
    public static readonly StyledProperty<string> DisplayNameProperty =
        AvaloniaProperty.Register<PersonPicture, string>(nameof(DisplayName), "");
    public static readonly StyledProperty<string?> InitialsProperty =
        AvaloniaProperty.Register<PersonPicture, string?>(nameof(Initials));
    public static readonly StyledProperty<bool> IsGroupProperty =
        AvaloniaProperty.Register<PersonPicture, bool>(nameof(IsGroup));
    public static readonly StyledProperty<IImage?> ProfilePictureProperty =
        AvaloniaProperty.Register<PersonPicture, IImage?>(nameof(ProfilePicture));
    public static readonly StyledProperty<double> SizeProperty =
        AvaloniaProperty.Register<PersonPicture, double>(nameof(Size), 48, validate: value => value >= 0 && double.IsFinite(value));
    public static readonly StyledProperty<int> BadgeNumberProperty =
        AvaloniaProperty.Register<PersonPicture, int>(nameof(BadgeNumber));
    public static readonly StyledProperty<string?> BadgeGlyphProperty =
        AvaloniaProperty.Register<PersonPicture, string?>(nameof(BadgeGlyph));

    private static readonly FontFamily IconFont = new("Segoe Fluent Icons, Segoe MDL2 Assets");

    // Keep anonymous portraits usable on systems without Microsoft's icon font.
    private static class FallbackIcons
    {
        public static readonly Geometry Person = Geometry.Parse(
            "M8,4 A4,4 0 1 0 16,4 A4,4 0 1 0 8,4 M2,22 C2,11 22,11 22,22 Z");
        public static readonly Geometry Group = Geometry.Parse(
            "M3,5 A3,3 0 1 0 9,5 A3,3 0 1 0 3,5 M13,5 A3,3 0 1 0 19,5 A3,3 0 1 0 13,5 M0,21 C0,11 12,11 12,21 Z M13.5,21 C13.5,17 12,15 10,14 C14,10 22,13 22,21 Z");
    }

    private readonly Border _surface = new() { Name = "PART_PortraitSurface" };
    private readonly Image _image = new() { Name = "PART_ProfilePicture", Stretch = Stretch.UniformToFill };
    private readonly TextBlock _portraitText = new() { Name = "PART_InitialsOrSymbol", TextAlignment = TextAlignment.Center };
    private readonly NativePath _fallbackSymbol = new() { Name = "PART_PortraitVector", Stretch = Stretch.Uniform };
    private readonly Border _badge;
    private readonly TextBlock _badgeText = new()
    {
        Name = "PART_BadgeText", HorizontalAlignment = HorizontalAlignment.Center,
        VerticalAlignment = VerticalAlignment.Center, TextAlignment = TextAlignment.Center,
    };
    private PersonPicturePeer? _peer;

    static PersonPicture()
    {
        HorizontalAlignmentProperty.OverrideDefaultValue<PersonPicture>(HorizontalAlignment.Center);
        VerticalAlignmentProperty.OverrideDefaultValue<PersonPicture>(VerticalAlignment.Center);
        AffectsMeasure<PersonPicture>(SizeProperty, BadgeNumberProperty, BadgeGlyphProperty);
    }

    public PersonPicture()
    {
        _badge = new Border
        {
            Name = "PART_Badge", MinWidth = 20, Height = 20, Padding = new Thickness(4, 0), Child = _badgeText,
        };
        foreach (var child in new Control[] { _surface, _image, _portraitText, _fallbackSymbol, _badge })
        {
            child.IsHitTestVisible = false;
            AutomationProperties.SetAccessibilityView(child, AccessibilityView.Raw);
            LogicalChildren.Add(child);
            VisualChildren.Add(child);
        }
        AutomationProperties.SetAccessibilityView(_badgeText, AccessibilityView.Raw);
        ActualThemeVariantChanged += (_, _) => UpdateBrushes();
        ResourcesChanged += (_, _) => UpdateBrushes();
        UpdatePortrait();
        UpdateBadge();
        UpdateBrushes();
    }

    public PersonPicture(string displayName) : this() => DisplayName = displayName;

    public string DisplayName { get => GetValue(DisplayNameProperty); set => SetValue(DisplayNameProperty, value); }
    public string? Initials { get => GetValue(InitialsProperty); set => SetValue(InitialsProperty, value); }
    public bool IsGroup { get => GetValue(IsGroupProperty); set => SetValue(IsGroupProperty, value); }
    public IImage? ProfilePicture { get => GetValue(ProfilePictureProperty); set => SetValue(ProfilePictureProperty, value); }
    public double Size { get => GetValue(SizeProperty); set => SetValue(SizeProperty, value); }
    public int BadgeNumber { get => GetValue(BadgeNumberProperty); set => SetValue(BadgeNumberProperty, value); }
    public string? BadgeGlyph { get => GetValue(BadgeGlyphProperty); set => SetValue(BadgeGlyphProperty, value); }

    /// <summary>First grapheme of the first and last space-separated name parts, as in the original control.</summary>
    public static string GetInitials(string? name)
    {
        var parts = (name ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length == 0) return "";
        var first = StringInfo.GetNextTextElement(parts[0]);
        var last = parts.Length > 1 ? StringInfo.GetNextTextElement(parts[^1]) : "";
        return (first + last).ToUpperInvariant();
    }

    protected override AutomationPeer OnCreateAutomationPeer() => _peer = new PersonPicturePeer(this);

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == DisplayNameProperty || change.Property == InitialsProperty ||
            change.Property == IsGroupProperty || change.Property == ProfilePictureProperty || change.Property == SizeProperty)
            UpdatePortrait();
        if (change.Property == BadgeNumberProperty || change.Property == BadgeGlyphProperty || change.Property == SizeProperty)
            UpdateBadge();
        if (change.Property == DisplayNameProperty || change.Property == InitialsProperty || change.Property == IsGroupProperty ||
            change.Property == AutomationProperties.NameProperty)
            _peer?.UpdateName();
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var square = new Size(Size, Size);
        _surface.Measure(square);
        _image.Measure(square);
        _portraitText.Measure(square);
        _fallbackSymbol.Measure(new Size(Size / 2, Size / 2));
        _badge.Measure(Size == 0 ? default : SizeOfBadge());
        return square;
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var edge = Math.Min(Size, Math.Min(finalSize.Width, finalSize.Height));
        var x = (finalSize.Width - edge) / 2;
        var y = (finalSize.Height - edge) / 2;
        var square = new Rect(x, y, edge, edge);
        _surface.CornerRadius = new CornerRadius(edge / 2);
        _surface.Arrange(square);
        _image.Clip = new EllipseGeometry(new Rect(0, 0, edge, edge));
        _image.Arrange(square);
        _portraitText.Arrange(Center(square, _portraitText.DesiredSize));
        _fallbackSymbol.Arrange(Center(square, new Size(edge / 2, edge / 2)));

        if (_badge.IsVisible)
        {
            var width = _badge.DesiredSize.Width;
            var height = _badge.DesiredSize.Height;
            _badge.Clip = new EllipseGeometry(new Rect(0, 0, width, height));
            _badge.Arrange(new Rect(square.Right + 2 - width, square.Bottom + 2 - height, width, height));
        }
        return finalSize;
    }

    private static Size SizeOfBadge() => new(double.PositiveInfinity, 20);

    private static Rect Center(Rect area, Size size) =>
        new(area.X + (area.Width - size.Width) / 2, area.Y + (area.Height - size.Height) / 2, size.Width, size.Height);

    private void UpdatePortrait()
    {
        var initials = Initials ?? GetInitials(DisplayName);
        var photo = !IsGroup && ProfilePicture is not null;
        var symbol = IsGroup || !photo && initials.Length == 0;
        var useFont = symbol && OperatingSystem.IsWindows();
        _image.Source = photo ? ProfilePicture : null;
        _image.IsVisible = photo;
        _fallbackSymbol.IsVisible = symbol && !useFont;
        if (_fallbackSymbol.IsVisible) _fallbackSymbol.Data = IsGroup ? FallbackIcons.Group : FallbackIcons.Person;
        _portraitText.IsVisible = !photo && (!symbol || useFont);
        if (useFont) _portraitText.FontFamily = IconFont;
        else _portraitText.ClearValue(TextBlock.FontFamilyProperty);
        _portraitText.Text = useFont ? IsGroup ? "\uE716" : "\uE77B" : initials;
        _portraitText.FontSize = Math.Max(1, Size * (symbol ? .5 : .42));
        InvalidateMeasure();
    }

    private void UpdateBadge()
    {
        var numeric = BadgeNumber > 0;
        _badge.IsVisible = Size > 0 && (numeric || BadgeGlyph is not null);
        _badgeText.Text = numeric ? BadgeNumber > 99 ? "99+" : BadgeNumber.ToString(CultureInfo.CurrentCulture) : BadgeGlyph;
        if (!numeric) _badgeText.FontFamily = IconFont;
        else _badgeText.ClearValue(TextBlock.FontFamilyProperty);
        _badgeText.FontSize = numeric ? 11 : Math.Max(1, Size / 4);
    }

    private void UpdateBrushes()
    {
        _surface.Background = Brush("ControlStrongFillColorDefaultBrush", Brushes.DimGray);
        _portraitText.Foreground = _fallbackSymbol.Fill = Brushes.White;
        var dark = ActualThemeVariant == ThemeVariant.Dark || ActualThemeVariant?.InheritVariant == ThemeVariant.Dark;
        _badge.Background = Brush("AccentFillColorDefaultBrush",
            new SolidColorBrush(dark ? Color.FromRgb(76, 194, 255) : Color.FromRgb(0, 103, 192)));
        _badgeText.Foreground = Brush("TextOnAccentFillColorPrimaryBrush", dark ? Brushes.Black : Brushes.White);
    }

    private IBrush Brush(string key, IBrush fallback) =>
        this.TryFindResource(key, ActualThemeVariant, out var value) && value is IBrush brush ? brush : fallback;

    private sealed class PersonPicturePeer : ControlAutomationPeer
    {
        private readonly PersonPicture _owner;
        private string? _previousName;

        public PersonPicturePeer(PersonPicture owner) : base(owner)
        {
            _owner = owner;
            _previousName = GetNameCore();
        }

        protected override string GetClassNameCore() => nameof(PersonPicture);
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Image;
        protected override string? GetNameCore()
        {
            var supplied = base.GetNameCore();
            if (!string.IsNullOrWhiteSpace(supplied)) return supplied;
            if (!string.IsNullOrWhiteSpace(_owner.DisplayName)) return _owner.DisplayName;
            if (!string.IsNullOrWhiteSpace(_owner.Initials) && !_owner.IsGroup) return _owner.Initials;
            var chinese = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "zh";
            return _owner.IsGroup ? chinese ? "群组" : "Group" : chinese ? "头像" : "Person";
        }

        public void UpdateName()
        {
            var next = GetNameCore();
            if (next == _previousName) return;
            var previous = _previousName;
            _previousName = next;
            RaisePropertyChangedEvent(AutomationElementIdentifiers.NameProperty, previous, next);
        }
    }
}
