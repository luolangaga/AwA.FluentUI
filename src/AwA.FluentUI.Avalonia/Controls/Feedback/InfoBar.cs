using System;
using System.ComponentModel;
using System.Windows.Input;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using ShapePath = global::Avalonia.Controls.Shapes.Path;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;

namespace AwA.FluentUI.Avalonia;

/// <summary>Severity of an inline notification.</summary>
public enum InfoBarSeverity
{
    Informational,
    Success,
    Warning,
    Error,
}

/// <summary>How an inline notification was closed.</summary>
public enum InfoBarCloseReason
{
    Programmatic,
    CloseButton,
}

public sealed class InfoBarClosingEventArgs(InfoBarCloseReason reason) : CancelEventArgs
{
    public InfoBarCloseReason Reason { get; } = reason;
}

public sealed class InfoBarClosedEventArgs(InfoBarCloseReason reason) : EventArgs
{
    public InfoBarCloseReason Reason { get; } = reason;
}

/// <summary>
/// An inline notification with optional action and supplemental content.
/// The default template uses Avalonia controls; it does not require a registered style.
/// </summary>
public class InfoBar : ContentControl
{
    public static readonly StyledProperty<string?> TitleProperty =
        AvaloniaProperty.Register<InfoBar, string?>(nameof(Title));
    public static readonly StyledProperty<string?> MessageProperty =
        AvaloniaProperty.Register<InfoBar, string?>(nameof(Message));
    public static readonly StyledProperty<InfoBarSeverity> SeverityProperty =
        AvaloniaProperty.Register<InfoBar, InfoBarSeverity>(nameof(Severity));
    public static readonly StyledProperty<bool> IsOpenProperty =
        AvaloniaProperty.Register<InfoBar, bool>(nameof(IsOpen), true, defaultBindingMode: BindingMode.TwoWay);
    public static readonly StyledProperty<bool> IsClosableProperty =
        AvaloniaProperty.Register<InfoBar, bool>(nameof(IsClosable), true);
    public static readonly StyledProperty<bool> IsIconVisibleProperty =
        AvaloniaProperty.Register<InfoBar, bool>(nameof(IsIconVisible), true);
    public static readonly StyledProperty<object?> IconSourceProperty =
        AvaloniaProperty.Register<InfoBar, object?>(nameof(IconSource));
    public static readonly StyledProperty<object?> ActionButtonProperty =
        AvaloniaProperty.Register<InfoBar, object?>(nameof(ActionButton));
    public static readonly StyledProperty<string> CloseButtonLabelProperty =
        AvaloniaProperty.Register<InfoBar, string>(nameof(CloseButtonLabel), "Close");
    public static readonly StyledProperty<ICommand?> CloseButtonCommandProperty =
        AvaloniaProperty.Register<InfoBar, ICommand?>(nameof(CloseButtonCommand));
    public static readonly StyledProperty<object?> CloseButtonCommandParameterProperty =
        AvaloniaProperty.Register<InfoBar, object?>(nameof(CloseButtonCommandParameter));

    private static readonly IControlTemplate DefaultTemplate = new FuncControlTemplate((control, scope) =>
    {
        var view = new InfoBarView((InfoBar)control);
        scope.Register("PART_LayoutRoot", view);
        scope.Register("PART_ContentPresenter", view.ContentPresenter);
        scope.Register("PART_CloseButton", view.CloseButton);
        return view;
    });

    private InfoBarView? _view;
    private InfoBarCloseReason _closeReason;
    private bool _revertingClose;

    static InfoBar()
    {
        TemplateProperty.OverrideDefaultValue<InfoBar>(DefaultTemplate);
        PaddingProperty.OverrideDefaultValue<InfoBar>(new Thickness(16, 0, 0, 0));
        BorderThicknessProperty.OverrideDefaultValue<InfoBar>(new Thickness(1));
        CornerRadiusProperty.OverrideDefaultValue<InfoBar>(new CornerRadius(4));
        FontSizeProperty.OverrideDefaultValue<InfoBar>(14);
    }

    public InfoBar() => ActualThemeVariantChanged += (_, _) => _view?.Refresh();

    public InfoBar(string title, string? message = null) : this() => (Title, Message) = (title, message);

    public string? Title { get => GetValue(TitleProperty); set => SetValue(TitleProperty, value); }
    public string? Message { get => GetValue(MessageProperty); set => SetValue(MessageProperty, value); }
    public InfoBarSeverity Severity { get => GetValue(SeverityProperty); set => SetValue(SeverityProperty, value); }
    public bool IsOpen { get => GetValue(IsOpenProperty); set => SetValue(IsOpenProperty, value); }
    public bool IsClosable { get => GetValue(IsClosableProperty); set => SetValue(IsClosableProperty, value); }
    public bool IsIconVisible { get => GetValue(IsIconVisibleProperty); set => SetValue(IsIconVisibleProperty, value); }
    /// <summary>Optional custom Avalonia content, such as an icon control or image.</summary>
    public object? IconSource { get => GetValue(IconSourceProperty); set => SetValue(IconSourceProperty, value); }
    /// <summary>Optional Avalonia action control, such as a Button or HyperlinkButton.</summary>
    public object? ActionButton { get => GetValue(ActionButtonProperty); set => SetValue(ActionButtonProperty, value); }
    /// <summary>Tooltip and accessible name for the close button.</summary>
    public string CloseButtonLabel { get => GetValue(CloseButtonLabelProperty); set => SetValue(CloseButtonLabelProperty, value); }
    public ICommand? CloseButtonCommand { get => GetValue(CloseButtonCommandProperty); set => SetValue(CloseButtonCommandProperty, value); }
    public object? CloseButtonCommandParameter
    {
        get => GetValue(CloseButtonCommandParameterProperty);
        set => SetValue(CloseButtonCommandParameterProperty, value);
    }

    public event EventHandler? CloseButtonClick;
    public event EventHandler<InfoBarClosingEventArgs>? Closing;
    public event EventHandler<InfoBarClosedEventArgs>? Closed;

    public void Open() => SetCurrentValue(IsOpenProperty, true);
    public void Close() => SetCurrentValue(IsOpenProperty, false);

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        _view = e.NameScope.Find("PART_LayoutRoot") as InfoBarView;
        _view?.Refresh();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == IsOpenProperty)
        {
            if (_revertingClose)
                return;

            if (!IsOpen)
            {
                var reason = _closeReason;
                _closeReason = InfoBarCloseReason.Programmatic;
                var args = new InfoBarClosingEventArgs(reason);
                Closing?.Invoke(this, args);

                // A handler may explicitly reopen the notification itself.
                if (args.Cancel || IsOpen)
                {
                    _revertingClose = true;
                    try { SetCurrentValue(IsOpenProperty, true); }
                    finally { _revertingClose = false; }
                    _view?.Refresh();
                    return;
                }
                _view?.Refresh();
                Closed?.Invoke(this, new InfoBarClosedEventArgs(reason));
                return;
            }
            _view?.Refresh();
            return;
        }

        if (change.Property == TitleProperty || change.Property == MessageProperty ||
            change.Property == SeverityProperty || change.Property == IsClosableProperty ||
            change.Property == IsIconVisibleProperty || change.Property == IconSourceProperty ||
            change.Property == ActionButtonProperty || change.Property == ContentProperty ||
            change.Property == ContentTemplateProperty || change.Property == HorizontalContentAlignmentProperty ||
            change.Property == VerticalContentAlignmentProperty || change.Property == CloseButtonLabelProperty ||
            change.Property == CloseButtonCommandProperty || change.Property == CloseButtonCommandParameterProperty ||
            change.Property == BackgroundProperty || change.Property == ForegroundProperty ||
            change.Property == BorderBrushProperty || change.Property == BorderThicknessProperty ||
            change.Property == CornerRadiusProperty || change.Property == PaddingProperty ||
            change.Property == FontSizeProperty)
        {
            _view?.Refresh();
        }
    }

    private void OnCloseButtonClick(object? sender, RoutedEventArgs e)
    {
        if (!IsOpen || !IsClosable)
            return;

        CloseButtonClick?.Invoke(this, EventArgs.Empty);
        if (!IsOpen)
            return;

        _closeReason = InfoBarCloseReason.CloseButton;
        try { SetCurrentValue(IsOpenProperty, false); }
        finally { _closeReason = InfoBarCloseReason.Programmatic; }
        // Do not handle Button.Click: Avalonia invokes the supplied native command.
    }

    private sealed class InfoBarView : Border
    {
        private static readonly Geometry CloseGeometry =
            Geometry.Parse("M2.75,2 L8,7.25 13.25,2 14,2.75 8.75,8 14,13.25 13.25,14 8,8.75 2.75,14 2,13.25 7.25,8 2,2.75 Z");
        private static readonly InfoPalette[] LightPalettes =
        [
            Palette("#F4F4F4", "#0078D4", "#FFFFFF"),
            Palette("#DFF6DD", "#0F7B0F", "#FFFFFF"),
            Palette("#FFF4CE", "#9D5D00", "#FFFFFF"),
            Palette("#FDE7E9", "#C42B1C", "#FFFFFF"),
        ];
        private static readonly InfoPalette[] DarkPalettes =
        [
            Palette("#272727", "#60CDFF", "#202020"),
            Palette("#393D1B", "#6CCB5F", "#202020"),
            Palette("#433519", "#FCE100", "#202020"),
            Palette("#442726", "#FF99A4", "#202020"),
        ];
        private static readonly IBrush LightBorder = Brush("#0F000000");
        private static readonly IBrush DarkBorder = Brush("#18FFFFFF");
        private static readonly IBrush LightText = Brush("#1A1A1A");
        private static readonly IBrush DarkText = Brushes.White;

        private readonly InfoBar _owner;
        private readonly TextBlock _title = new() { FontWeight = FontWeight.SemiBold, TextWrapping = TextWrapping.WrapWithOverflow };
        private readonly TextBlock _message = new() { TextWrapping = TextWrapping.WrapWithOverflow };
        private readonly ContentPresenter _action = new() { HorizontalContentAlignment = HorizontalAlignment.Left };
        private readonly ContentPresenter _customIcon = new() { HorizontalContentAlignment = HorizontalAlignment.Center, VerticalContentAlignment = VerticalAlignment.Center };
        private readonly InfoGlyph _standardIcon = new();
        private readonly Panel _iconSlot;
        private readonly BannerPanel _banner;
        private readonly StackPanel _main;
        private readonly ShapePath _closeGlyph;

        public InfoBarView(InfoBar owner)
        {
            _owner = owner;
            MinHeight = 50;

            _iconSlot = new Panel { Width = 16, Height = 16, Margin = new Thickness(0, 16, 14, 16), VerticalAlignment = VerticalAlignment.Top };
            _iconSlot.Children.Add(_standardIcon);
            _iconSlot.Children.Add(_customIcon);

            _banner = new BannerPanel(_title, _message, _action);
            ContentPresenter = new ContentPresenter { Name = "PART_ContentPresenter" };
            _main = new StackPanel { Margin = new Thickness(0, 0, 16, 0) };
            _main.Children.Add(_banner);
            _main.Children.Add(ContentPresenter);

            _closeGlyph = new ShapePath { Data = CloseGeometry, Width = 16, Height = 16, Stretch = Stretch.Fill, IsHitTestVisible = false };
            CloseButton = new Button
            {
                Name = "PART_CloseButton",
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                Width = 38,
                Height = 38,
                MinWidth = 0,
                MinHeight = 0,
                Margin = new Thickness(5),
                Padding = new Thickness(0),
                HorizontalContentAlignment = HorizontalAlignment.Center,
                VerticalContentAlignment = VerticalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Top,
                Content = _closeGlyph,
            };
            CloseButton.Click += owner.OnCloseButtonClick;

            var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto") };
            Grid.SetColumn(_main, 1);
            Grid.SetColumn(CloseButton, 2);
            grid.Children.Add(_iconSlot);
            grid.Children.Add(_main);
            grid.Children.Add(CloseButton);
            Child = grid;
        }

        public ContentPresenter ContentPresenter { get; }
        public Button CloseButton { get; }

        public void Refresh()
        {
            bool dark = _owner.ActualThemeVariant == ThemeVariant.Dark;
            var paletteIndex = Math.Clamp((int)_owner.Severity, 0, LightPalettes.Length - 1);
            var palette = (dark ? DarkPalettes : LightPalettes)[paletteIndex];
            var foreground = _owner.Foreground ?? (dark ? DarkText : LightText);

            IsVisible = _owner.IsOpen;
            Padding = _owner.Padding;
            CornerRadius = _owner.CornerRadius;
            BorderThickness = _owner.BorderThickness;
            BorderBrush = _owner.BorderBrush ?? (dark ? DarkBorder : LightBorder);
            Background = _owner.Background ?? palette.Background;

            _title.Text = _owner.Title;
            _title.IsVisible = !string.IsNullOrEmpty(_owner.Title);
            _title.Foreground = foreground;
            _title.FontSize = _owner.FontSize;
            _message.Text = _owner.Message;
            _message.IsVisible = !string.IsNullOrEmpty(_owner.Message);
            _message.Foreground = foreground;
            _message.FontSize = _owner.FontSize;
            _action.Content = _owner.ActionButton;
            _action.IsVisible = _owner.ActionButton is not null;
            _banner.IsVisible = _title.IsVisible || _message.IsVisible || _action.IsVisible;

            ContentPresenter.Content = _owner.Content;
            ContentPresenter.ContentTemplate = _owner.ContentTemplate;
            ContentPresenter.IsVisible = _owner.Content is not null;
            ContentPresenter.HorizontalContentAlignment = _owner.HorizontalContentAlignment;
            ContentPresenter.VerticalContentAlignment = _owner.VerticalContentAlignment;
            _main.VerticalAlignment = _banner.IsVisible ? VerticalAlignment.Top : VerticalAlignment.Center;

            _iconSlot.IsVisible = _owner.IsIconVisible;
            _customIcon.Content = _owner.IconSource;
            _customIcon.IsVisible = _owner.IconSource is not null;
            _standardIcon.IsVisible = !_customIcon.IsVisible;
            _standardIcon.Update(_owner.Severity, palette.IconBackground, palette.IconForeground);

            CloseButton.IsVisible = _owner.IsClosable;
            CloseButton.Command = _owner.CloseButtonCommand;
            CloseButton.CommandParameter = _owner.CloseButtonCommandParameter;
            AutomationProperties.SetName(CloseButton, _owner.CloseButtonLabel);
            ToolTip.SetTip(CloseButton, _owner.CloseButtonLabel);
            _closeGlyph.Fill = foreground;
        }

        private static InfoPalette Palette(string background, string iconBackground, string iconForeground) =>
            new(Brush(background), Brush(iconBackground), Brush(iconForeground));

        private static IBrush Brush(string value) => new SolidColorBrush(Color.Parse(value));
        private readonly record struct InfoPalette(IBrush Background, IBrush IconBackground, IBrush IconForeground);
    }

    private sealed class BannerPanel : Panel
    {
        private const double StackTop = 14;
        private const double StackBottom = 18;
        private readonly Control _action;
        private readonly Control _message;
        private bool _stack;

        public BannerPanel(Control title, Control message, Control action)
        {
            _message = message;
            _action = action;
            Children.Add(title);
            Children.Add(message);
            Children.Add(action);
        }

        protected override Size MeasureOverride(Size availableSize)
        {
            int count = 0;
            double rowWidth = 0, rowHeight = 0, stackWidth = 0, stackHeight = 0;
            foreach (var child in Children)
            {
                child.Measure(availableSize);
                if (!Participates(child)) continue;

                var size = child.DesiredSize;
                rowWidth += size.Width + (count == 0 ? 0 : RowGap(child));
                rowHeight = Math.Max(rowHeight, size.Height + RowTop(child));
                stackWidth = Math.Max(stackWidth, size.Width);
                stackHeight += size.Height + (count == 0 ? 0 : StackGap(child));
                count++;
            }

            _stack = count == 1 || rowWidth > availableSize.Width || rowHeight > 48;
            return count == 0
                ? default
                : _stack ? new Size(stackWidth, stackHeight + StackTop + StackBottom)
                         : new Size(rowWidth, rowHeight);
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            double offset = _stack ? StackTop : 0;
            int active = 0;
            int last = -1;
            for (int index = Children.Count - 1; index >= 0; index--)
            {
                if (Participates(Children[index]))
                {
                    last = index;
                    break;
                }
            }

            for (int index = 0; index <= last; index++)
            {
                var child = Children[index];
                if (!Participates(child)) continue;
                var size = child.DesiredSize;
                if (_stack)
                {
                    if (active > 0) offset += StackGap(child);
                    child.Arrange(new Rect(0, offset, Math.Min(finalSize.Width, size.Width), size.Height));
                    offset += size.Height;
                }
                else
                {
                    if (active > 0) offset += RowGap(child);
                    var width = index == last ? Math.Max(size.Width, finalSize.Width - offset) : size.Width;
                    child.Arrange(new Rect(offset, RowTop(child), width, size.Height));
                    offset += size.Width;
                }

                active++;
            }

            return finalSize;
        }

        private static bool Participates(Control child) =>
            child.IsVisible && child.DesiredSize.Width > 0 && child.DesiredSize.Height > 0;
        private double RowGap(Control child) => child == _action ? 16 : child == _message ? 12 : 0;
        private double StackGap(Control child) => child == _action ? 12 : child == _message ? 4 : 0;
        private double RowTop(Control child) => child == _action ? 8 : 14;
    }

    private sealed class InfoGlyph : Control
    {
        private static readonly Geometry Check = Geometry.Parse("M4,8 L6.8,10.6 12,5.2");
        private static readonly Geometry Cross = Geometry.Parse("M5.1,5.1 L10.9,10.9 M10.9,5.1 L5.1,10.9");
        private static readonly Geometry Triangle = Geometry.Parse("M7.15,1.85 A1,1 0 0 1 8.85,1.85 L15.6,13.4 A1,1 0 0 1 14.74,14.9 H1.26 A1,1 0 0 1 0.4,13.4 Z");

        private InfoBarSeverity _severity;
        private IBrush _background = Brushes.DodgerBlue;
        private IBrush _foreground = Brushes.White;

        public InfoGlyph() => IsHitTestVisible = false;

        public void Update(InfoBarSeverity severity, IBrush background, IBrush foreground)
        {
            if (_severity == severity && Equals(_background, background) && Equals(_foreground, foreground))
                return;

            (_severity, _background, _foreground) = (severity, background, foreground);
            InvalidateVisual();
        }

        public override void Render(DrawingContext context)
        {
            base.Render(context);
            if (_severity == InfoBarSeverity.Warning)
                context.DrawGeometry(_background, null, Triangle);
            else
                context.DrawEllipse(_background, null, new Point(8, 8), 7.5, 7.5);

            var pen = new Pen(_foreground, 1.5, lineCap: PenLineCap.Round);
            switch (_severity)
            {
                case InfoBarSeverity.Success:
                    context.DrawGeometry(null, pen, Check);
                    break;
                case InfoBarSeverity.Error:
                    context.DrawGeometry(null, pen, Cross);
                    break;
                case InfoBarSeverity.Warning:
                    context.DrawLine(pen, new Point(8, 5.2), new Point(8, 9.4));
                    context.DrawEllipse(_foreground, null, new Point(8, 11.9), .9, .9);
                    break;
                default:
                    context.DrawEllipse(_foreground, null, new Point(8, 4.8), .9, .9);
                    context.DrawLine(pen, new Point(8, 7.4), new Point(8, 11.3));
                    break;
            }
        }
    }
}

