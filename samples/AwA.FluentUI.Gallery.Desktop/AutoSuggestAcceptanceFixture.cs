using AwAUI.UI;

namespace AwA.FluentUI.Gallery;

internal sealed class AutoSuggestAcceptanceFixture(bool query) : Component
{
    protected override Node Build() => new Div
    {
        Style = "position:relative;width:300px;height:206px;",
        Children =
        [
            new AwA.FluentUI.AutoSuggestBox
            {
                AriaLabel = "Basic AutoSuggestBox fixture",
                Style = "width:300px;",
                PlaceholderText = query ? "Type a control name" : null,
                QueryIcon = query ? "Find" : null,
                ItemsSource = query ? ["ToggleSplitButton", "SplitView", "SplitButton"] : ["Foldex", "Scottish Fold"],
                ItemFilter = (item, query) => (item?.ToString() ?? "").Contains(query, StringComparison.OrdinalIgnoreCase),
            },
            new AwA.FluentUI.Button(query ? "Type Split into fixture" : "Type Fold into fixture")
            {
                Style = "position:absolute;top:174px;left:0;",
                OnClick = _ =>
                {
                    if (Root is not { } root || FindEditor(root.RootElement) is not { } input) return;
                    input.Focus();
                    input.SelectAll();
                    root.Input.DispatchTextInput(query ? "Split" : "Fold");
                },
            },
        ],
    };

    private static InputElement? FindEditor(Element node)
    {
        if (node is InputElement input) return input;
        foreach (var child in node.Children)
            if (FindEditor(child) is { } result) return result;
        return null;
    }
}