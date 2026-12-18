using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using global::Avalonia;
using global::Avalonia.Automation;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Controls.Documents;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Input;
using global::Avalonia.Interactivity;
using global::Avalonia.Layout;
using global::Avalonia.Media;
using global::Avalonia.Styling;
using global::Avalonia.Threading;

namespace AwA.FluentUI.Avalonia;

public enum ContentDialogResult { None, Primary, Secondary }
public enum ContentDialogButton { None, Primary, Secondary, Close }

public sealed class ContentDialogClosingEventArgs(ContentDialogResult result) : CancelEventArgs
{
    public ContentDialogResult Result { get; } = result;
}

/// <summary>A reusable native owner-modal dialog with the AwA scrim, content plate, and action strip.</summary>
public sealed class ContentDialog
{
    private Window? _window;
    private Func<ContentDialogResult, bool, bool>? _requestClose;

    public string? Title { get; set; }
    public IDataTemplate? TitleTemplate { get; set; }
    public object? Content { get; set; }
    public IDataTemplate? ContentTemplate { get; set; }
    public string? PrimaryButtonText { get; set; }
    public string? SecondaryButtonText { get; set; }
    public string? CloseButtonText { get; set; }
    public ContentDialogButton DefaultButton { get; set; }
    public bool IsPrimaryButtonEnabled { get; set; } = true;
    public bool IsSecondaryButtonEnabled { get; set; } = true;
    public bool IsLightDismissEnabled { get; set; }
    public bool FullSizeDesired { get; set; }
    /// <summary>NaN sizes to content between 320 and 548 DIP. Explicit widths are clamped to the owner viewport.</summary>
    public double Width { get; set; } = double.NaN;
    public bool IsOpen => _window?.IsVisible == true;

    public ICommand? PrimaryButtonCommand { get; set; }
    public ICommand? SecondaryButtonCommand { get; set; }
    public ICommand? CloseButtonCommand { get; set; }
    public object? PrimaryButtonCommandParameter { get; set; }
    public object? SecondaryButtonCommandParameter { get; set; }
    public object? CloseButtonCommandParameter { get; set; }

    public event EventHandler? Opened;
    public event EventHandler<ContentDialogClosingEventArgs>? Closing;
    public event EventHandler<ContentDialogResult>? Closed;
    public event EventHandler<CancelEventArgs>? PrimaryButtonClick;
    public event EventHandler<CancelEventArgs>? SecondaryButtonClick;
    public event EventHandler<CancelEventArgs>? CloseButtonClick;

    /// <summary>
    /// Uses Avalonia's platform modal window and scopes the frameless presentation to the owner's
    /// client area. Dismissal returns None. Token cancellation closes the modal and cancels the task.
    /// </summary>
    public async Task<ContentDialogResult> ShowDialogAsync(Window owner, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(owner);
        Dispatcher.UIThread.VerifyAccess();
        cancellationToken.ThrowIfCancellationRequested();
        if (!owner.IsVisible)
            throw new InvalidOperationException("The dialog owner must be a visible window.");
        if (_window is not null)
            throw new InvalidOperationException("This dialog is already open.");
        if (!double.IsNaN(Width) && (!double.IsFinite(Width) || Width <= 0))
            throw new InvalidOperationException("Dialog width must be positive or NaN for automatic sizing.");
        if (Content is Control { Parent: not null })
            throw new InvalidOperationException("Dialog content must not already belong to another control.");

        var previousFocus = owner.FocusManager?.GetFocusedElement();
        var window = new Window
        {
            Title = Title ?? string.Empty,
            WindowDecorations = WindowDecorations.None,
            TransparencyLevelHint = [WindowTransparencyLevel.Transparent],
            Background = Brushes.Transparent,
            CanResize = false,
            CanMaximize = false,
            CanMinimize = false,
            ShowInTaskbar = false,
            SizeToContent = SizeToContent.Manual,
            WindowStartupLocation = WindowStartupLocation.Manual,
            DataContext = owner.DataContext,
            RequestedThemeVariant = owner.ActualThemeVariant,
        };

        var closed = false;
        var canceled = false;
        var closingHandlerRunning = false;
        var forceClose = false;
        ContentDialogResult? requested = null;
        ContentDialogResult result = ContentDialogResult.None;

        var host = BuildContentHost();
        var palette = owner.ActualThemeVariant == ThemeVariant.Dark ? DialogPalette.Dark : DialogPalette.Light;
        var actions = new List<Button>(3);
        Button? defaultAction = null;
        AddAction(ContentDialogButton.Primary, PrimaryButtonText, IsPrimaryButtonEnabled, ContentDialogResult.Primary,
            PrimaryButtonCommand, PrimaryButtonCommandParameter);
        AddAction(ContentDialogButton.Secondary, SecondaryButtonText, IsSecondaryButtonEnabled, ContentDialogResult.Secondary,
            SecondaryButtonCommand, SecondaryButtonCommandParameter);
        AddAction(ContentDialogButton.Close, CloseButtonText, true, ContentDialogResult.None,
            CloseButtonCommand, CloseButtonCommandParameter);
        var plate = BuildPlate(host, actions, palette);
        var viewport = new DialogViewport(plate, Width, FullSizeDesired)
        {
            Name = "PART_AwAContentDialogViewport",
            Background = DialogPalette.Scrim,
        };
        KeyboardNavigation.SetTabNavigation(viewport, KeyboardNavigationMode.Cycle);
        window.Content = viewport;

        window.Closing += (_, e) =>
        {
            var candidate = requested ?? ContentDialogResult.None;
            if (!forceClose)
            {
                if (closingHandlerRunning)
                {
                    e.Cancel = true;
                    return;
                }
                closingHandlerRunning = true;
                var args = new ContentDialogClosingEventArgs(candidate);
                try { Closing?.Invoke(this, args); }
                finally { closingHandlerRunning = false; }
                if (args.Cancel)
                {
                    e.Cancel = true;
                    return;
                }
            }
            result = candidate;
        };
        window.Closed += (_, _) => closed = true;
        window.Opened += (_, _) =>
        {
            PositionOnOwner();
            Dispatcher.UIThread.Post(() =>
            {
                if (!closed && ReferenceEquals(_window, window) && defaultAction is { IsEffectivelyEnabled: true })
                    defaultAction.Focus();
            }, DispatcherPriority.Loaded);
            Opened?.Invoke(this, EventArgs.Empty);
        };
        viewport.PointerPressed += (_, e) =>
        {
            var point = e.GetCurrentPoint(plate);
            if (IsLightDismissEnabled && point.Properties.IsLeftButtonPressed &&
                !new Rect(plate.Bounds.Size).Contains(point.Position))
            {
                e.Handled = true;
                RequestClose(ContentDialogResult.None, ignoreVeto: false);
            }
        };
        if (string.IsNullOrWhiteSpace(CloseButtonText))
        {
            window.KeyDown += (_, e) =>
            {
                if (!e.Handled && e.Key == Key.Escape)
                {
                    e.Handled = true;
                    RequestClose(ContentDialogResult.None, ignoreVeto: false);
                }
            };
        }

        PositionOnOwner();
        owner.PositionChanged += OwnerMoved;
        owner.PropertyChanged += OnOwnerPropertyChanged;
        _window = window;
        _requestClose = RequestClose;
        try
        {
            var show = window.ShowDialog<ContentDialogResult?>(owner);
            using var registration = cancellationToken.Register(() =>
                Dispatcher.UIThread.Post(() =>
                {
                    if (closed || !ReferenceEquals(_window, window))
                        return;
                    canceled = true;
                    RequestClose(ContentDialogResult.None, ignoreVeto: true);
                }));
            await show;
        }
        finally
        {
            owner.PositionChanged -= OwnerMoved;
            owner.PropertyChanged -= OnOwnerPropertyChanged;
            _requestClose = null;
            _window = null;
            host.Content = null;
            window.Content = null;
            if (owner.IsVisible && previousFocus is Control previous && TopLevel.GetTopLevel(previous) == owner)
                previous.Focus();
        }

        Closed?.Invoke(this, result);
        if (canceled)
            cancellationToken.ThrowIfCancellationRequested();
        return result;

        bool RequestClose(ContentDialogResult requestedResult, bool ignoreVeto)
        {
            if (closed || closingHandlerRunning || !ReferenceEquals(_window, window) || !window.IsVisible)
                return false;
            requested = requestedResult;
            forceClose = ignoreVeto;
            try { window.Close(); }
            finally { requested = null; forceClose = false; }
            return closed;
        }

        void PositionOnOwner()
        {
            if (closed || !owner.IsVisible)
                return;
            var extent = owner.ClientSize;
            var w = extent.Width > 0 ? extent.Width : Math.Max(1, owner.Bounds.Width);
            var h = extent.Height > 0 ? extent.Height : Math.Max(1, owner.Bounds.Height);
            var origin = owner.PointToScreen(default);
            if (window.Position != origin)
                window.Position = origin;
            if (window.Width != w)
                window.Width = w;
            if (window.Height != h)
                window.Height = h;
        }

        void OwnerMoved(object? sender, PixelPointEventArgs e) => PositionOnOwner();
        void OnOwnerPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
        {
            if (e.Property == TopLevel.ClientSizeProperty || e.Property == Visual.BoundsProperty)
                PositionOnOwner();
        }

        void AddAction(ContentDialogButton kind, string? text, bool enabled, ContentDialogResult route,
            ICommand? command, object? parameter)
        {
            if (string.IsNullOrWhiteSpace(text))
                return;
            var isDefault = kind == DefaultButton;
            var action = new Button
            {
                Name = $"PART_{kind}Button",
                Content = new TextBlock
                {
                    Text = text,
                    TextAlignment = TextAlignment.Center,
                    TextTrimming = TextTrimming.CharacterEllipsis,
                    TextWrapping = TextWrapping.NoWrap,
                },
                ClipToBounds = true,
                MinWidth = 0, MinHeight = 32,
                HorizontalAlignment = HorizontalAlignment.Stretch,
                HorizontalContentAlignment = HorizontalAlignment.Center,
                IsEnabled = enabled,
                IsAccent = isDefault,
                IsDefault = isDefault,
                IsCancel = kind == ContentDialogButton.Close,
                Command = command,
                CommandParameter = parameter,
            };
            AutomationProperties.SetName(action, text);
            if (isDefault)
                defaultAction = action;
            action.Click += (_, e) =>
            {
                var args = new CancelEventArgs();
                var handler = kind switch
                {
                    ContentDialogButton.Primary => PrimaryButtonClick,
                    ContentDialogButton.Secondary => SecondaryButtonClick,
                    _ => CloseButtonClick,
                };
                handler?.Invoke(this, args);
                if (args.Cancel || !RequestClose(route, ignoreVeto: false))
                    e.Handled = true;
            };
            actions.Add(action);
        }
    }

    private ContentControl BuildContentHost() => new()
    {
        Name = "PART_AwAContentDialogContent",
        HorizontalContentAlignment = HorizontalAlignment.Stretch,
        FontSize = 14,
        ContentTemplate = ContentTemplate,
        Content = Content is string text && ContentTemplate is null
            ? new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, FontSize = 14, LineHeight = 19 }
            : Content,
    };

    private Border BuildPlate(ContentControl content, List<Button> actions, DialogPalette palette)
    {
        var bodyStack = new StackPanel();
        if (!string.IsNullOrEmpty(Title))
        {
            bodyStack.Children.Add(new ContentControl
            {
                Name = "PART_AwAContentDialogTitle",
                FontSize = 20,
                FontWeight = FontWeight.SemiBold,
                Margin = new Thickness(0, 0, 0, 12),
                ContentTemplate = TitleTemplate,
                Content = TitleTemplate is null
                    ? new TextBlock { Text = Title, FontSize = 20, LineHeight = 27, FontWeight = FontWeight.SemiBold, TextWrapping = TextWrapping.Wrap }
                    : Title,
            });
        }
        bodyStack.Children.Add(content);

        var scroll = new ScrollViewer
        {
            Name = "PART_AwAContentDialogScroller",
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Background = Brushes.Transparent,
            Content = new Border { Padding = new Thickness(24), Child = bodyStack },
        };
        var body = new Border
        {
            Name = "PART_AwAContentDialogBody",
            Background = palette.Top,
            CornerRadius = actions.Count > 0 ? new CornerRadius(7, 7, 0, 0) : new CornerRadius(7),
            Child = scroll,
        };
        var rows = new Grid { RowDefinitions = new RowDefinitions("*,Auto"), Children = { body } };
        TextElement.SetForeground(rows, palette.Text);
        if (actions.Count > 0)
        {
            var buttons = new EqualActionStrip
            {
                Name = "PART_AwAContentDialogActions",
                ColumnSpacing = 8,
            };
            foreach (var action in actions)
                buttons.Children.Add(action);

            var footer = new Border
            {
                Name = "PART_AwAContentDialogFooter",
                BorderThickness = new Thickness(0, 1, 0, 0),
                BorderBrush = palette.Separator,
                CornerRadius = new CornerRadius(0, 0, 7, 7),
                Background = palette.Bottom,
                Padding = new Thickness(24),
                Child = buttons,
            };
            Grid.SetRow(footer, 1);
            rows.Children.Add(footer);
        }

        return new Border
        {
            Name = "PART_AwAContentDialogPlate",
            CornerRadius = new CornerRadius(8),
            BorderThickness = new Thickness(1),
            BorderBrush = palette.SurfaceStroke,
            Background = palette.Bottom,
            BoxShadow = DialogPalette.Shadow,
            Child = rows,
        };
    }

    /// <summary>Dismisses the open dialog with an optional result. Call on the UI thread.</summary>
    public void Hide(ContentDialogResult result = ContentDialogResult.None)
    {
        Dispatcher.UIThread.VerifyAccess();
        _requestClose?.Invoke(result, false);
    }

    /// <summary>AwA action slots ignore label length in arrange, including long/localized labels.</summary>
    private sealed class EqualActionStrip : Grid
    {
        protected override Size MeasureOverride(Size available)
        {
            var count = Children.Count;
            if (count == 0)
                return default;

            var slots = Math.Max(2, count);
            var gaps = (slots - 1) * ColumnSpacing;
            var maxWidth = Math.Max(0, available.Width - gaps) / slots;
            var width = 0d;
            var height = 0d;
            foreach (var action in Children)
            {
                action.Measure(new Size(maxWidth, available.Height));
                width += action.DesiredSize.Width;
                height = Math.Max(height, action.DesiredSize.Height);
            }

            // A long label still contributes its own natural size, not a minimum
            // applied to all visible slots. Layout may trim individual labels.
            return new Size(Math.Min(available.Width, (count == 1 ? 2 * width : width) + gaps), height);
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            var count = Children.Count;
            if (count == 0)
                return finalSize;
            var slots = Math.Max(2, count);
            var gap = Math.Min(ColumnSpacing, finalSize.Width / (slots - 1));
            var width = Math.Max(0, finalSize.Width - (slots - 1) * gap) / slots;
            // Equal whole-device-pixel widths stop independent layout rounding
            // from assigning different widths to nominally equal actions.
            var scale = TopLevel.GetTopLevel(this)?.RenderScaling ?? 1;
            if (scale > 0)
                width = Math.Floor(width * scale + 0.000001) / scale;
            var left = count == 1 ? finalSize.Width - width :
                (finalSize.Width - width * count - gap * (count - 1)) / 2;
            foreach (var action in Children)
            {
                action.Arrange(new Rect(left, 0, width, finalSize.Height));
                left += width + gap;
            }
            return finalSize;
        }
    }

    private sealed class DialogViewport : Panel
    {
        private const double EdgeInset = 16;
        private readonly Border _plate;
        private readonly double _width;
        private readonly bool _fullHeight;

        public DialogViewport(Border plate, double width, bool fullHeight)
        {
            (_plate, _width, _fullHeight) = (plate, width, fullHeight);
            Children.Add(plate);
        }

        protected override Size MeasureOverride(Size available)
        {
            var viewportWidth = double.IsFinite(available.Width) ? available.Width : 580;
            var viewportHeight = double.IsFinite(available.Height) ? available.Height : 788;
            var edgeWidth = Math.Max(1, viewportWidth - 2 * EdgeInset);
            var fullHeight = Math.Min(756, Math.Max(1, viewportHeight - 2 * EdgeInset));
            var autoWidth = double.IsNaN(_width);
            var maxWidth = autoWidth ? Math.Min(548, edgeWidth) : edgeWidth;
            _plate.MaxWidth = maxWidth;
            _plate.MaxHeight = fullHeight;
            _plate.MinWidth = autoWidth ? Math.Min(320, maxWidth) : 0;
            _plate.MinHeight = Math.Min(184, fullHeight);
            _plate.Width = autoWidth ? double.NaN : Math.Min(_width, edgeWidth);
            _plate.Height = _fullHeight ? fullHeight : double.NaN;
            _plate.Measure(new Size(maxWidth, fullHeight));
            return new Size(viewportWidth, viewportHeight);
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            var width = Math.Min(finalSize.Width, _plate.DesiredSize.Width);
            var height = Math.Min(finalSize.Height, _plate.DesiredSize.Height);
            _plate.Arrange(new Rect((finalSize.Width - width) / 2, (finalSize.Height - height) / 2, width, height));
            return finalSize;
        }
    }

    private sealed record DialogPalette(IBrush Top, IBrush Bottom, IBrush SurfaceStroke, IBrush Separator, IBrush Text)
    {
        internal static readonly DialogPalette Light = new(
            Brush.Parse("#FFFFFF"), Brush.Parse("#F3F3F3"), Brush.Parse("#66757575"),
            Brush.Parse("#0F000000"), Brush.Parse("#E4000000"));
        internal static readonly DialogPalette Dark = new(
            Brush.Parse("#0DFFFFFF"), Brush.Parse("#202020"), Brush.Parse("#66757575"),
            Brush.Parse("#19000000"), Brush.Parse("#FFFFFF"));
        internal static readonly IBrush Scrim = Brush.Parse("#4D000000");
        internal static readonly BoxShadows Shadow = BoxShadows.Parse("0 16 32 #24000000, 0 2 8 #15000000");
    }
}
