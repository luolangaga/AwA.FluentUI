using AwAUI.UI;

namespace AwA.FluentUI.Gallery;

internal sealed class RepeatAcceptanceFixture : Component
{
    private readonly State<bool> _disabled = new(false);
    private readonly State<int> _count = new(0);

    protected override Node Build() => new Div
    {
        Style = "position:relative;width:256px;height:104px",
        Children =
        [
            new Div
            {
                Style = "display:flex;gap:8px;align-items:center",
                Children =
                [
                    new AwA.FluentUI.RepeatButton("Click and hold", _ => _count.Value++)
                    {
                        IsEnabled = !_disabled.Value,
                        AriaLabel = "Click and hold",
                    },
                    new Div
                    {
                        Style = "font-size:14px",
                        Attributes = { ["aria-live"] = "polite" },
                        Children = [new Text(_count.Value == 0 ? "" : $"Number of clicks: {_count.Value}")],
                    },
                ],
            },
            new AwA.FluentUI.CheckBox
            {
                Content = "Disable RepeatButton",
                IsChecked = _disabled.Value,
                IsCheckedChanged = value => _disabled.Value = value == true,
                Style = "position:absolute;left:0;top:68px",
            },
        ],
    };
}
