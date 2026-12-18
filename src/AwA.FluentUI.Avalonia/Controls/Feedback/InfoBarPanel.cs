using System;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Layout;
using Avalonia.Media;

namespace AwA.FluentUI.Avalonia;

/// <summary>
/// Lays out a notification title, message, extra content and action in one row or one column.
/// This is a presentation panel, not a notice with severity, an icon or close behavior.
/// </summary>
public sealed class InfoBarPanel : ContentControl
{
    public static readonly StyledProperty<string?> TitleProperty =
        AvaloniaProperty.Register<InfoBarPanel, string?>(nameof(Title));
    public static readonly StyledProperty<string?> MessageProperty =
        AvaloniaProperty.Register<InfoBarPanel, string?>(nameof(Message));
    public static readonly StyledProperty<object?> ActionButtonProperty =
        AvaloniaProperty.Register<InfoBarPanel, object?>(nameof(ActionButton));
    public static readonly StyledProperty<bool> VerticalProperty =
        AvaloniaProperty.Register<InfoBarPanel, bool>(nameof(Vertical));
    public static readonly StyledProperty<double?> VerticalOrientationPaddingProperty =
        AvaloniaProperty.Register<InfoBarPanel, double?>(nameof(VerticalOrientationPadding));

    private FlowPanel? _flow;

    static InfoBarPanel()
    {
        TemplateProperty.OverrideDefaultValue<InfoBarPanel>(new FuncControlTemplate<InfoBarPanel>(
            (owner, scope) => owner.CreateView(scope)));
        PaddingProperty.OverrideDefaultValue<InfoBarPanel>(default);
        FontSizeProperty.OverrideDefaultValue<InfoBarPanel>(14d);
    }

    public InfoBarPanel() => Classes.Add("aw-fluent-info-bar-panel");

    public string? Title { get => GetValue(TitleProperty); set => SetValue(TitleProperty, value); }
    public string? Message { get => GetValue(MessageProperty); set => SetValue(MessageProperty, value); }

    /// <summary>Optional existing control or other Avalonia content for the trailing action.</summary>
    public object? ActionButton { get => GetValue(ActionButtonProperty); set => SetValue(ActionButtonProperty, value); }

    /// <summary>Forces vertical layout. Otherwise the panel stacks all items when a single row does not fit.</summary>
    public bool Vertical { get => GetValue(VerticalProperty); set => SetValue(VerticalProperty, value); }

    /// <summary>When finite and nonnegative, overrides both vertical insets (normally 13.5 and 18 DIP).</summary>
    public double? VerticalOrientationPadding
    {
        get => GetValue(VerticalOrientationPaddingProperty);
        set => SetValue(VerticalOrientationPaddingProperty, value);
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        _flow = e.NameScope.Find("PART_FlowPanel") as FlowPanel;
        _flow?.RefreshSlots();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == TitleProperty || change.Property == MessageProperty ||
            change.Property == ContentProperty || change.Property == ActionButtonProperty)
        {
            _flow?.RefreshSlots();
        }
        else if (change.Property == VerticalProperty || change.Property == VerticalOrientationPaddingProperty)
        {
            _flow?.InvalidateMeasure();
        }
    }

    private Border CreateView(INameScope scope)
    {
        var panel = new FlowPanel(this) { Name = "PART_FlowPanel" };
        foreach (var view in new Control[] { panel, panel.TitleView, panel.MessageView, panel.Body, panel.Action })
            scope.Register(view.Name!, view);
        var surround = new Border { Child = panel };
        surround.Bind(Border.PaddingProperty, new Binding(nameof(Padding)) { Source = this });
        surround.Bind(Border.BackgroundProperty, new Binding(nameof(Background)) { Source = this });
        surround.Bind(Border.BorderBrushProperty, new Binding(nameof(BorderBrush)) { Source = this });
        surround.Bind(Border.BorderThicknessProperty, new Binding(nameof(BorderThickness)) { Source = this });
        surround.Bind(Border.CornerRadiusProperty, new Binding(nameof(CornerRadius)) { Source = this });
        return surround;
    }

    private sealed class FlowPanel : Panel
    {
        private readonly InfoBarPanel _owner;
        private bool _stacked;
        private double _stackTop;

        public TextBlock TitleView { get; } = Label("PART_Title", FontWeight.SemiBold);
        public TextBlock MessageView { get; } = Label("PART_Message", FontWeight.Normal);
        public ContentPresenter Body { get; } = Presenter("PART_ContentPresenter");
        public ContentPresenter Action { get; } = Presenter("PART_ActionButton");

        public FlowPanel(InfoBarPanel owner)
        {
            _owner = owner;
            Body.Bind(ContentPresenter.ContentProperty, new Binding(nameof(Content)) { Source = owner });
            Body.Bind(ContentPresenter.ContentTemplateProperty, new Binding(nameof(ContentTemplate)) { Source = owner });
            Action.Bind(ContentPresenter.ContentProperty, new Binding(nameof(ActionButton)) { Source = owner });
            Children.Add(TitleView);
            Children.Add(MessageView);
            Children.Add(Body);
            Children.Add(Action);
            RefreshSlots();
        }

        public void RefreshSlots()
        {
            TitleView.Text = _owner.Title;
            TitleView.IsVisible = !string.IsNullOrEmpty(_owner.Title);
            MessageView.Text = _owner.Message;
            MessageView.IsVisible = !string.IsNullOrEmpty(_owner.Message);
            Body.IsVisible = _owner.Content is not null;
            Action.IsVisible = _owner.ActionButton is not null;
            InvalidateMeasure();
        }

        protected override Size MeasureOverride(Size availableSize)
        {
            var constraint = new Size(availableSize.Width, double.PositiveInfinity);
            int count = 0;
            double horizontalWidth = 0, horizontalHeight = 46;
            double stackedWidth = 0, stackedHeight = 0;
            bool tall = false;

            foreach (var child in Children)
            {
                child.Measure(constraint);
                if (!Participates(child))
                    continue;

                var size = child.DesiredSize;
                horizontalWidth += size.Width + (count == 0 ? 0 : InlineGap(child));
                horizontalHeight = Math.Max(horizontalHeight, size.Height + 14);
                tall |= size.Height + (child == Action ? 8 : 14) > 48;
                stackedWidth = Math.Max(stackedWidth, size.Width);
                stackedHeight += size.Height + (count == 0 ? 0 : StackGap(child));
                count++;
            }

            _stacked = _owner.Vertical || count == 1 || tall || horizontalWidth > availableSize.Width + .25;
            var padding = _owner.VerticalOrientationPadding;
            var hasPaddingOverride = padding is >= 0 && double.IsFinite(padding.Value);
            _stackTop = hasPaddingOverride ? padding!.Value : 13.5;
            var bottom = hasPaddingOverride ? padding!.Value : 18;
            return _stacked
                ? new Size(stackedWidth, Math.Max(46, _stackTop + stackedHeight + bottom))
                : new Size(horizontalWidth, horizontalHeight);
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            double offset = _stacked ? _stackTop : 0;
            bool first = true;
            foreach (var child in Children)
            {
                if (!Participates(child))
                    continue;

                var size = child.DesiredSize;
                if (_stacked)
                {
                    if (!first) offset += StackGap(child);
                    child.Arrange(new Rect(0, offset, Math.Min(finalSize.Width, size.Width), size.Height));
                    offset += size.Height;
                }
                else
                {
                    if (!first) offset += InlineGap(child);
                    child.Arrange(new Rect(offset, Math.Max(0, (finalSize.Height - size.Height) / 2),
                        size.Width, size.Height));
                    offset += size.Width;
                }
                first = false;
            }
            return finalSize;
        }

        private static bool Participates(Control child) =>
            child.IsVisible && child.DesiredSize.Width > 0 && child.DesiredSize.Height > 0;

        private double InlineGap(Control child) => child == Action ? 16 : 14;
        private double StackGap(Control child) => child == Action ? 12 : child == MessageView ? 4 : 0;

        private static TextBlock Label(string name, FontWeight weight)
        {
            var label = new TextBlock
            {
                Name = name, FontWeight = weight, TextWrapping = TextWrapping.WrapWithOverflow, LineHeight = 18.75,
            };
            // A native TextBlock peer otherwise hides itself in Control view
            // when instantiated in someone else's template. These are notice content.
            AutomationProperties.SetAccessibilityView(label, AccessibilityView.Content);
            return label;
        }

        private static ContentPresenter Presenter(string name) => new()
        {
            Name = name, HorizontalContentAlignment = HorizontalAlignment.Left,
            VerticalContentAlignment = VerticalAlignment.Center,
        };
    }
}
