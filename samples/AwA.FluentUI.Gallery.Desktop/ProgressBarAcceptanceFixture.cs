using AwAUI.UI;

namespace AwA.FluentUI.Gallery;

internal sealed class ProgressBarAcceptanceFixture : Component
{
    readonly State<int> _status = new(0);
    readonly State<double> _value = new(0);

    static Div Host(string name, ProgressBar bar) => new()
    {
        AriaLabel = name, Role = Role.Region, Style = "width:130px;height:3px;flex:0 0 auto;",
        Children = [bar],
    };

    protected override Node Build() => new Div
    {
        Style = "display:flex;flex-direction:column;gap:20px;",
        Children =
        [
            new Div
            {
                Style = "display:flex;gap:12px;align-items:center;",
                Children =
                [
                    Host("Indeterminate Bar Fixture", new ProgressBar { IsIndeterminate = true, ShowPaused = _status.Value == 1, ShowError = _status.Value == 2 }),
                    new Button("Run Bar") { OnClick = _ => _status.Value = 0 },
                    new Button("Pause Bar") { OnClick = _ => _status.Value = 1 },
                    new Button("Error Bar") { OnClick = _ => _status.Value = 2 },
                ],
            },
            new Div
            {
                Style = "display:flex;gap:12px;align-items:center;",
                Children =
                [
                    Host("Determinate Bar Fixture", new ProgressBar { Value = _value.Value }),
                    new Button("Set Bar 55") { OnClick = _ => _value.Value = 55 },
                    new Button("Set Bar 25") { OnClick = _ => _value.Value = 25 },
                ],
            },
        ],
    };
}
