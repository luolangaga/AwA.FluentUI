using AwAUI.UI;

namespace AwA.FluentUI;

/// <summary>Describes the effect a <see cref="Frame"/> plays when it navigates.</summary>
public abstract record NavigationTransitionInfo
{
    internal abstract NavigationTransition ToFrameTransition();
}

/// <summary>The default fade and slide used when a page first appears.</summary>
public sealed record EntranceNavigationTransitionInfo : NavigationTransitionInfo
{
    internal override NavigationTransition ToFrameTransition() => NavigationTransition.Entrance;
}

/// <summary>Used when moving into a detail page.</summary>
public sealed record DrillInNavigationTransitionInfo : NavigationTransitionInfo
{
    internal override NavigationTransition ToFrameTransition() => NavigationTransition.DrillIn;
}

public enum SlideNavigationTransitionEffect { FromLeft, FromRight, FromBottom }

public sealed record SlideNavigationTransitionInfo : NavigationTransitionInfo
{
    public SlideNavigationTransitionEffect Effect { get; init; } = SlideNavigationTransitionEffect.FromRight;
    internal override NavigationTransition ToFrameTransition() => Effect switch { SlideNavigationTransitionEffect.FromLeft => NavigationTransition.SlideRight, SlideNavigationTransitionEffect.FromBottom => NavigationTransition.SlideUp, _ => NavigationTransition.SlideLeft };
}

/// <summary>Replaces the page without an animation.</summary>
public sealed record SuppressNavigationTransitionInfo : NavigationTransitionInfo
{
    internal override NavigationTransition ToFrameTransition() => NavigationTransition.Suppress;
}

/// <summary>Horizontal turnstile projection.</summary>
public sealed record CommonNavigationTransitionInfo : NavigationTransitionInfo
{
    internal override NavigationTransition ToFrameTransition() => NavigationTransition.Common;
}

/// <summary>Whole-page continuum transition.</summary>
public sealed record ContinuumNavigationTransitionInfo : NavigationTransitionInfo
{
    internal override NavigationTransition ToFrameTransition() => NavigationTransition.Continuum;
}

/// <summary>Applies a theme transition when the hosted content changes.</summary>
public sealed record NavigationThemeTransition : NavigationTransitionInfo
{
    public NavigationTransitionInfo? DefaultNavigationTransitionInfo { get; init; }
    internal override NavigationTransition ToFrameTransition()
        => DefaultNavigationTransitionInfo?.ToFrameTransition() ?? NavigationTransition.Entrance;

    public static NavigationThemeTransition Default { get; } = new();
}

/// <summary>An ordered set of transitions applied to a frame.</summary>
public sealed class TransitionCollection : List<NavigationTransitionInfo>
{
    public TransitionCollection() { }
    public TransitionCollection(IEnumerable<NavigationTransitionInfo> transitions) : base(transitions) { }

    /// <summary>The last transition wins, which mirrors XAML's single-effect frames.</summary>
    public NavigationTransitionInfo? Effective => Count == 0 ? null : this[^1];
}

public static class NavigationTransitionExtensions
{
    public static bool Navigate(this Frame frame, Node page, NavigationTransitionInfo transition)
        => frame.Navigate(page, transition.ToFrameTransition());

    public static bool Navigate(this Frame frame, Node page, TransitionCollection transitions)
        => frame.Navigate(page, transitions.Effective?.ToFrameTransition() ?? NavigationTransition.Entrance);
}
