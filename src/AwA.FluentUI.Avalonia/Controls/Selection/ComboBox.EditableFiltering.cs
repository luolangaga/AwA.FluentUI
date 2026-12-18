using System.Collections.Specialized;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Data;
using global::Avalonia.Input;
using global::Avalonia.Styling;
using global::Avalonia.Themes.Fluent;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;
using NativeComboBox = global::Avalonia.Controls.ComboBox;
using NativeComboBoxItem = global::Avalonia.Controls.ComboBoxItem;
using NativeTextBox = global::Avalonia.Controls.TextBox;

namespace AwA.FluentUI.Avalonia;

public sealed partial class ComboBox
{
    public static readonly StyledProperty<Func<object?, string, bool>?> ItemFilterProperty =
        AvaloniaProperty.Register<ComboBox, Func<object?, string, bool>?>(nameof(ItemFilter));
    public static readonly StyledProperty<Func<object?, bool>?> IsItemEnabledProperty =
        AvaloniaProperty.Register<ComboBox, Func<object?, bool>?>(nameof(IsItemEnabled));

    /// <summary>Optional predicate matching editable drafts against the original items.
    /// Active only on the stock editable Fluent template with the default ItemsPanel. Empty drafts show all enabled items.</summary>
    public Func<object?, string, bool>? ItemFilter { get => GetValue(ItemFilterProperty); set => SetValue(ItemFilterProperty,value); }

    /// <summary>Optional predicate excluding items from the stock, editable popup.
    /// Never changes the item source or any index; has no effect on a caller's custom template or ItemsPanel.</summary>
    public Func<object?, bool>? IsItemEnabled { get => GetValue(IsItemEnabledProperty); set => SetValue(IsItemEnabledProperty,value); }

    private IDisposable? _filterEditorLease, _filterPanelLease;
    private ITemplate<Panel?>? _filterPanelTemplate;
    private ComboBoxFilteredItemsPanel? _filterPanel;
    private int[] _filterMatches = [];
    private string _filterDraft = "";
    private bool _filterChangingOwnership;
    private bool _filterEditing, _filterSync, _filterSettling, _filterNoResults;
    private int _filterSelectionTextGuard;
    private int _filterVersion;
    private object? _filterHighlightedItem;

    private bool HasEditableFilter => _filterEditorLease is not null;
    private int EditablePopupCount => HasEditableFilter ? _filterMatches.Length : ItemCount;

    private bool UsesStockFluentComboTemplate() => Application.Current is { } app && app.Styles.OfType<FluentTheme>()
        .Any(theme => ((IResourceNode)theme).TryGetResource(typeof(NativeComboBox),ActualThemeVariant,out var resource)
            && resource is ControlTheme style && style.Setters.OfType<Setter>()
                .Any(setter => setter.Property == TemplateProperty && ReferenceEquals(setter.Value,Template)));

    private void UpdateFilterAvailability()
    {
        if (_filterChangingOwnership) return;
        if (HasEditableFilter)
        {
            if (!IsEditable || ItemFilter is null && IsItemEnabled is null ||
                !ReferenceEquals(ItemsPanel,_filterPanelTemplate) || !UsesStockFluentComboTemplate())
            {
                ReleaseEditableFilter();
                return;
            }
            RefreshEditableFilter(_filterEditing, preserveHighlight:true);
            return;
        }
        if (!IsEditable || ItemFilter is null && IsItemEnabled is null || !this.IsAttachedToVisualTree() ||
            IsSet(ItemsPanelProperty) || !UsesStockFluentComboTemplate() || _editor is not { } editor ||
            BindingOperations.GetBindingExpressionBase(editor,NativeTextBox.TextProperty) is not { } stockTextLink)
            return;

        _filterChangingOwnership = true;
        try { InstallEditableFilter(editor,stockTextLink); }
        finally { _filterChangingOwnership = false; }
    }

    private void InstallEditableFilter(NativeTextBox editor, BindingExpressionBase stockTextLink)
    {
        // An overlay value does not silence a stock TwoWay binding. Replace just
        // the recognized stock editor's expression, never a caller's template.
        stockTextLink.Dispose();
        _filterEditorLease = editor.Bind(NativeTextBox.TextProperty,new TemplateBinding(TextProperty) { Mode = BindingMode.OneWay });
        _filterPanelTemplate = new FuncTemplate<Panel?>(() =>
            _filterPanel = new ComboBoxFilteredItemsPanel(() => _filterMatches));
        _filterPanelLease = SetValue(ItemsPanelProperty,_filterPanelTemplate,BindingPriority.Style);
        Items.CollectionChanged += FilterSourceChanged;
        RefreshEditableFilter(false);
    }

    private void ReleaseEditableFilter()
    {
        if (_filterChangingOwnership) return;
        _filterChangingOwnership = true;
        try { ReleaseEditableFilterCore(); }
        finally { _filterChangingOwnership = false; }
    }

    private void ReleaseEditableFilterCore()
    {
        _filterVersion++;
        _filterEditing = false;
        _filterNoResults = false;
        _filterDraft = "";
        _filterHighlightedItem = null;
        _filterMatches = [];
        var editorLease = _filterEditorLease;
        _filterEditorLease = null;
        if (editorLease is not null)
        {
            Items.CollectionChanged -= FilterSourceChanged;
            SetCurrentValue(IsDropDownOpenProperty,false);
            if (_editor is { } editor)
            {
                editor.SetCurrentValue(NativeTextBox.TextProperty,Text);
                editorLease.Dispose();
                editor.Bind(NativeTextBox.TextProperty,new TemplateBinding(TextProperty) { Mode = BindingMode.TwoWay });
            }
            else editorLease.Dispose();
        }

        var panelLease = _filterPanelLease;
        _filterPanelLease = null;
        _filterPanelTemplate = null;
        panelLease?.Dispose();
        _filterPanel = null;
    }

    private void FilterSourceChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (HasEditableFilter) RefreshEditableFilter(_filterEditing,preserveHighlight:true);
    }

    private bool FilterAccepts(object? item) =>
        item is not NativeComboBoxItem { IsEnabled:false } &&
        (IsItemEnabled?.Invoke(item) ?? true) &&
        (_filterDraft.Length == 0 || (ItemFilter?.Invoke(item,_filterDraft) ?? true));

    private void RefreshEditableFilter(bool reflectDraftOpen, bool preserveHighlight = false)
    {
        int previous = _editableHighlight;
        var item = _filterHighlightedItem;
        var matches = new List<int>();
        for (int index=0; index<ItemCount; index++)
            if (FilterAccepts(Items[index])) matches.Add(index);
        _filterMatches = matches.ToArray();
        _filterPanel?.InvalidateProjection();

        int next = -1;
        if (preserveHighlight && item is not null)
        {
            if (Array.BinarySearch(_filterMatches,previous) >= 0 && ReferenceEquals(Items[previous],item))
                next = previous;
            else
                foreach (int index in _filterMatches)
                    if (ReferenceEquals(Items[index],item)) { next = index; break; }
        }
        if (next < 0 && _filterMatches.Length != 0) next = _filterMatches[0];
        SetFilteredHighlight(next,false);

        if (reflectDraftOpen)
        {
            _filterNoResults = _filterDraft.Length == 0 || _filterMatches.Length == 0;
            SetCurrentValue(IsDropDownOpenProperty,!_filterNoResults);
        }
        SetAwAPopupOffset();
    }

    private void SetFilteredHighlight(int index, bool scroll)
    {
        _filterHighlightedItem = (uint)index < (uint)ItemCount ? Items[index] : null;
        UpdateEditableHighlight(index,scroll);
    }

    private void FilterEditorChanged(AvaloniaPropertyChangedEventArgs change)
    {
        if (!HasEditableFilter || _filterSync || _filterSettling ||
            _editor is not { } editor) return;
        if (change.Property == IsFocusedProperty && !editor.IsFocused)
        {
            int focusVersion = _filterVersion;
            Dispatcher.UIThread.Post(() =>
            {
                if (focusVersion == _filterVersion && HasEditableFilter && _filterEditing && !IsKeyboardFocusWithin)
                    FinishFilteredEdit(null,false);
            });
            return;
        }
        if (change.Property != NativeTextBox.TextProperty || !CanHandleEditorInput) return;
        if (string.Equals(editor.Text, Text, StringComparison.Ordinal))
        {
            // The stock one-way link can echo the committed value, but reaching it
            // by retyping also ends an active draft. Clear the old query immediately
            // so an Enter on this input cycle cannot pick a stale suggestion.
            if (_filterEditing) ResetFilteredDraft(false, moveCaret: false);
            return;
        }

        _filterEditing = true;
        _filterDraft = editor.Text ?? "";
        int version = ++_filterVersion;
        // Wait for the TextBox to finish the keystroke or IME text commit (including
        // its selection update). Preedit does not change the native Text property.
        Dispatcher.UIThread.Post(() =>
        {
            if (version == _filterVersion && HasEditableFilter && _filterEditing && CanHandleEditorInput)
                RefreshEditableFilter(true);
        });
    }

    private void FilterPopupClosed()
    {
        if (HasEditableFilter && !_filterSettling && _filterEditing && !_filterNoResults)
            FinishFilteredEdit(null,false);
    }

    private bool HandleFilteredKey(KeyEventArgs e)
    {
        if (!HasEditableFilter) return false;
        if (e.Key == Key.Tab && (e.KeyModifiers == KeyModifiers.None || e.KeyModifiers == KeyModifiers.Shift))
        {
            if (_filterEditing || IsDropDownOpen) FinishFilteredEdit(null,false);
            return true; // Leave it unhandled for native focus traversal.
        }
        if (e.KeyModifiers != KeyModifiers.None) return false;
        if (e.Key is Key.Back or Key.Delete) return true; // Native TextBox owns the text edit.
        if (e.Key == Key.Escape && (_filterEditing || IsDropDownOpen))
        {
            FinishFilteredEdit(null,true);
            e.Handled = true;
            return true;
        }
        if (e.Key == Key.Enter && IsDropDownOpen)
        {
            RefreshEditableFilter(false,preserveHighlight:true);
            if (_editableHighlight >= 0) FinishFilteredEdit(_editableHighlight,false);
            e.Handled = true;
            return true;
        }
        if (e.Key is not (Key.Down or Key.Up or Key.PageDown or Key.PageUp)) return false;

        if (!IsDropDownOpen)
        {
            if (e.Key != Key.PageUp)
            {
                RefreshEditableFilter(false);
                SetCurrentValue(IsDropDownOpenProperty,_filterMatches.Length > 0);
            }
        }
        else if (_filterMatches.Length > 0)
        {
            int position = Array.BinarySearch(_filterMatches,_editableHighlight);
            int step = e.Key is Key.Down or Key.PageDown ? 1 : -1;
            int jumps = e.Key is Key.PageDown or Key.PageUp ? 5 : 1;
            if (position < 0) position = step > 0 ? -1 : 0;
            position = ((position + step*jumps) % _filterMatches.Length + _filterMatches.Length) % _filterMatches.Length;
            SetFilteredHighlight(_filterMatches[position],true);
        }
        e.Handled = true;
        return true;
    }

    private void FinishFilteredEdit(int? commit, bool selectAll)
    {
        _filterSettling = true;
        try
        {
            if (commit is int index && (uint)index < (uint)ItemCount && FilterAccepts(Items[index]))
                SelectedIndex = index;
            ResetFilteredDraft(selectAll);
        }
        finally { _filterSettling = false; }
    }

    private void ResetFilteredDraft(bool selectAll, bool moveCaret = true)
    {
        _filterVersion++;
        _filterEditing = false;
        _filterNoResults = false;
        _filterDraft = "";
        _filterHighlightedItem = null;
        SetCurrentValue(IsDropDownOpenProperty,false);
        _filterSync = true;
        try
        {
            if (_editor is { } editor)
            {
                editor.SetCurrentValue(NativeTextBox.TextProperty,Text);
                if (selectAll) editor.SelectAll();
                else if (moveCaret) MoveEditableCaretToEnd();
            }
        }
        finally { _filterSync = false; }
    }
}
