using System;
using System.Windows.Input;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using NativeButton = global::Avalonia.Controls.Button;
using NativeToolTip = global::Avalonia.Controls.ToolTip;

namespace AwA.FluentUI.Avalonia;

public enum SettingsCardContentAlignment { Right, Left, Vertical }

/// <summary>A settings row with a header, optional description/icon, and separate native action and content.</summary>
public class SettingsCard : HeaderedContentControl
{
    public static readonly StyledProperty<object?> HeaderIconProperty =
        AvaloniaProperty.Register<SettingsCard, object?>(nameof(HeaderIcon));
    public static readonly StyledProperty<string?> DescriptionProperty =
        AvaloniaProperty.Register<SettingsCard, string?>(nameof(Description));
    public static readonly StyledProperty<bool> IsClickEnabledProperty =
        AvaloniaProperty.Register<SettingsCard, bool>(nameof(IsClickEnabled));
    public static readonly StyledProperty<object?> ActionIconProperty =
        AvaloniaProperty.Register<SettingsCard, object?>(nameof(ActionIcon));
    public static readonly StyledProperty<string?> ActionIconToolTipProperty =
        AvaloniaProperty.Register<SettingsCard, string?>(nameof(ActionIconToolTip));
    public static readonly StyledProperty<bool> IsActionIconVisibleProperty =
        AvaloniaProperty.Register<SettingsCard, bool>(nameof(IsActionIconVisible), true);
    public static readonly StyledProperty<SettingsCardContentAlignment> ContentAlignmentProperty =
        AvaloniaProperty.Register<SettingsCard, SettingsCardContentAlignment>(nameof(ContentAlignment));
    public static readonly StyledProperty<string?> ActionAutomationNameProperty =
        AvaloniaProperty.Register<SettingsCard, string?>(nameof(ActionAutomationName));
    public static readonly StyledProperty<ICommand?> CommandProperty = NativeButton.CommandProperty.AddOwner<SettingsCard>();
    public static readonly StyledProperty<object?> CommandParameterProperty = NativeButton.CommandParameterProperty.AddOwner<SettingsCard>();

    public static readonly RoutedEvent<RoutedEventArgs> ClickEvent =
        RoutedEvent.Register<SettingsCard, RoutedEventArgs>(nameof(Click), RoutingStrategies.Bubble);

    private static readonly IControlTemplate DefaultTemplate = new FuncControlTemplate((control, scope) =>
    {
        var view = new CardView((SettingsCard)control);
        scope.Register("PART_CardRoot", view);
        scope.Register("PART_ContentPresenter", view.ContentPresenter);
        scope.Register("PART_ActionButton", view.ActionButton);
        return view;
    });

    private CardView? _view;

    static SettingsCard()
    {
        TemplateProperty.OverrideDefaultValue<SettingsCard>(DefaultTemplate);
        MinHeightProperty.OverrideDefaultValue<SettingsCard>(68);
        PaddingProperty.OverrideDefaultValue<SettingsCard>(new Thickness(16, 12));
        BorderThicknessProperty.OverrideDefaultValue<SettingsCard>(new Thickness(1));
        CornerRadiusProperty.OverrideDefaultValue<SettingsCard>(new CornerRadius(4));
    }

    public SettingsCard() => ActualThemeVariantChanged += (_, _) => _view?.Refresh();

    public SettingsCard(object? header, object? content = null) : this() => (Header, Content) = (header, content);

    public object? HeaderIcon { get => GetValue(HeaderIconProperty); set => SetValue(HeaderIconProperty, value); }
    public string? Description { get => GetValue(DescriptionProperty); set => SetValue(DescriptionProperty, value); }
    public bool IsClickEnabled { get => GetValue(IsClickEnabledProperty); set => SetValue(IsClickEnabledProperty, value); }
    public object? ActionIcon { get => GetValue(ActionIconProperty); set => SetValue(ActionIconProperty, value); }
    public string? ActionIconToolTip { get => GetValue(ActionIconToolTipProperty); set => SetValue(ActionIconToolTipProperty, value); }
    public bool IsActionIconVisible { get => GetValue(IsActionIconVisibleProperty); set => SetValue(IsActionIconVisibleProperty, value); }
    public SettingsCardContentAlignment ContentAlignment { get => GetValue(ContentAlignmentProperty); set => SetValue(ContentAlignmentProperty, value); }
    public string? ActionAutomationName { get => GetValue(ActionAutomationNameProperty); set => SetValue(ActionAutomationNameProperty, value); }
    public ICommand? Command { get => GetValue(CommandProperty); set => SetValue(CommandProperty, value); }
    public object? CommandParameter { get => GetValue(CommandParameterProperty); set => SetValue(CommandParameterProperty, value); }

    public event EventHandler<RoutedEventArgs> Click
    {
        add => AddHandler(ClickEvent, value);
        remove => RemoveHandler(ClickEvent, value);
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        _view = e.NameScope.Find("PART_CardRoot") as CardView;
        _view?.Refresh();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == HeaderProperty || change.Property == HeaderTemplateProperty ||
            change.Property == ContentProperty || change.Property == ContentTemplateProperty ||
            change.Property == HeaderIconProperty || change.Property == DescriptionProperty ||
            change.Property == IsClickEnabledProperty || change.Property == ActionIconProperty ||
            change.Property == ActionIconToolTipProperty || change.Property == IsActionIconVisibleProperty ||
            change.Property == ContentAlignmentProperty || change.Property == ActionAutomationNameProperty ||
            change.Property == CommandProperty || change.Property == CommandParameterProperty ||
            change.Property == PaddingProperty || change.Property == BackgroundProperty ||
            change.Property == BorderBrushProperty || change.Property == BorderThicknessProperty ||
            change.Property == CornerRadiusProperty || change.Property == HorizontalContentAlignmentProperty ||
            change.Property == VerticalContentAlignmentProperty)
            _view?.Refresh();
    }

    private sealed class CardView : Border
    {
        private static readonly IBrush LightBackground = Brush.Parse("#FBFBFB");
        private static readonly IBrush DarkBackground = Brush.Parse("#2B2B2B");
        private static readonly IBrush LightBorder = Brush.Parse("#E5E5E5");
        private static readonly IBrush DarkBorder = Brush.Parse("#3B3B3B");
        private readonly SettingsCard _owner;
        private readonly Border _bodyInset;
        private readonly Grid _body;
        private readonly Grid _heading;
        private readonly ContentPresenter _headerIcon;
        private readonly ContentPresenter _header;
        private readonly TextBlock _description;
        private readonly ContentPresenter _actionIcon;
        private SettingsCardContentAlignment? _layout;

        public CardView(SettingsCard owner)
        {
            _owner = owner;
            ActionButton = new NativeButton
            {
                Name = "PART_ActionButton",
                HorizontalAlignment = HorizontalAlignment.Stretch,
                VerticalAlignment = VerticalAlignment.Stretch,
                MinWidth = 0,
                MinHeight = 0,
                Background = Brushes.Transparent,
                BorderThickness = default,
                Padding = default,
            };
            ActionButton.Click += (_, args) =>
            {
                var routed = new RoutedEventArgs(ClickEvent, owner);
                owner.RaiseEvent(routed);
                if (routed.Handled)
                    args.Handled = true;
            };

            _headerIcon = new ContentPresenter { VerticalAlignment = VerticalAlignment.Center };
            _header = new ContentPresenter { VerticalAlignment = VerticalAlignment.Center };
            _description = new TextBlock { TextWrapping = TextWrapping.Wrap, Opacity = 0.8 };
            var headingText = new StackPanel { Spacing = 2, Children = { _header, _description } };
            Grid.SetColumn(headingText, 1);
            _heading = new Grid
            {
                ColumnDefinitions = new ColumnDefinitions("Auto,*"),
                VerticalAlignment = VerticalAlignment.Center,
                IsHitTestVisible = false,
                Children = { _headerIcon, headingText },
            };
            ContentPresenter = new ContentPresenter { Name = "PART_ContentPresenter", Margin = new Thickness(12, 0, 0, 0) };
            _actionIcon = new ContentPresenter
            {
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Right,
                IsHitTestVisible = false,
                Margin = new Thickness(12, 0, 0, 0),
            };
            _body = new Grid { Children = { _heading, ContentPresenter, _actionIcon } };
            _bodyInset = new Border { Child = _body };
            // Keep the clickable background behind the content, not an ancestor of nested switches or buttons.
            Child = new Grid { Children = { ActionButton, _bodyInset } };
        }

        public NativeButton ActionButton { get; }
        public ContentPresenter ContentPresenter { get; }

        public void Refresh()
        {
            var dark = _owner.ActualThemeVariant == ThemeVariant.Dark;
            Background = _owner.Background ?? (dark ? DarkBackground : LightBackground);
            BorderBrush = _owner.BorderBrush ?? (dark ? DarkBorder : LightBorder);
            BorderThickness = _owner.BorderThickness;
            CornerRadius = _owner.CornerRadius;
            ActionButton.CornerRadius = _owner.CornerRadius;
            _bodyInset.Padding = _owner.Padding;

            _headerIcon.Content = _owner.HeaderIcon;
            _headerIcon.IsVisible = _owner.HeaderIcon is not null;
            _headerIcon.Margin = _headerIcon.IsVisible ? new Thickness(0, 0, 12, 0) : default;
            _header.Content = _owner.Header;
            _header.ContentTemplate = _owner.HeaderTemplate;
            _header.IsVisible = _owner.Header is not null;
            _description.Text = _owner.Description;
            _description.IsVisible = !string.IsNullOrWhiteSpace(_owner.Description);
            _heading.IsVisible = _headerIcon.IsVisible || _header.IsVisible || _description.IsVisible;

            ContentPresenter.Content = _owner.Content;
            ContentPresenter.ContentTemplate = _owner.ContentTemplate;
            ContentPresenter.IsVisible = _owner.Content is not null;
            ContentPresenter.HorizontalContentAlignment = _owner.HorizontalContentAlignment;
            ContentPresenter.VerticalContentAlignment = _owner.VerticalContentAlignment;
            ContentPresenter.VerticalAlignment = VerticalAlignment.Center;
            _actionIcon.Content = _owner.ActionIcon ?? "\u203A";
            _actionIcon.IsVisible = _owner.IsClickEnabled && _owner.IsActionIconVisible;

            ActionButton.IsVisible = _owner.IsClickEnabled;
            ActionButton.IsEnabled = _owner.IsClickEnabled;
            ActionButton.CommandParameter = _owner.CommandParameter;
            ActionButton.Command = _owner.Command;
            NativeToolTip.SetTip(ActionButton, _owner.ActionIconToolTip);
            AutomationProperties.SetName(ActionButton, _owner.ActionAutomationName ?? (_owner.Header as string) ?? "Open settings");

            if (_layout == _owner.ContentAlignment)
                return;
            _layout = _owner.ContentAlignment;
            if (_layout == SettingsCardContentAlignment.Vertical)
            {
                _body.ColumnDefinitions = new ColumnDefinitions("*,Auto");
                _body.RowDefinitions = new RowDefinitions("Auto,Auto");
                Grid.SetColumn(_actionIcon, 1);
                Grid.SetColumn(ContentPresenter, 0);
                Grid.SetColumnSpan(ContentPresenter, 2);
                Grid.SetRow(ContentPresenter, 1);
                ContentPresenter.HorizontalAlignment = HorizontalAlignment.Stretch;
                ContentPresenter.Margin = new Thickness(0, 8, 0, 0);
            }
            else
            {
                _body.ColumnDefinitions = new ColumnDefinitions(_layout == SettingsCardContentAlignment.Left ? "Auto,*,Auto" : "*,Auto,Auto");
                _body.RowDefinitions = new RowDefinitions("Auto");
                Grid.SetColumn(_actionIcon, 2);
                Grid.SetColumn(ContentPresenter, 1);
                Grid.SetColumnSpan(ContentPresenter, 1);
                Grid.SetRow(ContentPresenter, 0);
                ContentPresenter.HorizontalAlignment = HorizontalAlignment.Left;
                ContentPresenter.Margin = new Thickness(12, 0, 0, 0);
            }
        }
    }
}
