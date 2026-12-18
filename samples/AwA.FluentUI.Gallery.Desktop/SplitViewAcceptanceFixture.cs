using AwAUI.UI;

namespace AwA.FluentUI.Gallery;

internal sealed class SplitViewAcceptanceFixture : Component
{
    private readonly State<bool> _open = new(true);

    private static Node Row(string label, Symbol symbol) => new Div
    {
        Style = "height:40px;display:flex;align-items:center;gap:24px;padding-left:2px;font-size:14px",
        Children = [new SymbolIcon(symbol), new Text(label)],
    };

    protected override Node Build() => new Div
    {
        Style = "display:flex;flex-direction:column;align-items:flex-start;gap:12px;",
        Children =
        [
            new SplitView
            {
                Style = "width:400px;height:300px;",
                DisplayMode = SplitViewDisplayMode.Inline,
                OpenPaneLength = 256,
                CompactPaneLength = 48,
                IsPaneOpen = _open.Value,
                IsPaneOpenChanged = value => _open.Value = value,
                PaneBackground = "var(--SystemControlBackgroundChromeMediumLowBrush,#F2F2F2)",
                Pane = new Div
                {
                    Style = "display:flex;flex-direction:column;",
                    Children =
                    [
                        new Div { Style = "padding:12px 0 0 60px;font-size:14px;font-weight:600;line-height:19px;", Children = [new Text("PANE CONTENT")] },
                        new Div
                        {
                            Style = "margin-top:12px;",
                            Children = [Row("People", Symbol.People), Row("Globe", Symbol.Globe), Row("Message", Symbol.Message), Row("Mail", Symbol.Mail)],
                        },
                    ],
                },
                Content = new Div
                {
                    Style = "padding:12px;font-size:14px;font-weight:600;line-height:19px;white-space:nowrap;overflow:hidden;",
                    Children = [new Text("SPLITVIEW CONTENT")],
                },
            },
            new ToggleButton("IsPaneOpen") { IsChecked = _open.Value, IsCheckedChanged = value => _open.Value = value == true },
        ],
    };
}
