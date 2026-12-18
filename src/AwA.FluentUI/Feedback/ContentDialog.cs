using System;
using System.ComponentModel;
using System.Threading.Tasks;
using System.Windows.Input;
using AwAUI.Controls.Primitives;
using AwAUI.UI;
using Native = AwAUI.Controls;
using Modal = AwAUI.Controls.Primitives.Dialog;

namespace AwA.FluentUI;

public enum ContentDialogResult { None, Primary, Secondary }
public enum ContentDialogButton { None, Primary, Secondary, Close }

public sealed class ContentDialogClosingEventArgs(ContentDialogResult result) : CancelEventArgs
{
    public ContentDialogResult Result { get; } = result;
}

/// <summary>A focus-trapped modal. Mount it in the view before awaiting ShowAsync().</summary>
public sealed partial class ContentDialog : Native.ContentControl
{
    readonly ControllableState<bool> _open = new();
    readonly Ref<Element> _defaultFocus = new();
    Element? _previousFocus;
    TaskCompletionSource<ContentDialogResult>? _completion;
    ContentDialogResult _result;
    bool _wasOpen;
    public object? Trigger { get; set; }
    public object? Title { get; set; }
    public Func<object, Node>? TitleTemplate { get; set; }
    public string? PrimaryButtonText { get; set; }
    public string? SecondaryButtonText { get; set; }
    public string? CloseButtonText { get; set; }
    public ContentDialogButton DefaultButton { get; set; }
    public bool FullSizeDesired { get; set; }
    /// <summary>Optional panel width in pixels; otherwise the panel sizes to its content within WinUI bounds.</summary>
    public double? Width { get; set; }
    public bool IsEnabled { get; set; } = true;
    public bool IsPrimaryButtonEnabled { get; set; } = true;
    public bool IsSecondaryButtonEnabled { get; set; } = true;
    public bool IsLightDismissEnabled { get; set; }
    public bool? IsOpen { get; set; }
    public bool DefaultIsOpen { get; set; }
    public Action<bool>? IsOpenChanged { get; set; }
    public Action? Opened { get; set; }
    public Action<ContentDialogClosingEventArgs>? Closing { get; set; }
    public Action<ContentDialogResult>? Closed { get; set; }
    public Action<CancelEventArgs>? PrimaryButtonClick { get; set; }
    public Action<CancelEventArgs>? SecondaryButtonClick { get; set; }
    public Action<CancelEventArgs>? CloseButtonClick { get; set; }
    public ICommand? PrimaryButtonCommand { get; set; }
    public ICommand? SecondaryButtonCommand { get; set; }
    public ICommand? CloseButtonCommand { get; set; }
    public object? PrimaryButtonCommandParameter { get; set; }
    public object? SecondaryButtonCommandParameter { get; set; }
    public object? CloseButtonCommandParameter { get; set; }

    public Task<ContentDialogResult> ShowAsync()
    {
        if (_completion is not null || _open.Value) throw new InvalidOperationException("Dialog is already open.");
        _completion = new(TaskCreationOptions.RunContinuationsAsynchronously);
        _open.Set(true);
        return _completion.Task;
    }

    public void Hide(ContentDialogResult result = ContentDialogResult.None)
    {
        if (!_open.Value) return;
        var args = new ContentDialogClosingEventArgs(result);
        Closing?.Invoke(args);
        if (args.Cancel) return;
        _result = result;
        _open.Set(false);
    }

    protected override void OnUnmount()
    {
        _completion?.TrySetResult(ContentDialogResult.None);
        _completion = null;
    }

    protected override Node BuildTemplate()
    {
        var open = _open.Sync(IsOpen, DefaultIsOpen, IsOpenChanged);
        UseEffect(() =>
        {
            if (open && !_wasOpen) Opened?.Invoke();
            if (!open && _wasOpen)
            {
                var result = _result;
                _result = ContentDialogResult.None;
                _completion?.TrySetResult(result);
                _completion = null;
                Closed?.Invoke(result);
            }
            _wasOpen = open;
            return null;
        }, open);

        var title = new Modal.Title { Class = "af-dialog-title" };
        if (Title is { } value) title.Children = [TitleTemplate?.Invoke(value) ?? FeedbackParts.Present(value)];
        else title.Style = "display:none;";
        var body = new Div
        {
            Class = "af-dialog-body", OnKeyDown = HandleKey,
            // A div, not the description paragraph: panels and lists nested inside a <p> lose their layout.
            Children = [title, new Div { Class = "af-dialog-description af-dialog-content", Children = BuildContent() }]
        };
        var footer = new Div { Class = "af-dialog-footer" };
        AddButton(footer, ContentDialogButton.Primary, PrimaryButtonText, IsPrimaryButtonEnabled, PrimaryButtonCommand, PrimaryButtonCommandParameter);
        AddButton(footer, ContentDialogButton.Secondary, SecondaryButtonText, IsSecondaryButtonEnabled, SecondaryButtonCommand, SecondaryButtonCommandParameter);
        AddButton(footer, ContentDialogButton.Close, CloseButtonText, true, CloseButtonCommand, CloseButtonCommandParameter);
        var panel = new Modal.Content
        {
            Class = $"af-dialog {(FullSizeDesired ? "af-dialog-full" : "")} {Class.Text}",
            Style = Width is { } width ? FormattableString.Invariant($"{Style.Text};width:{width:0}px;") : Style,
            Attributes = new AttributeDictionary(Attributes) { ["aria-label"] = AriaLabel ?? Title as string, ["data-af-explicit-width"] = Width.HasValue ? "" : null },
            OnPointerDownOutside = e => { if (!IsLightDismissEnabled) e.PreventDefault(); },
            OnOpenAutoFocus = e =>
            {
                _previousFocus = e.Container.Root?.FocusManager.FocusedElement;
                if (_defaultFocus.Current?.Focus() == true) e.PreventDefault();
            },
            OnCloseAutoFocus = e =>
            {
                if (_previousFocus?.Focus() == true) e.PreventDefault();
                _previousFocus = null;
            },
            Children = footer.Children.Count > 0 ? [body, footer] : [body]
        };
        var parts = new NodeList();
        if (Trigger is { } trigger) parts.Add(new Modal.Trigger
        {
            Class = "aw-button", Attributes = new AttributeDictionary { ["aria-label"] = trigger as string ?? AriaLabel, ["disabled"] = !IsEnabled },
            Children = [FeedbackParts.Present(trigger)]
        });
        parts.Add(new Modal.Portal { Key = "dialog", Children = [new Modal.Overlay { Class = "af-dialog-scrim" }, panel] });
        return new Modal.Root { Open = open, Children = parts, OnOpenChange = show => { if (show) _open.Set(true); else Hide(); } };
    }

    private void AddButton(Div footer, ContentDialogButton kind, string? text, bool enabled, ICommand? command, object? parameter)
    {
        if (string.IsNullOrEmpty(text)) return;
        bool primary = kind == DefaultButton;
        footer.Children.Add(new Native.Button
        {
            Ref = primary ? _defaultFocus : null, Class = "af-dialog-command", IsAccent = primary,
            IsEnabled = IsEnabled && enabled, AriaLabel = text, Children = [text],
            Command = command, CommandParameter = parameter,
            OnClick = e => { if (!Activate(kind)) e.PreventDefault(); }
        });
    }

    private bool Activate(ContentDialogButton kind)
    {
        var click = new CancelEventArgs();
        var result = ContentDialogResult.None;
        switch (kind)
        {
            case ContentDialogButton.Primary: PrimaryButtonClick?.Invoke(click); result = ContentDialogResult.Primary; break;
            case ContentDialogButton.Secondary: SecondaryButtonClick?.Invoke(click); result = ContentDialogResult.Secondary; break;
            case ContentDialogButton.Close: CloseButtonClick?.Invoke(click); break;
        }
        if (click.Cancel) return false;
        Hide(result);
        return true;
    }

    private void HandleKey(KeyEvent e)
    {
        if (e.DefaultPrevented || e.Key != "Enter" || e.Target?.Tag is "button" or "textarea" || !IsEnabled) return;
        var (enabled, text, command, parameter) = DefaultButton switch
        {
            ContentDialogButton.Primary => (IsPrimaryButtonEnabled, PrimaryButtonText, PrimaryButtonCommand, PrimaryButtonCommandParameter),
            ContentDialogButton.Secondary => (IsSecondaryButtonEnabled, SecondaryButtonText, SecondaryButtonCommand, SecondaryButtonCommandParameter),
            ContentDialogButton.Close => (true, CloseButtonText, CloseButtonCommand, CloseButtonCommandParameter),
            _ => (false, null, null, null)
        };
        if (!enabled || string.IsNullOrEmpty(text) || command?.CanExecute(parameter) == false) return;
        e.PreventDefault();
        if (Activate(DefaultButton)) command?.Execute(parameter);
    }
}
