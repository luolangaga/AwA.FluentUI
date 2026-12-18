using AwAUI.UI;

namespace AwA.FluentUI.Gallery;

internal sealed class InfoBadgeAcceptanceFixture : Component
{
    static readonly string[] Portraits = ["", "", "", ""];
    static readonly string[] Backgrounds = ["#0078D4", "#8A8A8A", "#0F7B0F", "#C42B1C"];
    readonly State<int> _state = new(0);

    protected override Node Build()
    {
        int style = _state.Value;
        var background = Backgrounds[style];
        return new Div
        {
            Style = "position:relative;width:240px;height:110px;",
            Children =
            [
                new Div
                {
                    AriaLabel = "Badge row fixture",
                    Style = "display:flex;flex-direction:row;align-items:center;gap:20px;height:16px;width:max-content;",
                    Children =
                    [
                        new AwA.FluentUI.InfoBadge { IconSource = Portraits[style], Background = background, AriaLabel = "Fixture icon badge" },
                        new AwA.FluentUI.InfoBadge(10) { Background = background, AriaLabel = "Fixture value badge" },
                        new AwA.FluentUI.InfoBadge { Background = background, AriaLabel = "Fixture dot badge" },
                    ],
                },
                new AwA.FluentUI.Button("Fixture cycle badge")
                {
                    OnClick = _ => _state.Value = (_state.Peek() + 1) % Backgrounds.Length,
                    Style = "position:absolute;left:0;top:64px;",
                },
            ],
        };
    }
}
