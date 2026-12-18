using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Layout;
using Avalonia.Threading;

namespace AwA.FluentUI.Avalonia;

/// <summary>A lazy or retained content branch for <see cref="SwitchPresenter"/>.</summary>
public sealed class Case : AvaloniaObject
{
    public static readonly StyledProperty<object?> ValueProperty = AvaloniaProperty.Register<Case, object?>(nameof(Value));
    public static readonly StyledProperty<object?> ContentProperty = AvaloniaProperty.Register<Case, object?>(nameof(Content));
    public static readonly StyledProperty<IDataTemplate?> ContentTemplateProperty =
        AvaloniaProperty.Register<Case, IDataTemplate?>(nameof(ContentTemplate));
    public static readonly StyledProperty<bool> IsDefaultProperty = AvaloniaProperty.Register<Case, bool>(nameof(IsDefault));
    public static readonly StyledProperty<Func<object?>?> CreateContentProperty =
        AvaloniaProperty.Register<Case, Func<object?>?>(nameof(CreateContent));

    public Case() { }
    public Case(object? value, object? content = null) => (Value, Content) = (value, content);

    public object? Value { get => GetValue(ValueProperty); set => SetValue(ValueProperty, value); }
    public object? Content { get => GetValue(ContentProperty); set => SetValue(ContentProperty, value); }
    public IDataTemplate? ContentTemplate { get => GetValue(ContentTemplateProperty); set => SetValue(ContentTemplateProperty, value); }
    public bool IsDefault { get => GetValue(IsDefaultProperty); set => SetValue(IsDefaultProperty, value); }

    /// <summary>Builds a fresh view on activation. A directly supplied Control is instead reused.</summary>
    public Func<object?>? CreateContent { get => GetValue(CreateContentProperty); set => SetValue(CreateContentProperty, value); }
}

/// <summary>Mounts only the first matching case, otherwise the first default case.</summary>
public sealed class SwitchPresenter : TemplatedControl
{
    public static readonly StyledProperty<object?> ValueProperty =
        AvaloniaProperty.Register<SwitchPresenter, object?>(nameof(Value));
    public static readonly StyledProperty<IReadOnlyList<Case>> SwitchCasesProperty =
        AvaloniaProperty.Register<SwitchPresenter, IReadOnlyList<Case>>(nameof(SwitchCases), Array.Empty<Case>(),
            validate: value => value is not null);
    public static readonly StyledProperty<Func<object?, object?, bool>?> CompareProperty =
        AvaloniaProperty.Register<SwitchPresenter, Func<object?, object?, bool>?>(nameof(Compare));
    public static readonly DirectProperty<SwitchPresenter, Case?> CurrentCaseProperty =
        AvaloniaProperty.RegisterDirect<SwitchPresenter, Case?>(nameof(CurrentCase), control => control.CurrentCase);

    private static readonly IControlTemplate SwitchTemplate = new FuncControlTemplate<SwitchPresenter>((owner, scope) =>
    {
        var presenter = new ContentPresenter
        {
            Name = "PART_SwitchContent", HorizontalContentAlignment = HorizontalAlignment.Stretch,
            VerticalContentAlignment = VerticalAlignment.Stretch,
            [!ContentPresenter.PaddingProperty] = owner[!PaddingProperty],
        };
        scope.Register(presenter.Name!, presenter);
        return presenter;
    });

    private readonly HashSet<Case> _observed = new(ReferenceEqualityComparer.Instance);
    private INotifyCollectionChanged? _observable;
    private ContentPresenter? _host;
    private Case? _currentCase;
    private bool _attached;

    static SwitchPresenter() => TemplateProperty.OverrideDefaultValue<SwitchPresenter>(SwitchTemplate);

    public SwitchPresenter()
    {
        AttachedToVisualTree += (_, _) => { _attached = true; WatchCases(); SelectCase(); };
        DetachedFromVisualTree += (_, _) => { _attached = false; WatchCases(); };
    }

    public SwitchPresenter(params Case[] cases) : this() => SwitchCases = cases;

    public object? Value { get => GetValue(ValueProperty); set => SetValue(ValueProperty, value); }
    public IReadOnlyList<Case> SwitchCases { get => GetValue(SwitchCasesProperty); set => SetValue(SwitchCasesProperty, value); }
    public Func<object?, object?, bool>? Compare { get => GetValue(CompareProperty); set => SetValue(CompareProperty, value); }
    public Case? CurrentCase => _currentCase;

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        if (_host is not null) _host.Content = null;
        base.OnApplyTemplate(e);
        _host = e.NameScope.Find<ContentPresenter>("PART_SwitchContent");
        SelectCase(refresh: true);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (e.Property == SwitchCasesProperty)
        {
            WatchCases();
            SelectCase();
        }
        else if (e.Property == ValueProperty || e.Property == CompareProperty) SelectCase();
    }

    private void WatchCases()
    {
        if (_observable is not null) _observable.CollectionChanged -= CollectionChanged;
        foreach (var item in _observed) item.PropertyChanged -= CaseChanged;
        _observable = null;
        _observed.Clear();
        if (!_attached) return;
        _observable = SwitchCases as INotifyCollectionChanged;
        if (_observable is not null) _observable.CollectionChanged += CollectionChanged;
        foreach (var item in SwitchCases)
            if (item is not null && _observed.Add(item)) item.PropertyChanged += CaseChanged;
    }

    private void CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (!Dispatcher.UIThread.CheckAccess())
        {
            Dispatcher.UIThread.Post(() => { if (ReferenceEquals(sender, _observable)) CollectionChanged(sender, e); });
            return;
        }
        WatchCases();
        SelectCase();
    }

    private void CaseChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == Case.ValueProperty || e.Property == Case.IsDefaultProperty) SelectCase();
        else if (ReferenceEquals(sender, CurrentCase) &&
            (e.Property == Case.ContentProperty || e.Property == Case.CreateContentProperty ||
             e.Property == Case.ContentTemplateProperty)) Mount();
    }

    private void SelectCase(bool refresh = false)
    {
        Case? active = null, fallback = null;
        foreach (var item in SwitchCases)
        {
            if (item is null) continue;
            if (item.IsDefault) { fallback ??= item; continue; }
            if (Compare?.Invoke(Value, item.Value) ?? Equals(Value, item.Value))
            {
                active = item;
                break;
            }
        }
        if (SetAndRaise(CurrentCaseProperty, ref _currentCase, active ?? fallback) || refresh)
            Mount();
    }

    private void Mount()
    {
        if (_host is not { } host) return;
        var active = CurrentCase;
        var content = active?.CreateContent is { } create ? create() : active?.Content;
        host.Content = null;
        host.ContentTemplate = active?.ContentTemplate;
        host.Content = content;
    }
}
