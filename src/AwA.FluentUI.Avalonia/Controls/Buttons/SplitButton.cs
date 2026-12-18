using System;
using System.Collections;
using System.Linq;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.Controls.Presenters;
using Avalonia.Data;
using Avalonia.Data.Converters;
using Avalonia.Media;
using Avalonia.VisualTree;
using NativeButton = global::Avalonia.Controls.Button;
using NativeSplitButton = global::Avalonia.Controls.SplitButton;
using NativeToggleSplitButton = global::Avalonia.Controls.ToggleSplitButton;

namespace AwA.FluentUI.Avalonia;

/// <summary>A native two-part button: the main surface invokes a command; the chevron opens a flyout.</summary>
public sealed class SplitButton : NativeSplitButton
{
    public static readonly StyledProperty<string> DropDownAutomationNameProperty =
        AvaloniaProperty.Register<SplitButton, string>(nameof(DropDownAutomationName), "More options");

    private NativeButton? _dropDownPart;

    public SplitButton() => Classes.Add("aw-fluent-split-button");

    public SplitButton(object? content, FlyoutBase? flyout = null) : this() => (Content, Flyout) = (content, flyout);

    public string DropDownAutomationName { get => GetValue(DropDownAutomationNameProperty); set => SetValue(DropDownAutomationNameProperty, value); }

    public event EventHandler? FlyoutOpened;
    public event EventHandler? FlyoutClosed;

    public static SplitButton FromMenu(object? content, IEnumerable items) =>
        new(content, SplitButtonParts.CreateMenu(items));

    public bool ShowFlyout() => SplitButtonParts.Show(this);

    public void HideFlyout() => CloseFlyout();

    protected override Type StyleKeyOverride => typeof(NativeSplitButton);

    // The native Fluent primary Button also has its own Command binding, so a blocked
    // primary action need not disable the chevron when the owner has a flyout.
    protected override bool IsEnabledCore => Flyout is not null ? IsEnabled : base.IsEnabledCore;

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        _dropDownPart = e.NameScope.Find("PART_SecondaryButton") as NativeButton;
        SplitButtonParts.UpdateDropDown(_dropDownPart, Flyout, DropDownAutomationName);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == FlyoutProperty)
            UpdateIsEffectivelyEnabled();
        if (change.Property == FlyoutProperty || change.Property == DropDownAutomationNameProperty)
            SplitButtonParts.UpdateDropDown(_dropDownPart, Flyout, DropDownAutomationName);
    }

    protected override void OnClickPrimary(RoutedEventArgs? e)
    {
        if (SplitButtonParts.CanInvokePrimary(this))
            base.OnClickPrimary(e);
    }

    protected override void OnFlyoutOpened() => FlyoutOpened?.Invoke(this, EventArgs.Empty);

    protected override void OnFlyoutClosed() => FlyoutClosed?.Invoke(this, EventArgs.Empty);
}

/// <summary>A native split button whose main action toggles IsChecked; the chevron does not toggle it.</summary>
public sealed class ToggleSplitButton : NativeToggleSplitButton
{
    public static readonly StyledProperty<string> DropDownAutomationNameProperty =
        SplitButton.DropDownAutomationNameProperty.AddOwner<ToggleSplitButton>();

    public static readonly StyledProperty<string?> PrimaryAutomationNameProperty =
        AvaloniaProperty.Register<ToggleSplitButton, string?>(nameof(PrimaryAutomationName));

    private NativeButton? _dropDownPart, _primaryPart;
    private bool _stockTemplate;
    private double _nativePrimaryWidth, _nativeSecondaryWidth, _nativeMinHeight;

    public ToggleSplitButton() => Classes.Add("aw-fluent-toggle-split-button");

    public ToggleSplitButton(object? content, FlyoutBase? flyout = null, bool isChecked = false) : this() =>
        (Content, Flyout, IsChecked) = (content, flyout, isChecked);

    public string DropDownAutomationName { get => GetValue(DropDownAutomationNameProperty); set => SetValue(DropDownAutomationNameProperty, value); }

    public string? PrimaryAutomationName { get => GetValue(PrimaryAutomationNameProperty); set => SetValue(PrimaryAutomationNameProperty, value); }

    public event EventHandler? FlyoutOpened;
    public event EventHandler? FlyoutClosed;

    public static ToggleSplitButton FromMenu(object? content, IEnumerable items, bool isChecked = false) =>
        new(content, SplitButtonParts.CreateMenu(items), isChecked);

    public bool ShowFlyout() => SplitButtonParts.Show(this);

    public void HideFlyout() => CloseFlyout();

    protected override Type StyleKeyOverride => typeof(NativeSplitButton);

    protected override bool IsEnabledCore => Flyout is not null ? IsEnabled : base.IsEnabledCore;

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        _primaryPart = e.NameScope.Find("PART_PrimaryButton") as NativeButton;
        _dropDownPart = e.NameScope.Find("PART_SecondaryButton") as NativeButton;
        _stockTemplate = _primaryPart is not null && _dropDownPart?.Content is PathIcon &&
            e.NameScope.Find("SeparatorBorder") is Border;
        if (_stockTemplate && _primaryPart is { } primary && _dropDownPart is { } secondary &&
            e.NameScope.Find("SeparatorBorder") is Border divider)
        {
            _nativePrimaryWidth = primary.MinWidth;
            _nativeSecondaryWidth = secondary.MinWidth;
            _nativeMinHeight = MinHeight;
            ConfigureNativeChrome(primary, secondary, divider);
            UpdateIconSizing();
        }
        UpdatePrimaryName();
        SplitButtonParts.UpdateDropDown(_dropDownPart, Flyout, DropDownAutomationName);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == PrimaryAutomationNameProperty || change.Property == AutomationProperties.NameProperty)
            UpdatePrimaryName();
        if (change.Property == ContentProperty || change.Property == PaddingProperty)
            UpdateIconSizing();
        if (change.Property == FlyoutProperty)
            UpdateIsEffectivelyEnabled();
        if (change.Property == FlyoutProperty || change.Property == DropDownAutomationNameProperty)
            SplitButtonParts.UpdateDropDown(_dropDownPart, Flyout, DropDownAutomationName);
    }

    private static readonly Geometry ChevronGeometry = Geometry.Parse(
        "M2.146,4.396 C2.341,4.201 2.659,4.201 2.854,4.396 L6,7.543 L9.146,4.396 " +
        "C9.341,4.201 9.659,4.201 9.854,4.396 C10.049,4.591 10.049,4.909 9.854,5.104 " +
        "L6.354,8.604 C6.159,8.799 5.841,8.799 5.646,8.604 L2.146,5.104 C1.951,4.909 1.951,4.591 2.146,4.396 Z");

    private void UpdatePrimaryName()
    {
        if (_primaryPart is not { } primary) return;
        string? name = string.IsNullOrWhiteSpace(PrimaryAutomationName) ? AutomationProperties.GetName(this) : PrimaryAutomationName;
        if (string.IsNullOrWhiteSpace(name))
            primary.ClearValue(AutomationProperties.NameProperty);
        else
            AutomationProperties.SetName(primary, name);
    }

    private void UpdateIconSizing()
    {
        if (!_stockTemplate || _primaryPart is not { } primary || _dropDownPart is not { } secondary)
            return;
        bool icon = Content is IconElement;
        primary.SetCurrentValue(MinWidthProperty, icon ? 41 : _nativePrimaryWidth);
        secondary.SetCurrentValue(MinWidthProperty, icon ? 36 : _nativeSecondaryWidth);
        // The native primary has only its outside 1-DIP border. With 20-DIP
        // icon and 10-DIP on both sides it occupies 41 DIP plus the 1-DIP seam.
        primary.SetCurrentValue(PaddingProperty, icon ? new Thickness(10, 5, 10, 6) : Padding);
        SetCurrentValue(MinHeightProperty, icon ? Math.Max(33, _nativeMinHeight) : _nativeMinHeight);
    }

    private void ConfigureNativeChrome(NativeButton primary, NativeButton secondary, Border divider)
    {
        // The original stock template assigns its flyout-open tag to BOTH
        // buttons. AwA keeps the main surface normal unless it is interacted with.
        primary.Bind(TagProperty, new Binding(nameof(IsChecked))
        {
            Source = this,
            Converter = new FuncValueConverter<bool, string?>(value => value ? "checked" : null),
        });

        var path = new global::Avalonia.Controls.Shapes.Path
        {
            Name = "PART_AwAChevron", Data = ChevronGeometry, Stretch = Stretch.None, IsHitTestVisible = false,
        };
        var slot = new Canvas { Width = 12, Height = 12, IsHitTestVisible = false, Children = { path } };
        AutomationProperties.SetAccessibilityView(slot, AccessibilityView.Raw);
        secondary.Content = slot;
        secondary.ApplyTemplate();

        // Fluent paints the effective state Foreground on the presenter, not
        // on the native Button. Match that actual accent/disabled/hover brush.
        var presenter = secondary.GetVisualDescendants().OfType<ContentPresenter>()
            .FirstOrDefault(p => p.Name == "PART_ContentPresenter");
        if (presenter is not null)
        {
            path.Bind(global::Avalonia.Controls.Shapes.Shape.FillProperty, new Binding(nameof(ContentPresenter.Foreground)) { Source = presenter });
            divider.Bind(Border.BackgroundProperty, new Binding(nameof(ContentPresenter.Background)) { Source = presenter });
        }
        else
            path.Bind(global::Avalonia.Controls.Shapes.Shape.FillProperty, new Binding(nameof(Foreground)) { Source = secondary });

        var dividerInk = new Border { Opacity = .28, IsHitTestVisible = false };
        if (presenter is not null)
            dividerInk.Bind(Border.BackgroundProperty, new Binding(nameof(ContentPresenter.Foreground)) { Source = presenter });
        divider.Child = dividerInk;
        divider.IsHitTestVisible = false;
    }

    protected override void OnClickPrimary(RoutedEventArgs? e)
    {
        // Guard before Avalonia's toggle handler so keyboard and automation do not
        // change the checked value when the primary command cannot execute.
        if (SplitButtonParts.CanInvokePrimary(this))
            base.OnClickPrimary(e);
    }

    protected override void OnFlyoutOpened() => FlyoutOpened?.Invoke(this, EventArgs.Empty);

    protected override void OnFlyoutClosed() => FlyoutClosed?.Invoke(this, EventArgs.Empty);
}

internal static class SplitButtonParts
{
    public static bool CanInvokePrimary(NativeSplitButton owner) =>
        owner.IsEffectivelyEnabled && (owner.Command?.CanExecute(owner.CommandParameter) ?? true);

    public static bool Show(NativeSplitButton owner)
    {
        if (!owner.IsEffectivelyEnabled || !owner.IsEffectivelyVisible ||
            TopLevel.GetTopLevel(owner) is null || owner.Flyout is not { } flyout)
            return false;
        flyout.ShowAt(owner);
        return flyout.IsOpen;
    }

    public static MenuFlyout CreateMenu(IEnumerable items)
    {
        ArgumentNullException.ThrowIfNull(items);
        return new MenuFlyout { ItemsSource = items };
    }

    public static void UpdateDropDown(NativeButton? button, FlyoutBase? flyout, string name)
    {
        if (button is null)
            return;
        button.SetCurrentValue(NativeButton.IsEnabledProperty, flyout is not null);
        AutomationProperties.SetName(button, name);
    }
}
