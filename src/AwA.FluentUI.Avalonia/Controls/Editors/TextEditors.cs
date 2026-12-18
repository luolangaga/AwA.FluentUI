using System;
using global::Avalonia;
using global::Avalonia.Automation;
using global::Avalonia.Automation.Peers;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Controls.Presenters;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Data;
using global::Avalonia.Input;
using global::Avalonia.Interactivity;
using global::Avalonia.VisualTree;
using NativeTextBox = global::Avalonia.Controls.TextBox;

namespace AwA.FluentUI.Avalonia;

public enum CharacterCasing { Normal, Lower, Upper }
public enum PasswordRevealMode { Peek, Hidden, Visible }

/// <summary>Hosts a native editor with an optional caption and supporting text.</summary>
public sealed class EditorField : HeaderedContentControl
{
    public static readonly StyledProperty<string?> DescriptionProperty =
        AvaloniaProperty.Register<EditorField, string?>(nameof(Description));

    public string? Description
    {
        get => GetValue(DescriptionProperty);
        set => SetValue(DescriptionProperty, value);
    }

    public EditorField()
    {
        Template = new FuncControlTemplate<EditorField>((field, _) =>
        {
            var header = new ContentPresenter();
            var editor = new ContentPresenter();
            var description = new TextBlock();
            header.Bind(ContentPresenter.ContentProperty, new Binding(nameof(Header)) { Source = field });
            header.Bind(ContentPresenter.ContentTemplateProperty, new Binding(nameof(HeaderTemplate)) { Source = field });
            editor.Bind(ContentPresenter.ContentProperty, new Binding(nameof(Content)) { Source = field });
            editor.Bind(ContentPresenter.ContentTemplateProperty, new Binding(nameof(ContentTemplate)) { Source = field });
            description.Bind(TextBlock.TextProperty, new Binding(nameof(Description)) { Source = field });
            header.Bind(IsVisibleProperty, new Binding("Header") { Source = field, Converter = NonEmptyConverter.Instance });
            description.Bind(IsVisibleProperty, new Binding(nameof(Description)) { Source = field, Converter = NonEmptyConverter.Instance });
            return new StackPanel { Spacing = 8, Children = { header, editor, description } };
        });
    }

    private sealed class NonEmptyConverter : global::Avalonia.Data.Converters.IValueConverter
    {
        public static readonly NonEmptyConverter Instance = new();
        public object Convert(object? value, Type targetType, object? parameter, System.Globalization.CultureInfo culture) =>
            value is not null && value is not "";
        public object ConvertBack(object? value, Type targetType, object? parameter, System.Globalization.CultureInfo culture) =>
            AvaloniaProperty.UnsetValue;
    }
}

/// <summary>Native Avalonia text box with optional single-line clear and submit actions.</summary>
public class TextBox : NativeTextBox
{
    public static readonly StyledProperty<bool> ShowDeleteButtonProperty =
        AvaloniaProperty.Register<TextBox, bool>(nameof(ShowDeleteButton), true);
    public static readonly StyledProperty<CharacterCasing> CharacterCasingProperty =
        AvaloniaProperty.Register<TextBox, CharacterCasing>(nameof(CharacterCasing));

    private readonly Button _clearButton;
    private bool _normalizing;
    protected override Type StyleKeyOverride => typeof(NativeTextBox);

    public bool ShowDeleteButton
    {
        get => GetValue(ShowDeleteButtonProperty);
        set => SetValue(ShowDeleteButtonProperty, value);
    }

    public CharacterCasing CharacterCasing
    {
        get => GetValue(CharacterCasingProperty);
        set => SetValue(CharacterCasingProperty, value);
    }

    public event EventHandler? Submitted;
    public string CurrentText => Text ?? string.Empty;

    public TextBox()
    {
        _clearButton = new Button { Content = "×", Focusable = false, IsVisible = false };
        AutomationProperties.SetName(_clearButton, "Clear text");
        _clearButton.Click += (_, _) =>
        {
            if (!IsReadOnly && IsEnabled)
            {
                SetCurrentValue(TextProperty, string.Empty);
                Focus();
            }
        };
        SetCurrentValue(InnerRightContentProperty, _clearButton);
        TextChanging += (_, _) => NormalizeText();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == CharacterCasingProperty)
            NormalizeText();
        if (change.Property == ShowDeleteButtonProperty || change.Property == AcceptsReturnProperty ||
            change.Property == IsReadOnlyProperty || change.Property == IsEnabledProperty ||
            change.Property == TextProperty || change.Property == IsKeyboardFocusWithinProperty)
        {
            if (_clearButton is { } clear)
                clear.IsVisible = ShowDeleteButton && !AcceptsReturn && !IsReadOnly && IsEnabled &&
                    IsKeyboardFocusWithin && !string.IsNullOrEmpty(Text);
        }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        bool submit = !e.Handled && e.Key == Key.Enter && e.KeyModifiers == KeyModifiers.None && !AcceptsReturn;
        base.OnKeyDown(e);
        if (submit)
            Submitted?.Invoke(this, EventArgs.Empty);
    }

    public void Select(int start, int length)
    {
        int count = Text?.Length ?? 0;
        int from = Math.Clamp(start, 0, count);
        int to = from + Math.Clamp(length, 0, count - from);
        SetCurrentValue(SelectionStartProperty, from);
        SetCurrentValue(SelectionEndProperty, to);
    }

    private void NormalizeText()
    {
        if (_normalizing || Text is not { } text)
            return;
        var culture = System.Globalization.CultureInfo.CurrentCulture;
        string normalized = CharacterCasing switch
        {
            CharacterCasing.Upper => text.ToUpper(culture),
            CharacterCasing.Lower => text.ToLower(culture),
            _ => text
        };
        if (normalized == text)
            return;
        int caret = CaretIndex;
        try
        {
            _normalizing = true;
            SetCurrentValue(TextProperty, normalized);
            SetCurrentValue(CaretIndexProperty, Math.Min(caret, Text?.Length ?? 0));
        }
        finally { _normalizing = false; }
    }
}

/// <summary>Native masked editor with clipboard export and value automation disabled.</summary>
public sealed class PasswordBox : NativeTextBox
{
    public static readonly DirectProperty<PasswordBox, string?> PasswordProperty =
        AvaloniaProperty.RegisterDirect<PasswordBox, string?>(nameof(Password),
            control => control.Password, (control, value) => control.Password = value, defaultBindingMode: BindingMode.TwoWay);
    public static readonly StyledProperty<PasswordRevealMode> PasswordRevealModeProperty =
        AvaloniaProperty.Register<PasswordBox, PasswordRevealMode>(nameof(PasswordRevealMode));

    private readonly Button _peekButton;
    private IPointer? _peekPointer;
    protected override Type StyleKeyOverride => typeof(NativeTextBox);

    public string? Password
    {
        get => Text;
        set => SetCurrentValue(TextProperty, value);
    }

    public PasswordRevealMode PasswordRevealMode
    {
        get => GetValue(PasswordRevealModeProperty);
        set => SetValue(PasswordRevealModeProperty, value);
    }

    public event EventHandler? Submitted;
    public event EventHandler? PasswordChanged;

    public PasswordBox()
    {
        SetCurrentValue(PasswordCharProperty, '\u25cf');
        SetCurrentValue(IsUndoEnabledProperty, false);
        CopyingToClipboard += (_, args) => args.Handled = true;
        CuttingToClipboard += (_, args) => args.Handled = true;
        TextChanged += (_, _) => PasswordChanged?.Invoke(this, EventArgs.Empty);
        _peekButton = new Button { Content = "👁", Focusable = false, IsVisible = false };
        AutomationProperties.SetName(_peekButton, "Hold to show password");
        _peekButton.AddHandler(PointerPressedEvent, OnPeekPressed, RoutingStrategies.Tunnel);
        _peekButton.AddHandler(PointerReleasedEvent, OnPeekReleased, RoutingStrategies.Tunnel);
        _peekButton.PointerCaptureLost += (_, _) => EndPeek();
        SetCurrentValue(InnerRightContentProperty, _peekButton);
    }

    protected override AutomationPeer OnCreateAutomationPeer() => new PasswordAutomationPeer(this);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (!e.Handled && e.Key == Key.F8 && e.KeyModifiers == KeyModifiers.Alt && CanPeek())
        {
            SetCurrentValue(RevealPasswordProperty, true);
            e.Handled = true;
            return;
        }
        bool submit = !e.Handled && e.Key == Key.Enter && e.KeyModifiers == KeyModifiers.None;
        base.OnKeyDown(e);
        if (submit)
            Submitted?.Invoke(this, EventArgs.Empty);
    }

    protected override void OnKeyUp(KeyEventArgs e)
    {
        base.OnKeyUp(e);
        if (e.Key is Key.F8 or Key.LeftAlt or Key.RightAlt && _peekPointer is null)
            EndPeek();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == TextProperty)
            RaisePropertyChanged(PasswordProperty, change.GetOldValue<string?>(), change.GetNewValue<string?>());
        if (change.Property == PasswordRevealModeProperty || change.Property == IsEnabledProperty ||
            change.Property == IsKeyboardFocusWithinProperty || change.Property == TextProperty)
        {
            bool canPeek = CanPeek();
            if (_peekButton is { } button)
                button.IsVisible = canPeek;
            if (!canPeek || change.Property == PasswordRevealModeProperty)
                EndPeek();
        }
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        EndPeek();
        base.OnDetachedFromVisualTree(e);
    }

    private bool CanPeek() => PasswordRevealMode == PasswordRevealMode.Peek && IsEnabled &&
        IsKeyboardFocusWithin && !string.IsNullOrEmpty(Password);

    private void OnPeekPressed(object? sender, PointerPressedEventArgs e)
    {
        if (!CanPeek() || !e.GetCurrentPoint(_peekButton).Properties.IsLeftButtonPressed)
            return;
        _peekPointer = e.Pointer;
        e.Pointer.Capture(_peekButton);
        SetCurrentValue(RevealPasswordProperty, true);
        e.Handled = true;
    }

    private void OnPeekReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (!ReferenceEquals(e.Pointer, _peekPointer))
            return;
        EndPeek();
        e.Handled = true;
    }

    private void EndPeek()
    {
        var pointer = _peekPointer;
        _peekPointer = null;
        if (pointer?.Captured == _peekButton)
            pointer?.Capture(null);
        SetCurrentValue(RevealPasswordProperty, PasswordRevealMode == PasswordRevealMode.Visible);
    }

    private sealed class PasswordAutomationPeer(PasswordBox owner) : ControlAutomationPeer(owner)
    {
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Edit;
        protected override string? GetPlaceholderTextCore() => owner.PlaceholderText;
        protected override string GetClassNameCore() => nameof(PasswordBox);
    }
}
