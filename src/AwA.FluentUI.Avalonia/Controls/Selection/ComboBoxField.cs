using System;
using global::Avalonia;
using global::Avalonia.Automation;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Layout;
using NativeComboBox = global::Avalonia.Controls.ComboBox;

namespace AwA.FluentUI.Avalonia;

/// <summary>
/// Pairs an Avalonia ComboBox with a label while keeping selection and focus on the picker.
/// Configure items, selection, and editable text through <see cref="Picker"/>.
/// </summary>
public sealed class ComboBoxField : StackPanel
{
    public static readonly StyledProperty<object?> HeaderProperty =
        AvaloniaProperty.Register<ComboBoxField, object?>(nameof(Header));

    public static readonly StyledProperty<IDataTemplate?> HeaderTemplateProperty =
        AvaloniaProperty.Register<ComboBoxField, IDataTemplate?>(nameof(HeaderTemplate));

    private readonly Label _headerLabel;

    public ComboBoxField() : this(new ComboBox()) { }

    public ComboBoxField(NativeComboBox picker)
    {
        ArgumentNullException.ThrowIfNull(picker);
        Picker = picker;
        Orientation = Orientation.Vertical;
        Spacing = 4;
        Classes.Add("aw-fluent-combo-box-field");
        _headerLabel = new Label { Target = picker, IsVisible = false, Padding = new Thickness(0) };
        _headerLabel.Classes.Add("aw-fluent-field-header");
        Children.Add(_headerLabel);
        Children.Add(picker);
    }

    /// <summary>The actual retained picker; no selection value is mirrored or projected.</summary>
    public NativeComboBox Picker { get; }

    public object? Header
    {
        get => GetValue(HeaderProperty);
        set => SetValue(HeaderProperty, value);
    }

    public IDataTemplate? HeaderTemplate
    {
        get => GetValue(HeaderTemplateProperty);
        set => SetValue(HeaderTemplateProperty, value);
    }

    protected override Type StyleKeyOverride => typeof(StackPanel);

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (_headerLabel is not { } label)
            return;

        if (change.Property == HeaderProperty)
        {
            label.Content = Header;
            label.IsVisible = Header is not null;
            var existing = AutomationProperties.GetLabeledBy(Picker);
            if (label.IsVisible && existing is null)
                AutomationProperties.SetLabeledBy(Picker, label);
            else if (!label.IsVisible && ReferenceEquals(existing, label))
                Picker.ClearValue(AutomationProperties.LabeledByProperty);
        }
        else if (change.Property == HeaderTemplateProperty)
        {
            label.ContentTemplate = HeaderTemplate;
        }
    }
}
