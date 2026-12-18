using AwAUI.UI;

namespace AwA.FluentUI.Gallery;

/// <summary>The production link and checkbox with no destination, for local-only visual verification.</summary>
internal sealed class HyperlinkAcceptanceFixture : Component
{
    private readonly State<bool> _disabled = new(false);

    protected override Node Build() => new Div
    {
        Style = "position:relative;width:240px;height:104px",
        Children =
        [
            new AwA.FluentUI.HyperlinkButton("Microsoft home page")
            {
                IsEnabled = !_disabled.Value,
                AriaLabel = "Microsoft home page",
            },
            new AwA.FluentUI.CheckBox
            {
                Content = "Disable hyperlink button",
                IsChecked = _disabled.Value,
                IsCheckedChanged = value => _disabled.Value = value == true,
                Style = "position:absolute;left:0;top:68px",
            },
        ],
    };
}
