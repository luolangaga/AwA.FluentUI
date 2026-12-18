using AwAUI.UI;

namespace AwA.FluentUI.Gallery;

internal sealed class TabViewAcceptanceFixture : Component
{
    readonly TabView _tabs = new(
        new TabViewItem("Document 0", new AwAUI.UI.Text("Contents A"), "\uE8A5"),
        new TabViewItem("Document 1", new AwAUI.UI.Text("Contents B"), "\uE8A5"),
        new TabViewItem("Document 2", new AwAUI.UI.Text("Contents C"), "\uE8A5"));

    public TabViewAcceptanceFixture() => _tabs.AddTabButtonClick = AddGeneratedTab;
    int _nextNumber = 3;

    void AddGeneratedTab()
    {
        // Match the native Gallery handler: adding a page in the sample
        // does not select it. Public TabView.AddTab keeps its own policy.
        int current = _tabs.SelectedIndex;
        var number = _nextNumber++;
        _tabs.TabItems.Add(new TabViewItem($"Document {number}", new AwAUI.UI.Text($"Contents {number}"), "\uE8A5"));
        _tabs.SelectedIndex = current;
    }

    protected override Node Build() => new Div
    {
        AriaLabel = "Tab View Fixture", Role = Role.Region,
        Style = "position:relative;width:1045px;height:214px;background:#f3f3f3;",
        Children =
        [
            _tabs,
            new Button("Select Tab 1 Fixture") { Style = "position:absolute;top:148px;left:12px;", OnClick = _ => _tabs.SelectedIndex = 1 },
            new Button("Select Tab 2 Fixture") { Style = "position:absolute;top:148px;left:178px;", OnClick = _ => _tabs.SelectedIndex = 2 },
        ],
    };
}
