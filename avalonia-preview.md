# Avalonia port: verified foundation and remaining work

This is a separate, in-progress native Avalonia library, not a renamed AwAUI library or a completed replacement. The AwA implementation continues independently. See [the migration inventory](avalonia-migration.md) for the complete source API and platform acceptance checklist.

## Build and run (Windows checkout, .NET 10)

- Build: dotnet build AwA.FluentUI.Avalonia.slnx -c Release
- Tests: dotnet test tests/AwA.FluentUI.Avalonia.Tests/AwA.FluentUI.Avalonia.Tests.csproj -c Release
- Gallery: dotnet run --project samples/AwA.FluentUI.Avalonia.Gallery -c Release

The step uses Avalonia 12.1.4 and the available compatible Fluent theme package 12.1.3. The library uses Avalonia controls/properties, not AwAUI.

## First implemented slices

- Windowing: native Avalonia Window with system decorations, normal window commands, and an asynchronous owner-scoped StorageProvider helper. This is not the port of the custom titlebar, mixed-DPI resizing, or the video picker flow yet.
- Choices: native editable/non-editable ComboBox, optional label field, tri-state CheckBox and grouped RadioButton. Selection preserves typed model objects; renderer-specific WinUI dropdown material/timing and all upstream API parity are not yet verified.
- Editors: native text and numeric editing, password masking with clipboard/automation protection, expression parsing, and at least inline numeric spinning. Compact popup styling, culture details, browser IME, and full source API coverage are pending.
- Feedback: native reactive InfoBar with four severity families, action and cancellable close; ProgressBar/ProgressRing with determinate/indeterminate state and explicit reduced motion. Exact WinUI transitions, native accessibility announcements, dark and contrast parity remain open.
- Navigation: TabView/add/close hook, TabViewItem, SelectorBar; complete drag/reorder, responsive label widths, and WinUI keyframes remain open.

## Not yet migrated or accepted

The original catalog includes collections and data grids, calendars and time pickers, menus/dialogs/teaching tips, shell navigation and flyouts, media playback (including the browser and native-child edge cases), custom Windows shell/titlebar, theme/accent system, animated assets, and more. A native-looking equivalent, a sample, or a successful build is not a substitute for matching each public API, behavior, platform, and visual condition.

## Second and third slices verified on the Windows development machine

The Avalonia solution builds Release without warnings. The Gallery includes working examples for date/time selection, native modal and anchored popups, list/tree, suggestions, slider and numeric badge. Native open/save/folder picker helpers use the supplied window and a common per-window overlap guard; no filesystem output is written on the user's behalf. Tests are run on the real Avalonia headless platform, not by reusing AwAUI tests. Modal/popup cancellation, close/reopen, date options, badge states, selection and range tests do not certify all original features, visual parity, native file-dialog UI on each OS, or custom Windows chrome.

Preview 2 adds native editable DataGrid rows/columns, ColorPicker/ColorView/ColorSpectrum, Expander and SplitView, with explicit scopes and tests. It uses Avalonia.Controls.DataGrid 12.1.0 and Avalonia.Controls.ColorPicker 12.1.2 alongside the existing core and theme. The original Avalonia DataGrid upstream is maintained for fixes; this preview uses that native path but does not claim Excel-grade features, full WinUI grid styles, or pixel parity. The palette binds and preserves alpha, and grid commit writes back to the original editable row model.

## Preview 3

Adds original-item NavigationView selection and pane control, a native CommandBar overflow menu, retained StackPanel/WrapPanel/Grid/Canvas/Viewbox adapters and an ItemsRepeater. A bounded scroll host uses Avalonia's native stack virtualization; the optional uniform grid does not virtualize. The Gallery exercises navigation, overflow and a long list. Headless tests verify auto/star Grid geometry, 2,000-row incremental realization through the last row, selecting exact objects with duplicate labels, and native overflow invocation including toggle and disabled state. See [feature acceptance](tools/avalonia-feature-acceptance.md) in the source checkout; these tests do not certify a Windows Snap run or visual equivalence.

Media is still outstanding. Avalonia's packaged MediaPlayer is a [Pro feature](https://docs.avaloniaui.net/controls/media/mediaplayer). VideoLAN's [LibVLCSharp Avalonia host](https://github.com/videolan/libvlcsharp/blob/3.x/src/LibVLCSharp.Avalonia/README.md) is a possible optional desktop backend, but its native child-window airspace can obscure overlays; no license assumption or new runtime dependency has been added. The acceptance gate is a real local video, system picker, advancing playback time, pause/seek, resize/fullscreen, preserved selection on cancel, and every target platform tested separately.

## Preview 4

CalendarView now supports bounded range, multiple ranges, and blackout dates without corrupting prior selection. NavigationView can show real nested items, expand ancestors on selecting a known child, and fall back to a visible parent when a selected branch is collapsed. CommandBar fits commands using native measured sizes and groups ranked commands into a real overflow menu, restoring them at larger widths.

The Windows-only media preview uses the owner window's native file picker and decodes the first video frame with Media Foundation, then presents it through an Avalonia-owned bitmap. The local decoder smoke tool verified frame changes and seek on the project-generated WMV fixtures in both ASCII and Chinese paths. The test suite uses Skia to verify the top and bottom parts of the composited image and the overlay within the same frame. The feature is a still-frame preview, not playback; it does not include audio, play/pause, a playback clock, transport keys or full-screen video. A native dialog opening on each platform and real desktop overlay input remain independent acceptance conditions.

## Preview 5

Adds an original-identity navigation footer, native hierarchical menu surfaces (including checking/radio and context menus), and a native ScrollView with bounded zoom, native extent and focal positioning for an explicit nonvirtualized zoom presenter. The headless suite verifies actual zoomed geometry, choosing from the two navigation lists without dual selection, and toggling a native cascading menu command. Native gesture zoom, animation and cross-framework visual parity are still open.

Windows has true video-only playback. A dedicated MTA Media Foundation worker presents changing decoded frames by PTS, updating position only on successful presentation with one frame in flight. The Windows Gallery offers native open, Play, Pause and Back to start; Windows smoke tests verify advancing PTS with distinct pixels, zero advancing frames while paused, seeking and resuming, and no feedback after worker disposal. Preview 5 still has no audio, audio/video synchronization, independent Windows GUI acceptance of the picker-to-player path, or other-platform media.

## Preview 6

Adds RatingControl with retained rating semantics, fractional values and native range automation, PipsPager navigation within a bounded page window, and BreadcrumbBar with retained item identity and a native overflow menu. The Gallery exercises all three controls. Their current geometry and native input do not certify WinUI pixel parity.

Windows video playback now acquires a real source duration and offers a bounded seek slider when it is known. Local native decoding tests compare the first displayed frame at or after a nonzero seek, preserve the last frame when seeking exactly to the end, and replay from zero. The shipping playback path in this preview still does not produce audio. The separate Media Engine probe is an experiment, not a dependency or a production player; no OS volume change is made.

## Preview 7

Adds retained Pivot and FlipView using native Avalonia tabs and carousel; a native tooltip service supports delayed display, anchoring, duration and keyboard cleanup. Gallery examples and headless tests verify selected-object identity, synchronized carousel indicators, and real tooltip opening and clearing.

Windows Gallery can now prefer one Windows Media Engine for audio/video, clock and seek, delivering frames to the existing Avalonia compositor. It starts muted; sound requires using the player-specific enable-sound control. Selecting video-only on open uses the older Source Reader backend; that backend also handles native-engine initialization failures. The worker was verified against a local video with audio and video streams while muted: real decoded pictures, pause/hold, seek to 4 seconds followed by resume, and frame cancellation on close. Actual audible output, quantified A/V sync, paused-frame seek on all codecs, Windows picker end-to-end GUI and other platforms still require separate acceptance.

## Preview 8

Adds a native selection GridView with width-responsive columns, independent primary/menu actions in SplitButton and ToggleSplitButton, and adaptive navigation bands that preserve selection and explicit open state. The built Gallery exercises the collection and split actions; the headless suite verifies that the menu still opens with the primary command disabled and that resizing changes layout without replacing models.

The Windows A/V engine now opens local video filenames containing literal # and % through a Media Foundation byte stream. The playback worker acknowledges native seeks, queues only the latest request, and suppresses stale frames while resuming. Existing video-only fallback continues to work. These checks run muted; audible output and quantitative A/V sync are not claimed.

## Preview 9: first paired AwA appearance check

This is AwAUI.FluentUI ported to Avalonia. Native interaction and layout remain the platform implementation, but stock themes are not a visual acceptance target. The gallery now uses an AwA-branded home, fixed search, persistent navigation and real sample pages. The first paired fixture matches selected Green in the shipped AwA selector: AwA chevron shape, 376 × 66 physical option plate at 200%, 74 px pitch, exact 172 blue pill pixels, neutral selected plate and matching short-list overlay center. The first paired visual comparison still differs on 8,675 of 24,816 selected-row pixels. Material, animation, editable placement, dark and all other controls require independent visual validation.

Compact NumberBox, HyperlinkButton, and SettingsCard now have tested native behavior. A restricted, permanently muted Windows Gallery fixture and real window-only capture additionally validate both halves of the video, pause and seek; it deliberately does not test the file-picker interaction, audible output or measured A/V sync.


## Preview 10: AwA buttons, editable ComboBox and dedicated example pages

Button and ToggleButton now draw the original AwA light/dark plate, elevation stroke and double keyboard focus over actual Avalonia input and command handling. The Font Size editable ComboBox anchors its 14-option list above when near the lower edge, with a distinct selected pill, text selection and focus underline. Headless covers keyboard preview, commit/cancel and both placement directions. On Windows 200% true desktop captures confirm the option size and pitch, and normal/light-disabled/dark button geometry and representative fills. Material, font rasterization and opening animations are not strictly equivalent; the platform accessibility tree currently reports the overlay choices along two paths.

The gallery has 11 categories and 37 dedicated examples on Windows, with live search that opened both real ComboBox samples in the owning window. 48 Avalonia tests pass. This development package is local only. See [paired visual checks](tools/avalonia-visual-parity.md) for exact frame references and remaining differences.


## Preview 11: editable opening motion and AwA ToggleSwitch

Editable ComboBox adds a 167 ms opening reveal anchored at the edge of the editor, with a reduced-motion override and no delay to committing or closing. The true GUI reopened with 14 options and showed the upper edge moving toward its full height; sparse coverage and missing close animation do not meet exact sequence acceptance.

ToggleSwitch now provides the native retained interaction, keyboard and binding over the AwA track and thumb. The Gallery has a dedicated example. Tests cover geometry, actual pixel fill, click, drag and keyboard. At the same 200% scaling and default accent, AwA and Avalonia show 440 compared pixels different on off and 268 on on out of 3,200 each. Remaining differences include rounded-edge antialiasing. The Windows 11 experimental self-drawn Gallery fixture is opt-in only; the shipping window still uses the native frame. A native hit code does not prove Snap Layouts or all eight real drags. This package is local only.


## Preview 12: three-state CheckBox, RepeatButton and non-editable selector opening

The AwA CheckBox plate and glyph paths now render on native Avalonia CheckBox, with three-state input, binding, automation, read-only state and reduced-motion override. True Windows 200% comparisons showed matching glyph bounds for checked and mixed states, with 344/194/134 RGBA differences in the 48 x 64 off/on/mixed crops. This does not qualify as exact edge blending or frame parity.

RepeatButton retains native Avalonia commands, UI Automation, and repeat timer while sharing the AwA Button plate and focus ring. The 250ms/250ms defaults are set without blocking custom values. The real Gallery now includes the repeat counter example, bringing its Windows catalog to 39 pages. An actual search and Invoke verified the new path. The normal non-editable ComboBox now clips both edges around the selected-row alignment on opening with the 225ms AwA split reveal. Editable motion stays separate; native close stays immediate. Actual verified popup geometry remains the same, but opening samples are not phase-equivalent and close visual parity remains open.


## Preview 13: real reveal progression, Dark Green and AwA RadioButton

The ComboBox reveal now submits intermediate clip geometry to the compositor, rather than showing a pause followed by a single jump. A prearmed observational in-window variant recorded twelve distinct reveal extents, rather than two with the old implementation. The default popup still uses its own window; phase-aligned closed/open proof across platform hosts remains outstanding.

Dark Green uses the original default tint and selected row colors and retains the 172 fully filled accent pixels at 200%. The settled selected-row difference to original AwA dropped from 15,278 to 9,912 of 24,816 RGBA pixels. Accent and text-selection appearance can follow the application theme or its scoped override; Windows high-contrast resources are supported but have not been acceptance-captured.

RadioButton now uses the AwA plate and press preview, while group, binding, keyboard and native SelectionItem remain Avalonia. 192 DPI actual Off/On images differ on 369/300 pixels out of 3,072 compared to AwA. Press preview and reduced motion are covered headlessly. Local package only; no strict pixel or full feature-equivalence claim.


## Preview 14: native picker proof, ContentDialog and SplitView

A Windows-only opt-in acceptance mode verifies the real native file picker with whitelisted local stock video, the real muted A/V backend and actual Cancel behavior. Both a plain filename and one with Chinese characters plus literal # and %23 selected and advanced while muted. Cancel during pause kept the same session/playhead. This does not verify audible output or A/V synchronization.

At 200%, real Avalonias owner-modal Save sample has the AwA 320 DIP plate, white content and gray action area, equal 169 physical-pixel action buttons, and the original default blue (without overriding custom app accent). Real Cancel returned None. Inner body still has 10,982 RGBA differences out of 153,760; the full 656 x 456 crop differs in 54,806 pixels, including separate-window material and text.

Standalone Avalonia SplitView preserved native arrangement and input. In the matched real 800 x 280 viewport, a clean row had 512 #F2F2F2 pane pixels and 288 #F3F3F3 host pixels both here and in AwA. Closing moves live content by 256 DIP; glyphs and whole surfaces differ on 13,277 open and 4,321 closed pixels. Other modes have scoped headless tests, not matched compositor frame proof.

## Preview 15: BreadcrumbBar and MenuFlyout

BreadcrumbBar supports observable item data, actual render templates, local right-to-left navigation and a compact native overflow menu; the sample allows real path truncation. MenuFlyout uses the AwA settled tray color, compact native rows and option brushes while keeping the built-in Avalonia menu handlers. Real acrylic effects and paired Windows motion remain open. These controls have new headless regressions; preview package stays on the local machine.

## Preview 16: AwA TimePicker face with native rolling behavior

The TimePicker's scoped 242 x 30 DIP face uses the AwA border, four-DIP radius, segment separators and placeholders. Native Avalonia time selection, 12/24-hour formatting, seconds, minute increments and picker confirmation remain available. Headless tests check comparable face geometry and 15-minute confirmation. The user's app still owns the label and culture. Actual wheel dimensions and animations have not been compared to AwA in Windows, and do not qualify for strict matching.

## Preview 17: narrower 24-hour popup and useful accessible names

The 24-hour TimePicker without seconds now uses a 242 DIP popup. With seconds or a day-period column the presenter keeps room, and native stepping, focus and confirmation are retained. Real Windows Gallery checks measured both 15-minute sample wheel rows at 239 by 80 physical pixels, consistent with the original at 200%. Confirm/Cancel expose readable names rather than glyph type names, and real Cancel dismissed the popup. The action buttons, backdrop, placement and exact transitions still differ.
