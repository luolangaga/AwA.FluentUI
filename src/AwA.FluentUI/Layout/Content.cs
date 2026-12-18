using AwAUI.UI;

namespace AwA.FluentUI;

/// <summary>Hosts a native node, text, or data projected by a template.</summary>
public partial class ContentPresenter : LayoutControl
{
    public ContentPresenter(object? content = null) => Content = content;
    public object? Content { get; set; }
    public Func<object, Node>? ContentTemplate { get; set; }
    public NodeList Children { get; set; } = [];

    protected virtual NodeList Present() => Content is { } value
        ? [ContentTemplate?.Invoke(value) ?? Node.From(value)] : Children;

    protected override Node Build() => Box(Present());
}

public sealed partial class Border : LayoutControl
{
    public Border(Node? child = null) => Child = child;
    public Node? Child { get; set; }
    protected override Node Build() => Box([Child]);
}

/// <summary>A native page whose lifetime follows its attachment to the UI tree.</summary>
public partial class Page : ContentPresenter
{
    public Page(object? content = null) : base(content) { }
    public string? Title { get; set; }
    public Action? Loaded { get; set; }
    public Action? Unloaded { get; set; }
    protected override void OnMount() => Loaded?.Invoke();
    protected override void OnUnmount() => Unloaded?.Invoke();

    protected override Node Build()
    {
        var children = Present();
        if (!string.IsNullOrEmpty(Title))
            children = [new AwAUI.UI.Text(Title) { Style = "font-size:20px;font-weight:600;" }, .. children];
        return Box(children, "display:flex;flex-direction:column;gap:12px;");
    }
}

/// <summary>Use Content directly, or override Build to compose a reusable control.</summary>
public partial class UserControl : ContentPresenter
{
    public UserControl(object? content = null) : base(content) { }
    public Func<Node>? RenderContent { get; set; }
    protected override NodeList Present() => RenderContent is { } render ? [render()] : base.Present();
}

public sealed partial class Case : ContentPresenter
{
    public Case(object? value = null, object? content = null) : base(content) => Value = value;
    public object? Value { get; set; }
    public bool IsDefault { get; set; }
    public Func<Node>? CreateContent { get; set; }
    protected override NodeList Present() => CreateContent is { } create ? [create()] : base.Present();
}

/// <summary>Mounts only the first matching case, or the first default when no value matches.</summary>
public sealed partial class SwitchPresenter : LayoutControl
{
    public SwitchPresenter(params Case[] cases) => SwitchCases = cases;
    public object? Value { get; set; }
    public IReadOnlyList<Case> SwitchCases { get; set; }
    public Func<object?, object?, bool>? Compare { get; set; }

    public Case? CurrentCase => SwitchCases.FirstOrDefault(c => !c.IsDefault &&
        (Compare?.Invoke(Value, c.Value) ?? Equals(Value, c.Value)))
        ?? SwitchCases.FirstOrDefault(c => c.IsDefault);

    protected override Node Build()
    {
        if (CurrentCase is not { } active) return Box([]);
        // Distinct branches reset subtree state, even when their content has the same node type.
        return Box([new Fragment([active]) { Key = active.Key ?? (active.IsDefault, active.Value) }]);
    }
}
