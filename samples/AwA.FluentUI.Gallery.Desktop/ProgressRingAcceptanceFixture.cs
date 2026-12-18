using AwAUI.UI;

namespace AwA.FluentUI.Gallery;

internal sealed class ProgressRingAcceptanceFixture : Component
{
    readonly State<bool> _active = new(false);
    readonly State<double> _value = new(0);
    IDisposable? _retarget;

    void Set(double value)
    {
        _retarget?.Dispose();
        _retarget = null;
        _value.Value = value;
    }

    void Retarget()
    {
        Set(90);
        _retarget = Root?.Clock?.Schedule(TimeSpan.FromMilliseconds(160), () => Set(45));
    }

    protected override void OnUnmount() => _retarget?.Dispose();

    static Div Ring(string name, ProgressRing ring) => new()
    {
        AriaLabel = name, Role = Role.Region, Style = "width:60px;height:60px;",
        Children = [ring],
    };

    protected override Node Build() => new Div
    {
        Style = "display:flex;flex-direction:column;gap:28px;",
        Children =
        [
            new Div
            {
                Style = "display:flex;flex-direction:row;gap:18px;align-items:center;",
                Children =
                [
                    Ring("Indeterminate Ring Fixture", new ProgressRing { Diameter = 60, IsActive = _active.Value }),
                    new AwA.FluentUI.Button("Start Ring") { OnClick = _ => _active.Value = !_active.Peek() },
                ],
            },
            new Div
            {
                Style = "display:flex;flex-direction:row;gap:18px;align-items:center;",
                Children =
                [
                    Ring("Determinate Ring Fixture", new ProgressRing { Diameter = 60, IsIndeterminate = false, Value = _value.Value }),
                    new AwA.FluentUI.Button("Set Ring 55") { OnClick = _ => Set(55) },
                    new AwA.FluentUI.Button("Set Ring 25") { OnClick = _ => Set(25) },
                ],
            },
            new Div
            {
                Style = "display:flex;flex-direction:row;gap:12px;align-items:center;",
                Children =
                [
                    new AwA.FluentUI.Button("Reset Ring") { OnClick = _ => Set(0) },
                    new AwA.FluentUI.Button("Set Ring 45") { OnClick = _ => Set(45) },
                    new AwA.FluentUI.Button("Retarget Ring") { OnClick = _ => Retarget() },
                ],
            },
        ],
    };
}
