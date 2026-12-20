using System.Windows;
// UseWindowsForms puts System.Windows.Forms in the implicit usings, so these names collide
using Application = System.Windows.Application;
using FlowDirection = System.Windows.FlowDirection;

namespace OverTranslate.Services;

/// <summary>
/// Which way the interface reads, applied to every window from here and nowhere else.
/// </summary>
/// <remarks>
/// <para>A window follows the interface direction unless it states its own <c>FlowDirection</c>.
/// Nothing has to opt in: <see cref="Apply"/> sets the windows already open, and a class handler on
/// <see cref="FrameworkElement.LoadedEvent"/> sets each window opened after it. Inside a window,
/// <c>FlowDirection</c> is inherited, so pages, controls, popups and menus follow their window.</para>
///
/// <para>The opt-out is for windows laid out in screen coordinates over another application — the
/// capture overlay, the realtime blocks, the region selection. Mirroring one of those mirrors its
/// geometry, not just its text. They keep their direction by writing <c>FlowDirection="LeftToRight"</c>
/// on the window, which is also what tells a reader of the XAML that the window was decided on. The
/// translated text they draw already takes its own direction from <see cref="Layout.TextDirection"/>.</para>
///
/// <para>The direction is put with <see cref="DependencyObject.SetCurrentValue"/>, never as a local
/// value, so a value the window was given itself is still told apart from one put here after any
/// number of language switches.</para>
/// </remarks>
public static class InterfaceDirection
{
    /// <summary>Interface languages written right to left.</summary>
    private static readonly HashSet<string> RightToLeftLanguages =
        new(StringComparer.OrdinalIgnoreCase) { LocalizationService.Arabic };

    private static FlowDirection _current = FlowDirection.LeftToRight;
    private static bool _handlerRegistered;

    /// <summary>Whether the interface in <paramref name="language"/> reads right to left.</summary>
    public static bool IsRightToLeft(string? language) =>
        !string.IsNullOrEmpty(language) && RightToLeftLanguages.Contains(language);

    /// <summary>The direction for <paramref name="language"/>.</summary>
    public static FlowDirection For(string? language) =>
        IsRightToLeft(language) ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;

    /// <summary>
    /// Whether <paramref name="window"/> states its own direction and is left alone here.
    /// </summary>
    /// <remarks>
    /// Any value that does not come from the property's default — XAML, code, a style — counts.
    /// A value put by <see cref="Apply"/> does not change the base source, so it never counts.
    /// </remarks>
    public static bool KeepsOwnDirection(Window window) =>
        DependencyPropertyHelper.GetValueSource(window, FrameworkElement.FlowDirectionProperty)
            .BaseValueSource is not (BaseValueSource.Default or BaseValueSource.Inherited);

    /// <summary>
    /// Puts the interface in <paramref name="language"/>'s direction: every window open now, and
    /// every window opened later. Called by <see cref="LocalizationService.Apply"/>.
    /// </summary>
    public static void Apply(string language)
    {
        _current = For(language);

        if (!_handlerRegistered)
        {
            _handlerRegistered = true;
            EventManager.RegisterClassHandler(typeof(Window), FrameworkElement.LoadedEvent,
                new RoutedEventHandler((sender, _) =>
                {
                    if (sender is Window window) Follow(window);
                }));
        }

        foreach (Window window in Application.Current.Windows)
            Follow(window);
    }

    private static void Follow(Window window)
    {
        if (KeepsOwnDirection(window)) return;
        if (window.FlowDirection != _current)
            window.SetCurrentValue(FrameworkElement.FlowDirectionProperty, _current);
    }
}
