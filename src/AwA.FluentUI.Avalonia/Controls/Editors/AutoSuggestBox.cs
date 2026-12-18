using System;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Controls.Utils;
using global::Avalonia.Data;
using global::Avalonia.Input;
using global::Avalonia.Interactivity;
using NativeAutoCompleteBox = global::Avalonia.Controls.AutoCompleteBox;

namespace AwA.FluentUI.Avalonia;

/// <summary>Editable, bindable search field with native suggestion filtering and explicit submission.</summary>
public sealed class AutoSuggestBox : NativeAutoCompleteBox
{
    public static readonly StyledProperty<string?> DefaultTextProperty =
        AvaloniaProperty.Register<AutoSuggestBox, string?>(nameof(DefaultText));

    public static readonly DirectProperty<AutoSuggestBox, bool> IsSuggestionListOpenProperty =
        AvaloniaProperty.RegisterDirect<AutoSuggestBox, bool>(nameof(IsSuggestionListOpen),
            box => box.IsSuggestionListOpen, (box, value) => box.IsSuggestionListOpen = value,
            defaultBindingMode: BindingMode.TwoWay);

    private ISelectionAdapter? _subscribedAdapter;
    private AutoSuggestBoxQuerySubmittedEventArgs? _pendingCommit;
    private int _commitVersion;

    protected override Type StyleKeyOverride => typeof(NativeAutoCompleteBox);

    /// <summary>Initial text applied only when the native Text property has no explicit value or binding.</summary>
    public string? DefaultText { get => GetValue(DefaultTextProperty); set => SetValue(DefaultTextProperty, value); }

    public bool IsSuggestionListOpen
    {
        get => IsDropDownOpen;
        set => SetCurrentValue(IsDropDownOpenProperty, value);
    }

    /// <summary>Raised only when a suggestion is accepted, not when it is highlighted.</summary>
    public event EventHandler<AutoSuggestBoxSuggestionChosenEventArgs>? SuggestionChosen;

    /// <summary>Raised when the query is submitted, with the accepted suggestion if one was chosen.</summary>
    public event EventHandler<AutoSuggestBoxQuerySubmittedEventArgs>? QuerySubmitted;

    public AutoSuggestBox()
    {
        SetCurrentValue(FilterModeProperty, AutoCompleteFilterMode.Contains);
        SetCurrentValue(MinimumPopulateDelayProperty, TimeSpan.FromMilliseconds(160));
        SetCurrentValue(MaxDropDownHeightProperty, 300);
        Initialized += (_, _) =>
        {
            if (!IsSet(TextProperty) && DefaultText is { } text)
                SetCurrentValue(TextProperty, text);
        };
    }

    /// <summary>Submits the visible text as a free-form query, without selecting a suggestion.</summary>
    public void SubmitQuery()
    {
        if (!IsEffectivelyEnabled) return;
        var query = Text ?? string.Empty;
        SetCurrentValue(IsDropDownOpenProperty, false);
        RaiseSubmission(new(query, null));
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == IsDropDownOpenProperty)
        {
            var (oldValue, newValue) = change.GetOldAndNewValue<bool>();
            RaisePropertyChanged(IsSuggestionListOpenProperty, oldValue, newValue);
        }
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        if (_subscribedAdapter is { } previous)
        {
            previous.Commit -= RememberCommit;
            previous.Commit -= CompleteCommit;
            _subscribedAdapter = null;
        }

        base.OnApplyTemplate(e);
        if (SelectionAdapter is { } adapter)
        {
            _subscribedAdapter = adapter;
            adapter.Commit += CompleteCommit;
        }
    }

    protected override ISelectionAdapter? GetSelectionAdapterPart(INameScope nameScope)
    {
        var adapter = base.GetSelectionAdapterPart(nameScope);
        // Native commit closes the popup and may clear the selection before its event returns.
        if (adapter is not null) adapter.Commit += RememberCommit;
        return adapter;
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.Handled || e.Key != Key.Enter || e.KeyModifiers != KeyModifiers.None || !IsEffectivelyEnabled)
        {
            base.OnKeyDown(e);
            return;
        }

        var submission = new AutoSuggestBoxQuerySubmittedEventArgs(Text ?? string.Empty,
            IsDropDownOpen ? SelectionAdapter?.SelectedItem : null);
        var commitVersion = _commitVersion;
        base.OnKeyDown(e);
        if (commitVersion != _commitVersion) return;

        // Native handles Enter with an open popup even if no adapter committed.
        e.Handled = true;
        RaiseSubmission(submission);
    }

    private void RememberCommit(object? sender, RoutedEventArgs e)
    {
        _pendingCommit = new(Text ?? string.Empty, SelectionAdapter?.SelectedItem);
    }

    private void CompleteCommit(object? sender, RoutedEventArgs e)
    {
        if (_pendingCommit is not { } submission) return;
        _pendingCommit = null;
        _commitVersion++;
        if (IsEffectivelyEnabled) RaiseSubmission(submission);
    }

    private void RaiseSubmission(AutoSuggestBoxQuerySubmittedEventArgs submission)
    {
        if (submission.ChosenSuggestion is { } item)
            SuggestionChosen?.Invoke(this, new(item));
        QuerySubmitted?.Invoke(this, submission);
    }
}

public sealed class AutoSuggestBoxQuerySubmittedEventArgs(string queryText, object? chosenSuggestion) : EventArgs
{
    public string QueryText { get; } = queryText;
    public object? ChosenSuggestion { get; } = chosenSuggestion;
}

public sealed class AutoSuggestBoxSuggestionChosenEventArgs(object selectedItem) : EventArgs
{
    public object SelectedItem { get; } = selectedItem;
}

