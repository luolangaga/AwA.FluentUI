using System;
using System.Linq;
using AwAUI.Platform;
using AwAUI.UI;

namespace AwA.FluentUI;

/// <summary>Feeds the pointer state of the shared WinUI small-chevron artwork.</summary>
internal static class SmallChevronMotion
{
    internal static void Wire(AttributeDictionary attributes, bool enabled, string? triggerPart = null, bool queueEarlyRelease = false)
    {
        void Listen(string name, Action<PointerEvent> handler)
        {
            var original = attributes.TryGetValue(name, out var callback) ? callback as Action<PointerEvent> : null;
            attributes[name] = (Action<PointerEvent>)(e => { original?.Invoke(e); if (!e.DefaultPrevented) handler(e); });
        }


        const string phase = "data-fw-chevron-phase";
        const string downSegment = "data-fw-chevron-down-segment";
        static bool IsIndicator(AnimationEvent e) => e.Target is { } indicator && e.CurrentTarget is { } trigger &&
            ReferenceEquals(indicator.Parent, trigger) &&
            indicator.ClassName.Split(' ', StringSplitOptions.RemoveEmptyEntries).Contains("aw-combobox-indicator", StringComparer.Ordinal);

        if (queueEarlyRelease)
        {
            void ListenAnimation(string name, Action<AnimationEvent> handler)
            {
                var original = attributes.TryGetValue(name, out var callback) ? callback as Action<AnimationEvent> : null;
                attributes[name] = (Action<AnimationEvent>)(e => { original?.Invoke(e); handler(e); });
            }
            ListenAnimation("onanimationstart", e =>
            {
                if (e.AnimationName == "fw-combo-chevron-down" && IsIndicator(e) &&
                    e.CurrentTarget is { } target && target.GetAttributeOverride(phase) == "press")
                    target.SetAttributeOverride(downSegment, "running");
            });
            ListenAnimation("onanimationend", e =>
            {
                if (!IsIndicator(e) || e.CurrentTarget is not { } target) return;
                if (e.AnimationName == "fw-combo-chevron-down" && target.GetAttributeOverride(phase) == "press")
                {
                    if (target.GetAttributeOverride(downSegment) == "queued")
                    {
                        target.SetAttributeOverride(downSegment, null);
                        target.SetAttributeOverride(phase, "release");
                    }
                    else target.SetAttributeOverride(downSegment, "complete");
                }
                else if (e.AnimationName == "fw-combo-chevron-up" && target.GetAttributeOverride(phase) == "release")
                    target.SetAttributeOverride(phase, null);
            });
            ListenAnimation("onanimationcancel", e =>
            {
                if (e.AnimationName == "fw-combo-chevron-down" && IsIndicator(e) &&
                    e.CurrentTarget is { } target && target.GetAttributeOverride(phase) == "press")
                {
                    target.SetAttributeOverride(downSegment, null);
                    target.SetAttributeOverride(phase, null);
                }
            });
        }


        Listen("onpointerdown", e =>
        {
            if (!enabled || !e.IsPrimary || e.Button is not (PointerButtons.Left or PointerButtons.None) ||
                e.CurrentTarget is not { } target) return;
            if (triggerPart is not null)
            {
                // MenuFlyout exposes the wrapper as the control root; do not animate the
                // indicator when a portaled menu item is the source of the pointer press.
                bool isTrigger = false;
                for (Element? from = e.Target; from is not null && from != target; from = from.Parent)
                    if (from.GetAttribute("part") == triggerPart) { isTrigger = true; break; }
                if (!isTrigger) return;
            }
            if (queueEarlyRelease)
            {
                if (target.GetAttributeOverride(phase) == "press")
                {
                    if (target.GetAttributeOverride(downSegment) == "queued")
                        target.SetAttributeOverride(downSegment, "running");
                    return;
                }
                target.SetAttributeOverride(downSegment, null);
            }
            target.SetAttributeOverride(phase, "press");
        });

        void Release(PointerEvent e)
        {
            if (!e.IsPrimary || e.CurrentTarget is not { } target || target.GetAttributeOverride(phase) != "press") return;
            if (!queueEarlyRelease)
            {
                target.SetAttributeOverride(phase, "release");
                return;
            }
            // WinUI queues a release while the down marker is playing. Before a
            // frame has started (or with reduced motion), there is nothing to replay.
            switch (target.GetAttributeOverride(downSegment))
            {
                case "running":
                    target.SetAttributeOverride(downSegment, "queued");
                    break;
                case "queued":
                    break;
                case "complete":
                    target.SetAttributeOverride(downSegment, null);
                    target.SetAttributeOverride(phase, "release");
                    break;
                default:
                    target.SetAttributeOverride(phase, null);
                    break;
            }
        }

        Listen("onpointerup", Release);
        Listen("onpointercancel", Release);
        Listen("onpointerleave", Release);
    }
}
