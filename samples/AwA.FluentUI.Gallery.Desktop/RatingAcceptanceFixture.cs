using AwAUI.UI;

namespace AwA.FluentUI.Gallery;

internal sealed class RatingAcceptanceFixture : Component
{
    readonly State<double> _rating = new(-1);

    protected override Node Build() => new Div
    {
        Style = "position:relative;width:285px;height:105px;",
        Children =
        [
            new Rating { AriaLabel = "Rating fixture", Caption = "312 ratings", Value = _rating.Value, ValueChanged = value => _rating.Value = value },
            new AwA.FluentUI.Button("Fixture rating 4") { Style = "position:absolute;left:0;top:68px;", OnClick = _ => _rating.Value = 4 },
            new AwA.FluentUI.Button("Fixture rating 2") { Style = "position:absolute;left:94px;top:68px;", OnClick = _ => _rating.Value = 2 },
            new AwA.FluentUI.Button("Fixture clear rating") { Style = "position:absolute;left:188px;top:68px;", OnClick = _ => _rating.Value = -1 },
        ],
    };
}
