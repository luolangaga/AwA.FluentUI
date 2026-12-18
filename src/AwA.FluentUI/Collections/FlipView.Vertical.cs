using System;
using AwAUI.Controls.Primitives;
using AwAUI.UI;
using UiButton = AwAUI.UI.Button;
using UiText = AwAUI.UI.Text;

namespace AwA.FluentUI;

public sealed partial class FlipView
{
    private readonly string _verticalId = "fl-flip-" + Guid.NewGuid().ToString("N");

    private Node BuildVertical(NodeList slides, int index, AttributeDictionary attributes)
    {
        int count = slides.Count;
        UseEffect(() => (Action)ClearVerticalDrag, IsEnabled, index, count);
        var track = new Div
        {
            Ref = _verticalTrack,
            Class = "fl-flip-vertical-track",
            Style = FormattableString.Invariant($"transform:translateY(-{100.0 * index}%);"),
            Attributes = { ["part"] = "track" }
        };
        for (int i = 0; i < count; i++)
        {
            bool current = i == index;
            track.Children.Add(new Div
            {
                Id = $"{_verticalId}-{i}",
                Class = "fl-flip-vertical-slide",
                Role = Role.Group,
                AriaLabel = FormattableString.Invariant($"{i + 1} of {count}"),
                Attributes =
                {
                    ["part"] = "slide",
                    ["aria-roledescription"] = "slide",
                    ["aria-hidden"] = current ? null : "true",
                    ["inert"] = current ? null : "",
                },
                Children = [slides[i]]
            });
        }
        var viewport = new Div
        {
            Class = "fl-flip-vertical-viewport",
            OnPointerDown = e => BeginVerticalDrag(e, count),
            OnPointerMove = e => MoveVerticalDrag(e, index, count),
            OnPointerUp = e => EndVerticalDrag(e, index, count, cancelled: false),
            OnPointerCancel = e => EndVerticalDrag(e, index, count, cancelled: true),
            OnPointerLeave = e =>
            {
                if (_verticalCandidate == e.PointerId && ReferenceEquals(e.Target, e.CurrentTarget))
                    _verticalCandidate = null;
            },
            OnClickCapture = e =>
            {
                if (_verticalSuppressClick != e.PointerId) return;
                _verticalSuppressClick = null;
                e.PreventDefault();
                e.StopImmediatePropagation();
            },
            Attributes = { ["part"] = "viewport" },
            Children = [track]
        };
        var region = new Div
        {
            Id = Id, Class = $"fl-flip fl-flip-vertical {Class}", Style = Style, Ref = Ref, AriaLabel = AriaLabel,
            Role = Role.Region,
            Attributes =
            {
                ["part"] = "region", ["data-orientation"] = "vertical",
                ["aria-roledescription"] = "carousel", ["aria-disabled"] = IsEnabled ? null : "true",
            },
            Children = [viewport]
        };
        if (ShowNavigation && count > 1)
        {
            region.Children.Add(Nav("previous", "\uEDDB", index - 1, count, index));
            region.Children.Add(Nav("next", "\uEDDC", index + 1, count, index));
        }
        if (ShowIndicators && count > 1)
        {
            var dots = new Div { Class = "fl-flip-vertical-indicators", Attributes = { ["part"] = "indicators" } };
            for (int i = 0; i < count; i++)
            {
                int target = i;
                var dot = new UiButton
                {
                    Disabled = !IsEnabled,
                    Class = "fl-flip-vertical-dot",
                    AriaLabel = FormattableString.Invariant($"Go to slide {target + 1}"),
                    Attributes =
                    {
                        ["part"] = "indicator",
                        ["aria-controls"] = $"{_verticalId}-{target}",
                        ["aria-pressed"] = target == index ? "true" : "false",
                    },
                    OnClick = e => { if (!e.DefaultPrevented && IsEnabled && target != index) _selected.Set(target); }
                };
                dots.Children.Add(dot);
            }
            region.Children.Add(dots);
        }
        region.MergeAttributes(attributes);
        return region;
    }

    private Node Nav(string part, string glyph, int destination, int count, int index) => new UiButton
    {
        Class = "aw-carousel-nav",
        Disabled = !IsEnabled || (!IsLooping && (destination < 0 || destination >= count)),
        AriaLabel = part == "previous" ? "\u4e0a\u4e00\u9875" : "\u4e0b\u4e00\u9875",
        Attributes = { ["part"] = part },
        Children = [new UiText(glyph)],
        OnClick = e =>
        {
            if (!IsEnabled || e.DefaultPrevented) return;
            int next = IsLooping ? (destination + count) % count : Math.Clamp(destination, 0, count - 1);
            if (next != index) _selected.Set(next);
        },
    };
}

