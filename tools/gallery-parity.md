# WinUI Gallery parity

Reference app: Microsoft WinUI Gallery 3.0.4.0 on Windows. Reproduce the same control, content, state, theme, accent, DPI and viewport before marking a scene as exact. A Gallery screenshot at a different size or on a different page can be used to measure an isolated element, not to claim full-screen parity.

## Static pixels

Capture PNG files using a window or element capture, not a JPEG or a resized screenshot. Record the OS build, reference app version, display scale, window bounds, theme and locale with the images. Compare native pixels:

```powershell
python tools/compare-gallery-pixels.py reference.png candidate.png --diff difference.png
```

The tool requires Pillow. For two captures with different window origins, use `--reference-region X Y W H` and `--candidate-region X Y W H` to choose identically sized regions. It never resizes or skips alpha, and exits nonzero for a difference. The separately labelled `--measure-only` mode is for diagnosis, not acceptance. Record crop coordinates whenever using a region.

## Motion

Capture normal, hover, press, release, keyboard focus, and disabled states where supported. For timed comparisons capture at a common refresh rate and align timestamps by the actual input event, not by the first manifest line. Compare rendered frames at the start, during, and after the transition. Also check rapid re-selection and reduced motion. For exact validation save lossless frames; videos or JPEG frame sequences are useful for timing but cannot provide bit-exact pixels.

Headless regression tests use `ManualUIClock`: the button hover tests compare 0/41/83 ms with reduced motion on and off, and the Gallery selection test compares 0/200/600 ms in both directions. These prove that the AwA frames change as intended; they do not replace a side-by-side native capture.

## Measured baseline

The first local captures are under `artifacts/parity-20261217-105111`; the Microsoft screenshot is at 200% display scale. For the 6 × 32 px navigation selection indicator, compare Microsoft `(8,1006,6,32)` with the AwA home selection `(8,120,6,32)`. Before the accent and radius changes, 192 of 192 pixels differed and mean max-channel error was 21.80. After both changes, 24 of 192 pixels differed and mean max-channel error fell to 1.31. The center 2 × 24 px was exact after the accent fix; the antialiased edge is not exact. Do not treat the different outer layouts, backdrop, and pages as a full Gallery comparison.

Still unverified: matched native screenshots and frame sequences for the wider control catalog, theme and DPI variants, and Windows backdrop rendering. Keep these explicit rather than interpreting passing geometry or unit tests as pixel parity.


## Sequence gate

Put an input-time-aligned PNG manifest in each capture directory, for example:

    {"frames":[{"atMs":0,"png":"000.png"},{"atMs":41,"png":"041.png"},{"atMs":83,"png":"083.png"}]}

Run `python tools/compare-gallery-sequence.py native/frames.json awa/frames.json`.
This rejects missing or additional timestamps and reports exact RGBA differences
for each frame. It does not infer when the input happened or align frames from
different clocks. Use equivalent input and record the timestamp mapping during
capture, before comparing.


## ToggleSwitch: settled control crop at 200%

Reference: Microsoft WinUI Gallery 3.0.4.0, ToggleSwitch / simple ToggleSwitch.
Captured the UI Automation button by its exact selector, not the similarly
named heading. The companion fixture is the real AwA renderer, opt-in via
`--parity-toggle-off` or `--parity-toggle-on` on the desktop app. No Gallery
documentation content or default launch mode changes.

In `artifacts/parity-20261217-toggle`, compare reference bounds (0,20,80,40)
against fixture bounds (96,116,80,40), without resampling. The label is not
included. The light-theme sample backdrop is #F3F3F3 and the native active
track interior is #0067C0. Explicitly matching that accent in the fixture
reduced the active-track difference from 2528 to 282 of 3200 pixels; the
off-state crop differed at 551 pixels. These are geometry/rasterization
diagnostics, not passes. The native on image also includes a focus cue
from UI Automation that is not a matched focus fixture.

The WinUI template uses 12/14/17 DIP knob widths for rest/hover/press and
anchors the pressed knob to the left or right according to state. The local
framebuffer regression checks both press anchors and 83 ms motion, with
and without reduced motion. That test is not evidence of native animation
parity; this capture batch does not include a matched native sequence.

## Window-only lossless capture (2026-12-17)

The optional tools/capture-gallery-window.cpp samples a specific Gallery
window with Windows Graphics Capture and writes the requested unscaled
BGRA crop as lossless PNGs. Build from an x64 MSVC developer prompt:

    cl /nologo /EHsc /std:c++20 tools\capture-gallery-window.cpp /link d3d11.lib windowsapp.lib windowscodecs.lib ole32.lib user32.lib

Pass HWND, PID, crop x/y/width/height in physical pixels, duration in ms
and a new output directory. Each capture.json includes the crop, DPI,
window size, compositor QPC timestamps in 100 ns units and the actual
count of changing frames. This is a raw capture, not a sequence acceptance
manifest. The sampler does not send input or capture the full desktop.

For diagnostics, the AwA desktop option --parity-toggle-motion flips a
simple test switch after opening and logs a QPC interval for the state
change. The native reference used UI Automation TogglePattern.Toggle, with
a 36.8 ms call interval. Call bounds are not the exact native event time.
Do not use a UIA timestamp as physical pointer input, equate it with an
AwA state update, or label the two takes bit-exact or phase-matched.

At 200% DPI, the 80x40 track crops are at (60,590) on the official Gallery
and (96,116) on the AwA fixture. See artifacts/parity-capture-tools:
winui-toggle-152408 has 121 captured frames, 22 changed; the old AwA
awa-toggle-153539 has 12 frames, 11 changed; the tuned AwA
awa-toggle-153703 has 26 frames, 24 changed. From first to last changed
PNG, the observed spans were about 367 ms (native), 192 ms (old AwA),
and 392 ms (tuned AwA). Sampling cadence and input differed, so these
are diagnostic spans, not framework timer values. A center-row position
fit to the native sequence supports a roughly 383 ms slide with the
(0.1,0.9,0.2,1) easing; this tuning leaves the separate 83 ms sizing and
reduced-motion behavior intact. Native knob color crossfades while AwA
switches it at state change. Both settled crops still differ (551 off,
282 on before the timing change), and the reverse path, drag, hover,
focus, and selected NavigationView frames are not accepted. Treat this
as measured progress, not a passed pixel or animation gate.

### ToggleSwitch reverse and knob-color evidence

At 200%, native winui-off-154247 contains 126 lossless frames, 23 changed.
The center-row track and knob switched to their off colors together,
before the knob reached the left. The native off-to-on capture showed
multiple mixed knob colors before steady white. With a separate fading
knob layer AwA now produces mixed colors instead of immediately drawing
white on switch-on. See awa-fade-154400 (23 frames, 21 changed) and
awa-off-154406 (28 frames, 26 changed), under artifacts/parity-capture-tools.
Use --parity-toggle-motion-off to start the AwA fixture on and flip it off.

These are diagnostic sequences: the native action used UIA and the AwA
action updated controlled state; input and presentation were not matched.
At switch-off the AwA track still blends across multiple frames while the
native track has already changed. The outgoing knob layer stops fading
on that path, but the still-blue background can tint its dark fill.
Next: use a separate forward-only track transition, preserve hover,
press and disabled colors, then verify squarely against both sequences.
Neither direction has passed the strict sequence comparison.

### Closing track regression

In awa-off-fixed-155425 the center-row track changes directly from
#0067C0 to #EDEDED, as in the native winui-off-154247 take. Before the fix,
the AwA take showed five distinct intermediate track colors. The initial
unpainted frames in AwA are fixture startup, not part of the toggle
transition. The first off-color frame still contains 23 solid knob pixels
along that row (native 22), so this is a color-transition fix, not a
pixel-exact sequence pass. Two framebuffer regressions cover both
directions and reduced motion. 190 tests pass and the desktop Release
build is clean.

### Settled edge diagnostic from lossless captures

At 200% DPI the final frames of winui-off-154247 and awa-off-fixed-155425
still differ at 551 of 3200 RGBA pixels. The active frames of
winui-toggle-152408 and awa-fade-154400 differ at 287 of 3200. The
background, center-row solid track, and center-row solid knob colors
match both ways. The interior knob center-row interval also matches,
but the edge coverage does not: the off knob's two boundary pixels
are #686868 (native) vs #5C5C5C (AwA); the on knob's are #E7F1F9
(native) vs #FCFCFD (AwA). Off-track border #868686 vs #838383
accounts for 104 differing pixels. Next isolate rasterization from
geometry before changing size or timing. These settled, unaligned
captures are diagnostic only and do not pass the sequence gate.

### NavigationView: two independently clipped indicators

The official Microsoft Gallery 3.0.4.0 at 200% DPI was temporarily widened
to keep its navigation pane open. WGC takes are under
artifacts/parity-capture-tools: winui-nav-wide-163217 (DropDownButton to
Button; 37 frames, 35 changed) and winui-nav-dropdown-hyperlink-163633
(DropDownButton to HyperlinkButton; 37 frames, 35 changed). In the latter
at frame 13, the blue runs occupy local rows 22..71 and 80..131 at
x=72..77. The eight physical rows between them remain clear. The 48 px
initial crop missed the nested indicator; it is not comparison evidence.
Implementation reference:
https://github.com/microsoft/microsoft-ui-xaml/blob/main/controls/dev/NavigationView/NavigationView.cpp#L2090-L2255

AwA's Gallery shell now paints outgoing and incoming indicators on two
independently row-clipped layers. Same-depth motion uses the 200/600 ms
stretch/contract timeline and fades out the old layer; a change of depth
scales in place at the respective indent. Reduced motion shows only the
settled selection. A headless framebuffer test checks the gap in both
directions. The AwA desktop take awa-nav-dropdown-hyperlink-163623 (36
frames, 35 changed) confirms the same x=72..77, the same 8 px gap, and
settled 6x32 indicator geometry for the same pair of adjacent child items.
Use local y=100 for the settled reference and y=120 for this AwA take.
UIA Select and Invoke brackets differ, and presentation cadence is not
phase-locked. These are motion diagnostics, not a strict sequence pass.

The selected background now uses the WinUI subtle fill theme resources.
At x=20 in the final selected row the old desktop measurement was
#E5E5E5, the intermediate approximation #E9E9E9, and the resource-backed
take awa-nav-token-164018 is #EAEAEA, equal to native at that point.
Compare native 36.png crop (72,100,6,32) to AwA token 0.png crop
(72,0,6,32). The center accent is equal; 24 of 192 RGBA pixels still
differ around antialiased edges. Mean maximum-channel error improved
from 2.109375 to 1.859375. Across controls, dimensions and themes this
does not establish pixel parity. 191 tests pass and desktop Release
builds with no warnings or errors.

### Renderer split, interrupted navigation, and ToggleSwitch track stroke

The same nested indicator capture run with the AwA software renderer,
awa-nav-software-164141, differs at 22/192 pixels (mean maximum-channel
error 0.96354), versus 24/192 (1.859375) on the GPU. The filled center is
equal on both. The residual is concentrated in the curved tips and varies
by renderer; the native edge coverage is slightly asymmetric. Changing
the pill width or its center will not explain these differences. The
headless regression now also covers the measured DropDownButton to
HyperlinkButton pair, nested indentation, interrupted selection, and
reduced motion.

For ToggleSwitch, on the 80x40 settled crops at 200% against
winui-off-154247 and winui-toggle-152408, the revised captures
awa-toggle-stroke-off-164551 and awa-toggle-stroke-on-164555 reduce
differing RGBA pixels from 551 to 531 (off) and from 287 to 243 (on).
Off uses a clipped fill beneath its translucent stroke. Light/dark on
paints the full fill without the extraneous visible stroke, while
high contrast retains a visible stroke and the knob layout anchor never
moves. This matches the documented track structure in the template:
https://github.com/microsoft/microsoft-ui-xaml/blob/main/controls/dev/CommonStyles/ToggleSwitch_themeresources.xaml

At x=40 the outermost off stroke pixel y=0 now matches #868686 and the
inner fill y=2 matches #EDEDED. The inner stroke pixel y=1 is still
#868686 instead of #838383, consistent with a centered native stroke
partly overlapping its fill. Isolate subpixel fill placement and contour
coverage next, rather than forcing a stroke color. Current tests: 193
pass; desktop Release builds with zero warnings and errors.

### Centered ToggleSwitch stroke refinement

Use separate fill and stroke paint layers while leaving the 1 DIP layout
border in place. In the off state the fill reaches the stroke center.
In the settled 200% takes awa-toggle-halfinset-off-164942 and
awa-toggle-halfinset-on-164947, the off crop now differs at 439/3200
pixels (down from 531; mean channel error 1.755), and on stays at
243/3200 (mean 1.32875). In the off take, straight-edge pixels
(x=40, y=0..2) now match native #868686, #838383, #EDEDED in order.
The knob edge at (7,20) remains #5C5C5C rather than native #686868.
Keep the anti-aliased contours and matched-input phase comparison open.
193 regression tests pass; desktop Release has zero warnings/errors.

### Repeated matched-input ToggleSwitch timing

Use the simple ToggleSwitch sample in official Gallery at 200% DPI,
starting Off, with the candidate Release built and WGC sampler compiled.
Open only one native Gallery window. The helper checks Gallery window
and switch focus before dispatch, sends the same Space down/up on each
side, records both QPC bounds, and captures only the 80x40 track crop:

    pwsh -File tools/capture-gallery-toggle-pair.ps1 -AllowSpaceKey
    py tools/measure-gallery-toggle-timing.py path-to-native-take path-to-awa-take

Two before-layer-change pairs are winui-toggle-space-165235 with
awa-toggle-space-165242, and winui-toggle-space-165324 with
awa-toggle-space-165331. First final-blue present after opening key
dispatch: native 123.031 / 122.078 ms, AwA 149.347 / 154.230 ms.
First off-color present after closing key dispatch: native 37.165 /
35.494 ms, AwA 17.955 / 17.788 ms. The native closing first changed frame
already moved the knob; the AwA first off-color frame still had the
previous knob center. Both switched the track to gray without blending.
The times describe the recorded take from input dispatch to WGC present,
not the internal animation clock. The compositor presents at separate
timestamps, so this diagnoses real differences and is not an exact frame
gate or proof of an exact framework timer.

An independent two-opacity-layer ToggleSwitch prototype was compared
using winui-toggle-space-165822 and awa-toggle-space-165829. It did not
improve the observed opening gap (120.147 ms native, 164.035 ms AwA in
that take); it was reverted rather than accepted. The earlier verified
centered stroke/half-DIP fill remains. The restored tree passes all
193 regression tests and the desktop Release build is clean. Next
isolate application event/animation scheduling before changing the
nominal duration or inserting an arbitrary delay.

At 200% light theme, both settled native knobs occupy 24x24 physical
pixels. In the recorded off/on takes, the red-channel-derived effective
diameter is about 23.925 px in WinUI versus 24.008 px in AwA. Native
vertical-boundary pixels cover about 90.5% and horizontal-boundary pixels
about 95.2%; AwA is about 98.6% at both. The foreground and track center
match. This points to contour rasterization, not a one-DIP size error;
do not reduce control sizing based on this one scale.

### Standard Button: normal, focused, and disabled at 200%

The official sample Button1 has accessible name "Standard XAML" but
visually displays "Standard XAML button". Match both and a 331x64 px
control box. AwA's opt-in desktop fixture --parity-button (or
--parity-button-disabled) uses the actual Button and does not change the
normal Gallery route. Native WGC takes are winui-button-normal-170201,
winui-button-focus-170203, and winui-button-disabled-170205. Initial
text-matched AwA takes end in 170414, 170416, and 170420. Crops include
12 physical pixels of surrounding card on each side (355x88 total).
Native window crop (48,594,355,88); AwA (84,84,355,88). Use UIA to put
keyboard focus on the intended state before capture; verify IsEnabled
and HasKeyboardFocus. These are settled frames, not motion sequences.

The native glyph ink spans local y=34..54, versus y=33..53 on AwA before
the fix. Using balanced Button vertical padding moves only the content
by 0.5 DIP, leaving the native-sized outer button. In AwA normal,
focused, and disabled takes 170625, 170627 and 170631, ink spans
y=34..54. The normal text region (x=24..330, y=24..63) mean maximum
channel delta falls from 11.473 to 2.802. The normal whole-crop
difference falls from 2088 to 1698 of 31240 RGBA pixels; disabled
from 2015 to 1599; focus from 5420 to 5030. The normal and disabled
straight-edge samples equal native. The focus exterior still has
3301 differing pixels; 3065 differ at only 1 level, but corners have
larger differences. Do not mark any of these states exact. 193 tests
pass and desktop Release is clean.

### Separate keyboard hold from pointer press

capture-gallery-toggle-pair.ps1 accepts -HoldMs 25 or -HoldMs 140.
For held takes, input.json records guarded down and up QPC intervals
separately and identifies the state immediately before release. The
timing tool's input origin for held takes is the key-up dispatch start.
Both apps kept the original logical state during the 25 ms and 140 ms
requested holds. In winui-toggle-space-171310, the native track and
knob also kept their resting colors and shape through the longer hold.
In awa-toggle-space-171317 the keyboard incorrectly painted the mouse
pressed state: the unchecked track changed #EDEDED to #DCDCDC and
the knob widened; the checked track changed #0067C0 to #3183CB.

The fix gates pressed paint on a primary pointer press via an attribute
override, with no per-press component rebuild; up/cancel/release removes
the override. Keyboard still toggles at release. Two new framebuffer
regressions keep both starting track rows intact during a 150 ms Space
hold. The guarded 140 ms repeat (winui-toggle-space-171531 and
awa-toggle-space-171538) observes the same logical hold state without
the extra AwA press frames. Closed track reached the final color at
22.177 ms native vs 20.433 ms AwA in that take; open final color at
113.190 vs 143.236 ms remains different. This is not pixel-exact timing
acceptance. 195 regression tests pass; desktop Release builds cleanly.

The Button independent focus-radius trial (awa-button-focus-170944)
painted the dark stroke more heavily (exterior mean error 8.502 vs
1.755). It was reverted; the verified Button text baseline and prior
two focus strokes remain.

### Button: physical pointer and dark-theme evidence

Use pwsh -File tools/capture-gallery-button-pointer.ps1 -AllowPointer on
the visible Standard XAML sample at 200%. It verifies the pointer target
and confines the PNGs to the button crop. Absolute SendInput movement is
important: SetCursorPos alone did not deliver a reliable native hover
transition in an earlier take. The matched physical-move takes are
winui-button-pointer-motion-171840 and awa-button-pointer-motion-171847.
At interior sample (25,36), both settle to grays 251, 246, 245, 246, 251
for rest, hover, pressed, release, and leave respectively. Top and
bottom straight edge samples also match each corresponding phase.
The hovered whole-crop difference remains 1694/31240, pressed 1675/31240.
First final hover fill after dispatch was 98.78ms native vs 122.4ms
AwA in this take; timestamps are observational, not framework constants.

The native preview theme toggle was exercised only inside Gallery.
winui-button-theme-alt-171950 vs awa-button-theme-alt-172052 uses
--parity-button --parity-dark. Dark straight-edge sample points match
both sides: card #202020, fill #2D2D2D, top #353535, bottom #303030.
The dark button text occupies the same vertical rows (34..54), while
the whole crop still differs at 1721/31240 pixels (119 differences in
the shape-and-surround region excluding the label rectangle). Both
themes show alignment rather than exact equivalence.

The companion tools/gallery-parity-matrix.json inventories all 220
current catalog entries plus the Gallery sidebar separately. An entry
is only a diagnostic when some states have been compared; unsupported
or custom-only entries require checking the reference catalog. Do not
count the Gallery sidebar evidence as a pass for the NavigationView
control sample.

### CheckBox: settled three-state control crops

At 200% light theme, native captures winui-checkbox-off-172322,
winui-checkbox-on-172440 and winui-checkbox-mixed-172444 are compared
with AwA crops from --parity-checkbox, --parity-checkbox-on and
--parity-checkbox-mixed. All crops are 48x64, with a 40x40 painted box
at local (2,12). The matched no-focus native cuts are at x=58 and
y=645 (off/on) or y=357 (mixed); AwA x=94, y=96.

The previous CSS mark used a rotated border and painted a 28x20
checked ink footprint and 20x4 mixed footprint. The official template
already uses AnimatedAcceptVisualSource. Using its checked/mixed
settled vector frames in the original control and retaining the
existing form/toggle behavior gives the native 20x14 and 16x2
thresholded ink bounds. Reuse the native 1 DIP downward margin
for the checked glyph, zero for mixed. Reference:
https://github.com/microsoft/microsoft-ui-xaml/blob/main/controls/dev/CommonStyles/CheckBox_themeresources.xaml#L601-L608

In awa-checkbox-off-172821, awa-checkbox-on-172825 and
awa-checkbox-mixed-172829, differing RGBA counts are 254, 155, and
96 out of 3072 respectively, versus 254, 355, and 134 before the
vector change. Checked ink pixels at the white threshold are 52
native versus 65 AwA; mixed both have 32. The vector replacement
establishes static geometry, not AnimatedAccept transitions.
Next capture matched-input activation and mixed-state sequences
and compare the named source states, including reduced motion.

### CheckBox: native path reveal versus fading a complete mark

Matched guarded Space sequences, winui-checkbox-space-173033 and
awa-checkbox-space-173040, showed that the original switches the plate
to its selected color in one presented frame, then draws the check from
the short leg across the long one. The prior AwA mark already spanned
the full path while fading and its uncheck plate took multiple colors.
AwA now uses the real NormalOff/On transitions from AnimatedAccept
at up to 60 Hz. The source uses pathLength=1 dashes; the current SVG
renderer expects absolute dash lengths, so the accept frames are
normalized into explicit partial polylines. Keeping native control
behavior also keeps its form and accessible roles. Reduced motion
selects the settled glyph directly.

After the reveal change, in winui-checkbox-source-motion-173446 and
awa-checkbox-source-motion-173453, both tracks switch immediately to
the final color in a changed frame in both directions. The bright mark
grows from the short leg in both (e.g., AwA 9, 14, 40, 55 coverage pixels
in successive partial frames with a threshold of local background +35
in R and +20 in G). Check palette and phase separately: native begins
visible drawing about 75 ms after the first selected plate in this
take, AwA before phase correction about 17 ms after. These are
observed presentation differences, not exact clock constants. The
after-change regression checks actual partial rendered widths and the
complete mark in reduced motion. Hover/press/mixed marker transitions
and strict frame equality are still open.

Phase trials for this 200% input: a 60 ms lead-in over-delayed the
first visible path in winui-checkbox-phase-173636 /
awa-checkbox-phase-173643 (111.87 vs 185.04 ms after dispatch).
The shorter 40 ms lead-in in winui-checkbox-phase40-173752 /
awa-checkbox-phase40-173759 yields 117.27 vs 123.15 ms for the first
visible glyph frame; the plate appears at 33.96 vs 56.50 ms. In the
15-to-20 ms sample budget, this improves the initial glyph timing
without inventing a passed sequence. The later partial widths,
present timestamps, and antialiased coverage still differ. Full
regression after this adjustment: 199 passed; desktop Release has
zero warnings/errors.

The three-state CheckBox cycle was also exercised with guarded Space
presses (winui-checkbox-three-173955 / awa-checkbox-three-174003).
Both expose Off → On → Indeterminate → Off. At the first presented
mixed state the thresholded mark occupies the same rectangle
(x=13..30, y=30..33) and has 66 foreground pixels in each take,
with the selected plate still blue. Off removes the mark and switches
to #EDEDED directly. Event-to-present timing still differs and the
opening path and mixed-state anti-aliased pixels are not a gate pass.

### RadioButton scan

Option 1 sample at 200%, 48x64 crop, winui-radio-off-174228 and
winui-radio-on-174230, versus awa-radio-off-174243 and
awa-radio-on-174337. The painted radio outline is at (2,12)..(41,51)
on both sides. At rest, 368 pixels differ unchecked, 369 checked.
The selected core fill and inner core colors match; stroke edge
coverage and dot circumference do not. The current AwA Windows UIA
SelectionItem reports false even when the actual radio renders an
initial selected dot; the packaged provider reads selected-state
metadata, distinct from the radio's checked state. Do not use this
reading to label the visual take. No accessibility API was changed.

### RadioButton: unselected pointer press preview

The first Keyboard Space take was not a paired unselected test: focusing
the native grouped option already selected it, while the candidate's
single radio remained off. Use guarded pointer motion from unselected
options instead. WinUI winui-radio-pointer-motion-174640 showed instant
hover and press plate colors and a white preview dot before release;
AwA awa-radio-pointer-motion-174647 took multiple intermediate plate
colors and showed no dot until selection.

The fix uses discrete radio plate painting and a separate unchecked
press preview (4 to 10 DIP growth), without changing selection logic.
In winui-radio-preview-175008 and awa-radio-preview-175015, both use
#E5E5E5 for the measured hover plate and #DCDCDC for pressed, with a
#FFFFFF pressed center. The preview's bright-pixel footprint is
(x=12..31,y=22..41) in both takes, with 294 versus 300 bright pixels.
Press does not commit selection. After release, the hover-blue sample
is #1975C5 in native versus #1976C6 in AwA on that take; edges and
timings still differ. Regression covers preview visibility, release
and reduced motion. 201 tests pass; desktop Release is clean.

### Slider: horizontal geometry and matched drag

At 200%, use the native simple Slider (200 DIP wide, range 0–100).
For values 40/60, reference takes winui-slider-40-175223 and
winui-slider-60-175225 show row-center horizontal rail at x=10..409.
Before the change, awa-slider-40-175339 / awa-slider-60-175343 show
x=28..391. The fix separates full-width rail paint from the 180 DIP
inset used for the thumb, ticks and drag mapping; the filled side
extends toward the correct outer edge in both directions. The thumb
uses the 12 DIP inner circle with the native scale values and separate
elevation strokes rather than a shadow approximation. Reference:
https://github.com/microsoft/microsoft-ui-xaml/blob/main/controls/dev/CommonStyles/Slider_themeresources.xaml#L168-L173

Revised takes awa-slider-40-175658 and awa-slider-60-175702 restore
x=10..409 and move the inner dot coverage toward native. In the
420x54 common rail/thumb comparison region (local y=14..67), both
values improve from 1501 to 604 differing pixels out of 22680,
mean maximum-channel delta from 4.1104 to 0.5590. Edge and border
rasterization still differ.

Matched pointer drag records winui-slider-drag-175840 /
awa-slider-drag-175848: start 40, six measured rightward moves of 12
physical pixels each, release at 60 on both sides. At the six sampled
positions the thumb centers differ by at most 1 physical pixel;
the first moved present is about 42.99 vs 53.86 ms in this take.
Late in drag the solid-looking blue dot spans 16 px native vs 18 px
AwA under the diagnostic threshold. This is not a strict drag-sequence
pass. Regression covers full-width paint, reversible direction, the
inset value axis, and dragging; 203 tests pass and desktop Release
builds with zero warnings and errors.


### ComboBox: source chevron, selection-aligned popup and acrylic

Comparable fixtures: Microsoft WinUI Gallery 3.0.4.0 Colors sample and
AwA Desktop `--parity-combo` / `--parity-combo-green`, at 192 DPI. Microsoft
template (the animated asset is primary; E70D is only fallback):
https://github.com/microsoft/microsoft-ui-xaml/blob/main/controls/dev/ComboBox/ComboBox_themeresources.xaml
Additional implementation reference: https://github.com/Furry-Xiyi/WinUIonWeb
(local reference `.refs/Win/src/components/ComboBox.vue`), not the acceptance baseline.

Original chevron was a pseudo-glyph painted on a rotated border. Scope the
replacement to ComboBox, tint the exact resting vector from the embedded
AnimatedChevronDownSmallVisualSource as a 12 DIP mask, remove legacy
transform/border, and reserve the 14 DIP trailing inset. Compare 60x38
physical pixels after aligning the top edges of the trigger borders (the
candidate fixture crop is 10 px higher). Reference winui-combo-full-180237;
before awa-combo-full-180349; after awa-combo-chevron-181740. 235/2280 pixels
differ before, 62/2280 after; max channel difference 224 -> 13. The strong
contour is identical in bounds and count, but the antialiasing is not exact.
Chevron pressed / overshoot animation is still outstanding.

The Microsoft popup is a separate owned PopupWindowSiteBridge, not present in
the parent-window capture. The window recorder still guards owner title,
window class and PID. A non-editable AwA popup now overlays rather than
hangs below its trigger. Its selected row center aligns with trigger center
when there is sufficient viewport space; if no selection use the middle row.
Editable autocomplete keeps a separate below/above layout. At 192 DPI,
376px row width, 66px row height, and 8px inter-row gap now match the native
measurement; candidate previously measured 380x64 with a 4px gap. Keyboard
focus has a dedicated focus outline and accent pill, not a permanent outline
on a value selected by mouse. The non-editable split clip opens outward from
the trigger and closes inward, honoring reduced-motion preference. In the
candidate recording the blue marker remains in place as the clipped viewport
expands. The actual native open/close frame cadence is not yet matched.

Native selected Green: winui-combo-green-182610/0.png (row at local 20,86).
Candidate: awa-combo-green-182413/11.png and awa-combo-acrylic-182756/5.png
(row at local 27,158). All three: blue pill at (2,17)..(7,48) in the row,
188 pixels at the chroma threshold, 172 fully filled #0067C0 pixels.
Unselected modal interior #F9F9F9 native, #FFFFFF before, #FAFAFA or #F9F9F9
after adding tinted host backdrop blur. Green modal interior #F0F0F0 native,
#F6F6F6 before, #F1F1F1 after. On the whole aligned Green row 376x66 ROI,
24605 -> 18138 / 24816 differing pixels, mean max-channel error 9.162 ->
4.402. Native acrylic noise, edge coverage, type alignment/rasterization and
full animation cadence still differ. The host backdrop blur is an
approximation, not Windows Desktop Acrylic or a simulated screenshot.

207 full tests pass (including selected Green/Red alignment, selected-only
accent paint, and editable below placement). Isolated desktop Release build
is clean; use isolated output when the normal Gallery window is open, rather
than replacing DLLs loaded in the user's process. Long-list, high contrast,
RTL, short viewport, dark material and the exact reference animation sequence
still need run-specific pixel verification.


### ComboBox: timed reveal and arrow replay

WGC uses the native popup HWND through one collapse/reopen cycle. The
same HWND is reused in winui-combo-cycle-184031 and -184105. At the
275 physical-pixel center-right slice (alpha >= 128), both repeat:
first visible interval [38,195] at approximately 89/96 ms after the
UIA Expand request, then [0,237] on the next captured frame, and
[0,311] approximately 208 ms after the first visible frame. The
native close call hides the popup from Window Capture in these takes;
there is no usable native close trajectory yet. Do not treat this
as matching close behavior.

AwA uses a 225 ms asymmetrical clip, mirrored around the selection,
with fast short-side reveal and slower long-side tail. The tint is
drawn during motion; the expensive live backdrop is applied at rest.
The animation only starts after the popup reports a laid-out anchor.
Candidate cold take awa-combo-tint-only-reveal-184358 starts showing
earlier than the previous acrylic attempt, but skips early phases.
After one warm-up and the layout gate, awa-combo-ready-reveal-184514
has continuous animation frames and a long-side tail of about 200 ms.
Its input-to-first-frame latency and its first visible extent differ
from WinUI. The comparison thresholds use transparency in the native
popup and changed light areas in the candidate parent; strict replay
still requires comparable composition and pixels.

Chevron uses sampled displacement from the existing upstream 60 Hz
composition: 150 ms down, 300 ms rebound with overshoot, pointer-only,
disabled for reduced motion. In matched 200% guarded pointer takes
winui-combo-chevron-motion-184251 and awa-combo-chevron-motion-184257,
both travel about four physical pixels down; AwA arrives about 25 ms
later in that take. On ordinary AwA release the popup obscures the
arrow in the captured parent. In matched cancellation takes
winui-combo-chevron-cancel-184527 / awa-combo-chevron-cancel-184532 the
popup does not open: rest centroid 23.27 px, peak rebound 21.70 px
on both; peak is at about 120 ms native versus 141 ms AwA after the
leave/release marker. Relative motion matches the source but timing
does not yet pass strict comparison.

Long-list initial scroll now centers selected rows when space permits,
without pulling manually scrolled content back; regressions cover two
different deep indices. The parity matrix labels ComboBox diagnostic,
not a strict pass.


### ComboBox: option text baseline (200% light)

For the settled Green comparison (winui-combo-green-182610/0.png,
awa-combo-acrylic-182756/5.png), luminance threshold 155 in the
left text ROI showed all four labels 2 physical pixels lower in AwA.
Keep the 33 DIP plate and 37 DIP row pitch unchanged; move the text
1 DIP higher via a balanced change to the block paddings. In
awa-combo-text-baseline-184747/9.png the four vertical glyph extents
now match exactly: Blue 22..42, Green 23..42, Red 22..42, Yellow
22..42. Yellow's leftmost dark pixel remains 1 px off and the
other contours/fonts still differ in edge coverage. Full aligned
Green row: 18003/24816 pixels still differ; mean max-channel error
4.402 -> 1.471 after the baseline fix, versus 9.162 before acrylic.
This is not a strict pass.


### ComboBox: dark mode, RTL, and viewport clamping

Temporarily use the official Gallery's local ThemeButton, not Windows
system settings, and restore it after capturing. Dark reference
winui-combo-dark-face-185058 and winui-combo-dark-popup-185059; candidate
awa-combo-dark-185105/8.png and awa-combo-dark-refined-185200/7.png.
Trigger interior #2D2D2D matches. The 6x32 dark pill has 172 full
#4CC2FF pixels on both. Modal unselected/selected interiors change from
#2B2B2B/#373737 to #2E2E2E/#3A3A3A, matching the reference modes. Whole
dark Green row max-channel mean error 2.825 -> 1.407; 16003/24816
still differ. Native noise pattern and glyph edges are not reproduced.
Actual layout tests now cover RTL portal direction, fit within the
viewport, and immediate keyboard reopen. High contrast headless test
checks a solid surface and selection semantics; no original
high-contrast framebuffer comparison was performed.

### DropDownButton: separate Email sample and compact menu

Official Gallery example:
https://github.com/microsoft/WinUI-Gallery/blob/main/WinUIGallery/Samples/DropDownButton/DropDownButtonPage.xaml
The default template uses the same 12 DIP animated small-chevron source:
https://github.com/microsoft/microsoft-ui-xaml/blob/main/controls/dev/DropDownButton/DropDownButton.xaml
Apply the shared animated vector to the text-only Email fixture
(`--parity-dropdown`) without rotating a drawn border. Framebuffer
winui-dropdown-185404, before awa-dropdown-185406, after
awa-refined-dropdown-185634. Native and refined outer box both 155x64
physical px at 192 DPI, before 158x64. With left-edge registration the
solid glyph bounds are x111..126, y43..50 (30 thresholded px) on both.
Arrow ROI (46x36): differences 132 -> 62; maximum channel error
156 -> 13, mean 5.989 -> 0.156. Edges are still not a strict match.
Pointer-phase and menu interaction regress independently; native
arrow frame replay for this control is not yet verified.

Actual popup winui-dropdown-menu-185731 and AwA captures
awa-dropdown-menu-185735 / awa-dropdown-menu-compact-185837.
No ComboBox-style overlay: first row begins 18 physical px below
the bottom of the button and 10 px from its left on both. Native
rows 176x56 with pitch 64 px; candidate was 236x64 with pitch 68 px.
The scoped flat MenuFlyout metrics now measure 176x56, pitch 64,
without changing the anchor or menus built using .fl-menu-item.
A half-DIP label adjustment follows measured one-pixel lower
baseline; material, programmatic focus paint, keyboard state and
the full lossless popup motion comparison remain open.


### Flat MenuFlyout: acrylic, focus, and measured downward reveal

Baseline settled menu row Reply (not the hovered Reply All) versus
winui-dropdown-menu-185731: awa-dropdown-menu-compact-185837 had
an opaque #FFFFFF panel and #F6F6F6 programmatically focused first
row; the native first/second interiors have modal #FBFBFB with
#FAFAFA secondary. Scoped acrylic tint and separate MenuFlyout
normal/hover/pressed/disabled keys give #FAFAFA (awa-dropdown-menu-
material-190135) for both quiescent rows. Mean max-channel error
on the aligned Reply row 8.694 -> 1.855, with 6759/9856 differing
RGBA pixels. Tray and drop shadow, text coverage, focus outline at
native keyboard focus, and noise are not yet exact. Keyboard
regression ensures arrow navigation, no hover fill on the keyboard
focused row, a visible outline, and return to trigger after
Escape and close completion. Reduced motion and system contrast
styles remain independent.

WinUI WGC included the same reused owned popup for two second-open
takes winui-dropdown-menu-cycle-190201/-190342. At the center alpha
slice, programmatic open first visible at 32-34 ms, starts at
0..103 px and settles at 6..205 px at 274-276 ms (242 ms from the
first visible frame). Native Esc closes the HWND's content before
usable WGC motion samples; no matching native close trace yet.
Now the flat AwA menu reveals down from the anchored edge with a
slight native-like vertical settle, rather than fading in the
whole rectangle. Warm candidate awa-dropdown-menu-cycle-190316:
19 ms first visible, the observed fill extends about 100 px, final
extent 200 px at 286 ms. With the 225 ms adjusted curve
awa-dropdown-menu-cycle225-190456: 19 ms first visible, within 1 px
of final extent at 261 ms (242 ms after first visible), exact
observed extent at 277 ms. Native uses alpha on the popup;
candidate uses light panel extent on the parent (dark glyph/outline
interruptions ignored). This verifies shape and rough duration,
not input-aligned exact timing. The candidate close uses an
Invoke toggle in this run, not native Escape; do not compare them
as equivalent input.

Independent Email arrow cancellation tests winui-dropdown-chevron-
cancel-190516 and awa-dropdown-chevron-cancel-190521 verify both
settle down about 4 px from the rest centroid (16.27 -> 20.27)
and overshoot to 14.70 px before returning. The original first
peak sample was around 126 ms; AwA around 131 ms, then stays
at the peak over extra frames. The recorded timings and frames
are not identical; this is a diagnostic motion result.


### SplitButton: text sample, divider, shared chevron

Microsoft sample:
https://github.com/microsoft/WinUI-Gallery/blob/main/WinUIGallery/Samples/SplitButton/SplitButtonPage.xaml
Template:
https://github.com/microsoft/microsoft-ui-xaml/blob/main/controls/dev/SplitButton/SplitButton.xaml
Native text sample explicitly has custom padding and minimums, unlike
the bare default control. At 192 DPI use official
winui-split-text-190734/0.png and the closed AwA `--parity-split`
fixture: awa-split-text-190736 before; awa-layered-split-text-190952
after. Bounds 278x64 -> 255x58, matching native. The provided
fixture sets the equivalent metrics via scoped split properties
rather than globally making every default SplitButton 29 DIP high.
The normal split part is 36 DIP wide including divider; use a
1 DIP strip composited over the face color, not over the surrounding
card. At the registered separator sample the candidate is now
#ECECEC, matching native (previous vector trial was #E5E5E5).
In the right-aligned 52x38 arrow ROI, 166 -> 62 pixels differ,
mean max-channel delta 7.914 -> 0.131 and max 156 -> 13.
The original and current strong chevron contours cover the same
rectangle and 30 thresholded pixels. Input regression covers ordinary
and toggle SplitButton: primary still invokes/toggles without
animating the chevron; secondary independently opens and animates.
The native open sample is a color-grid Flyout, whereas the current
fixture uses a basic menu only for behavior; they are not a matched
open sample. Checked/disabled/dark and exact motion remain open.


### Flyout: inline Empty cart sample, slide/fade, and fit

Official sample:
https://github.com/microsoft/WinUI-Gallery/blob/main/WinUIGallery/Samples/Flyout/FlyoutPage.xaml
Typography reference:
https://github.com/microsoft/microsoft-ui-xaml/blob/main/controls/dev/CommonStyles/TextBlock_themeresources.xaml
The ordinary Flyout renders in the verified owner HWND for this sample,
unlike ComboBox and MenuFlyout. Only open the demonstration, do not
activate its confirmation. At 192 DPI captures: winui-flyout-inline-
191603 and winui-fontdiag-flyout-inline-191747, before awa-flyout-
inline-191608; revised awa-theme-flyout-inline-191828,
awa-anchored-flyout-inline-191933 and awa-matched-flyout-inline-192024.

The native top Flyout starts above the trigger with a 4 DIP gap,
uses asymmetric vertical padding (15 / 17 DIP), a tinted translucent
surface and slide plus fade, not scaled text. The AwA generic Popup
path stays unchanged. Independent Flyout defaults use top/4 DIP and
a tight viewport collision margin, standard Fluent trigger styling,
a 333 ms edge-directed translation plus an 83 ms opacity phase,
and solid high contrast fallback. Background blur is applied after
motion so it need not be recomputed on every opening transform.
Reduced motion / AreOpenCloseAnimationsEnabled still disable motion.

The native heading accessibility reports Segoe UI Variable, 14 DIP,
weight 600, 664x38 px. AwA basic measured width was 643 px; the local
parity fixture (not global typography) adds .2 DIP tracking and uses
the corresponding 19 DIP line height, resulting in 663x38. The
trigger is 180x64 on both; confirmation button 279x64 on both.
After registering to the trigger, the heading is 170 px above on both.
The native panel is composited over actual Gallery content whereas
the fixture sits on a card. In a same-size approximate registered
ROI, mean max-channel delta 22.878 -> 8.839, with 100370/129904
different pixels after. This is a diagnostic, not exact pane parity.

For motion, compare changing pixels to each own settled capture
(abs max channel diff from closed >=20; within 7 of settled).
Native reaches 99% about 386 ms after invoke and 100% about 402 ms;
before, candidate is still about 76% at 727 ms; revised candidate
reaches 95% at 392 ms and 100% at 409 ms. The earliest motion and
intermediate shapes differ, and native Escape vs AwA second Invoke
are different close inputs. No strict pass. Added keyboard, viewport
and high-contrast behavior regressions. Other placements, precise
type shaping, background/noise and matched close remain pending.


### NavigationView: separate control baseline (not Gallery sidebar)

Official first NavigationView example `nvSample5` in
https://github.com/microsoft/WinUI-Gallery/blob/main/WinUIGallery/Samples/NavigationView/NavigationViewPage.xaml
At 192 DPI the sample container was 1164 physical px wide (582 DIP),
auto/minimal with its pane initially closed. After opening the sample's
TogglePaneButton, its first four rows measured (105,816), (105,896),
(105,976), and (105,1056), each 624x72 physical px. Sample left edge
97: native left inset 8 px (4 DIP), pitch 80 px (40 DIP). WinUI
capture winui-navigationview-auto-open-192229; the pane state was
restored after capture. These are not the Gallery sidebar captures.
Still need the same standalone AwA Auto fixture at 582 DIP with four
matching icon/text items and a matched pair of selection recordings;
current library NavigationView uses a different indicator path than
the already measured Gallery sidebar.


## Release gate: migrated self-drawn Windows frame

Requested as a final real-Windows acceptance pass, after the control
migration. Run on the final desktop Release binary, recording its build
and binary hash, Windows version, scale, and monitor arrangement.
Use an owned test window only; guard the exact executable, process,
window handle, foreground and pointer target before sending real input.
Do not test against the user's existing window, or mark synthetic
headless input or a successful build as real-Windows verification.

Required cases:
- Caption minimize / maximize / restore and normal-window geometry after
  restore; minimize/restore through the taskbar; close via caption and
  Alt+F4 (test process only).
- Double-click title bar to maximize and restore; drag the title bar
  and drag out of maximized state. Title bar controls must not initiate
  a move and the native system menu stays accessible (Alt+Space and
  context menu where appropriate).
- Hover over maximize and verify the Windows Snap Layout chooser is
  actually shown, select a zone, and check bounds. Independently test
  Win+arrow keys, Win+Z and drag-to-screen-edge (where supported); verify
  actual work-area placement and restore without overlapping taskbar.
- Live resize horizontally, vertically and diagonally through all four
  edges and all four corners; keyboard system-menu Size and Move;
  minimum size, cursor, opposite edge behavior, no clipped content,
  maximized chrome and restoration. Test on available different DPI
  and monitors if present and report missing live coverage explicitly.
- Use headless regression and native hit-test diagnostics as supporting
  evidence, not a substitute for shell UI and real input.

Existing tools/accept-window.ps1 is an earlier smoke test; it does not
cover Snap or all resize directions, hard-codes caption pixel offsets,
and does not guard every press/restore. Do not treat its existing output
as completion of this release gate. Keep the current file; add a guarded,
DPI-aware end-to-end harness or qualify its results case by case.


### NavigationView control: matching row geometry and layered motion

Native `nvSample5` at 582 DIP, with manually opened minimal pane,
four rows 624x72 physical px, pitch 80, inset 8 from pane left.
AwA `--parity-navigationview` before
awa-navigationview-auto-open-192528 had rows 572x72, pitch 80:
generic SplitView padding and border shrank the NavigationView
rows; a second toggle was drawn inside the minimal pane.
After awa-navigationview-geometry-192607: four 624x72 rows,
pitch 80, inset 8, control-strip buttons 80x72, no duplicate toggle.
Scope the padding/border reset to NavigationView's internal pane,
not the standalone SplitView control.

Standalone compact comparison at 728 DIP: native
winui-navigationview-full-motion-193255 and candidate
awa-navigationview-full-motion-193240 (the prior candidate was
78 px wide before removing the inherited inline border).
Each has 80x72 rows, pitch 80. The product NavigationView uses
separate row-clipped incoming/outgoing 3x16 DIP shapes; selection
measure occurs after the new layout so the previous row is
preserved. A geometry regression and framebuffer tests verify
the gap stays unpainted and reduced motion paints only the target.
After registration by the first marker, both show disjoint blue
intervals during 1 -> 2 and 2 -> 4, with no bridging in the
skipped row. Both settle to exactly (80..111) and (240..271)
in those respective takes at the strong-blue chroma threshold.
Thresholded steady geometry occurs at about 544 / 577 ms from native
SelectionItem.Select and 503 / 523 ms in the candidate InvokePattern
runs. Input types, rasterization and frame timing differ, so this is
diagnostic, not an exact dynamic pass. Native official window and
initial selection were restored.

The full product NavigationView is now independently tracked in the
matrix. Gallery-shell parity remains a separate entry. Native
pane texture, text baselines, RTL, high contrast, top-navigation
and exact motion remain to be compared under matched conditions.


### Windows self-drawn frame: Snap activation and eight live resize zones

This is an early real-Windows preflight for the two reported defects,
not the final migration acceptance. The test harness is
tools/accept-window-release.ps1; the previous tools/accept-window.ps1
remains intact. The replacement harness launches only an owned Gallery
binary, checks PID/executable/HWND/foreground before input, validates
each physical mouse target, and emits PASS/FAIL/BLOCKED with PNG and
JSON evidence. A blocked or unobserved case is not a pass.

The old hit-test hook reported a maximize hit but reset its press latch
on hover hit-tests, treated all other hit-tests as client area, and did
not enable the required overlapped frame styles. A genuine preflight
could not click maximize or resize either side. The new subclass binds
the actual hosting HWND, preserves original style on detach, extends
the client frame using WM_NCCALCSIZE, keeps the maximized content inside
the monitor work area, returns the eight DPI-scaled sizing hit tests,
and uses captured down/up for custom maximize. The native Windows sizing
loop remains responsible for edges/corners and the system shell handles
Snap Layouts. Reference:
https://learn.microsoft.com/en-us/windows/apps/desktop/modernize/ui/apply-snap-layout-menu
https://learn.microsoft.com/en-us/windows/win32/dwm/customframe

Evidence at 192 DPI on Windows build 26300:
- 20261217-194016-289: real caption maximize / restore, all eight
  edge/corner drags (opposite boundaries checked), and drag-to-left
  Snap passed. Keyboard cases immediately afterward were blocked
  when the shell's Snap Assist took foreground.
- 20261217-194205-260: the maximize-hover screenshot visibly shows
  the actual Windows layout picker, even though its initial UIA
  name search did not identify it.
- 20261217-194348-728: verified explorer.exe Xaml_WindowedPopupClass
  opened over the owned app after hover; clicked the first left
  zone and measured the app's DWM visible border at
  [0,0,1800,1704] on work area [0,0,2880,1704]. This proves the
  picker was not merely drawn: its choice moved/resized the window.
- 20261217-194427-985: Win+Left moved the test window into a real
  left region. Win+Right, Win+Z selection, Alt+Space keyboard Move /
  Size, title double-click and drag-from-maximized still need a clean
  real-input pass; later rehearsals halted when the owning test
  window was not foreground. The run detected one physical monitor,
  so cross-monitor / mixed-DPI remains untested. Taskbar restore is
  still separate from programmatic restore.

230 tests pass, including the eight Windows resize hit tests at
200%; latest desktop Release built with zero warnings/errors.
Preflight was not the final migration release gate.

### Windows release preflight: additional real-input results

- 20261217-195210-350: the regular Release passed title double-click
  maximize/restore, drag out of maximized, and actual Win+Right
  snap placement. Win+Z and Alt+Space Move/Size were not validated:
  neither test sent system keys after losing the verified foreground.
- 20261217-195228-059: isolated Win+Z attempt also stopped before
  input because the owned test window was not foreground.

### SelectorBar / SelectorBarItem: the selection pill grows in its own row

- Native: Microsoft WinUI Gallery 3.0.4.0, Basic SelectorBar,
  Recent / Shared / Favorites, light, 192 DPI. Item sizes in physical
  pixels: 180×80, 182×80, 206×80. Sources:
  https://raw.githubusercontent.com/microsoft/microsoft-ui-xaml/main/controls/dev/SelectorBar/SelectorBar.xaml
  and https://raw.githubusercontent.com/microsoft/microsoft-ui-xaml/main/controls/dev/SelectorBar/SelectorBar_themeresources.xaml.
  Auxiliary reference: local WinUIonWeb SelectorBar sample.
- In the native lossless sequence, the old pill disappears, then a
  new pill is revealed at the destination; it never travels between
  items. Width and opacity increase together. The resting size is
  32×6 physical pixels, with the central fill #0067C0. The stock
  template uses a 4 DIP width scaling up four times around the center.
- The standard AwA SelectorBar now uses an individual selection
  rectangle for the selected item instead of the shared sliding
  underline. Pivot retains its prior tracker. At 200% the fixture
  rows measure 179×80, 182×80, 206×80. Three independently aligned
  32×6 settled pill regions each have 18 / 192 RGBA differences;
  maximum channel delta 22. This is a contour comparison only.
- WGC captures: winui-selectorbar-motion-195406 and
  awa-selectorbar-motion-195604 under artifacts/parity-capture-tools.
  Both show separate item-local markers, but selection entry is not
  timing-identical. Final stable pill observed 236/255 ms from native
  UIA Select and 294/245 ms from AwA UIA Invoke. First AwA switch was
  delayed and the harness uses different UIA paths; these samples are
  not strict duration or animation passes. Unselected start, text/icon
  raster, dark/contrast/RTL and input-path-matched motion still need
  full comparison.
- Two framebuffer regression cases assert old/gap pixels immediately
  clear, new pill grows in place or settles instantly under reduced
  motion, and disabled items cannot be selected.

### Win+Z keyboard Snap zoning on the regular Release

- 20261217-200543-692: the keyboard path focuses Explorer's
  XamlExplorerHostIslandWindow on this Windows 11 build, rather than
  the pointer hover popover's Xaml_WindowedPopupClass. The fallback
  still requires a foreground Explorer HWND with a bounded rectangle
  anchored to the owned test window's maximize button. The app HWND
  was verified foreground immediately before Win+Z.
- 20261217-200602-946: PASS at 192 DPI using the ordinary Release.
  Win+Z opened the shell overlay; keyboard layout/zone choice moved
  the actual owned window to a work-area edge, with its measured DWM
  visible width in the expected layout range. See 09-snap-WinZ.png,
  06-snap-choice.png, and results.json. This is a real keyboard
  placement, not an overlay-only or programmatic move.
- Alt+Space run 20261217-200650-267 stopped at before-move, before
  emitting any shortcuts, because another window was foreground.
  This is not a product failure or a pass. The taskbar restore and
  mixed-DPI/multi-monitor checks are still open.

Regular Release: 232 tests passed, zero warnings, zero errors.

### ListView: plain single-selection sample and item-local marker

- Microsoft reference: Gallery 3.0.4.0 basic plain name sample,
  light at 192 DPI. The viewport is 700×800 physical pixels; first
  three items 696×80, contiguous 80 px pitch. Native #EAEAEA selected
  fill over #F3F3F3; 6×32 blue marker inset 8 physical px from the
  row, with no selection-only border. The focus indication is a
  different state (sources: official ListViewPage.xaml and
  ListViewItem_themeresources.xaml).
- Same ordinary Gallery binary plus explicit --parity-listview
  fixture gives a pre-change 688×80 item width and shows the generic
  ListBox blue selected border. The standard ListView override now
  occupies the native 696×80, paints the selected region inset, uses
  WinUI's selected/hover/pressed resources and its item-local marker,
  and keeps a separate keyboard focus outline. ListBox, TreeView,
  ItemsView and GridView use their previous styles.
- Capture directories: winui-listview-basic-200835,
  awa-listview-basic-200927 (pre-change baseline with UIA-induced
  focus), awa-listview-basic-201140 (post-change static starting
  state and real selection frames). Registered stable crop
  differs in 1132 / 47265 RGBA pixels (mean max-channel delta 0.492,
  peak 99); 20 / 192 differences in the 6×32 marker alone (peak 30).
  The pre-change capture includes a focus discrepancy and is not a
  strict static comparison. The new steady-state image is not exact.
- The same UIA SelectionItem.Select action transfers the selection in
  both apps. Outgoing/incoming markers coexist briefly in separate
  rows. The sampled new marker is settled at 161 ms native versus
  194 ms AwA on the recorded switch; no timing pass. Full selection
  modes (especially Multiple checkboxes), forced colors, keyboard
  focus, RTL, virtualization and the contextual/dynamic samples are
  still open for pixel parity.
- Added a framebuffer regression for full row geometry, an inset
  blue marker, the selected fill and no focus-free blue outline.

### ListView multiple-selection mode: inline check plates

- The official Gallery 3.0.4.0 Selection Support sample set to Multiple
  at 192 DPI has 796×100 physical item rows. The check plate is
  40×40 px and starts 28 physical pixels inside the row. Multiple mode
  uses a checked plate instead of the single-selection accent strip.
  Selecting two rows through UIA AddToSelection leaves them both
  selected and the third unselected.
- AwA standard ListView now shows the check plate and check glyph in
  Multiple mode using WinUI state resources and the existing row
  selection model. The adornment is decorative (no extra tab stop
  and no duplicate accessibility role). The existing ListBox and
  ItemsView implementations and single-selection marker are unchanged.
- Capture directories under artifacts/parity-capture-tools:
  winui-listview-multiple-201950 (native), awa-listview-multiple-202119
  (first implementation), awa-listview-multiple-202231 (revised).
  Candidate item rows and plate bounds match the corresponding native
  dimensions. The registered 40×40 selected plate differs in 151/1600
  RGBA pixels for each of the first two rows, down from 167/1600.
  Mean max-channel error fell from 5.794 to 1.365. The unselected
  plate differs in 320/1600 (mean 0.892, max 22). This is a static
  local diagnostic. Focus, full-row raster, pointer states, dark,
  contrast, RTL and time-matched animation are not strict passes.
- A framebuffer test covers two concurrent checks, removing one
  selection without removing the other, and no new tab stops.

### Remaining system interaction preflight

- 20261217-201851-146: Alt+Space preflight stopped before the initial
  shortcut when another window held foreground. No user-app input.
- The taskbar case now requires a uniquely renamed isolated process,
  no second Gallery window, a single Explorer taskbar button tied
  to the unique caption, and observed iconic → restored and foreground
  state after invoking that shell button. 20261217-202259-966 stopped
  before minimizing because the test fixture was not foreground.
  This is not a pass and must not be counted as programmatic restore.

### Windows media selection using AwAUI 0.2.22

- Upgraded the shared package version from 0.2.9 to the latest formal
  NuGet release, 0.2.22, including the Win32 backend. The complete
  Release solution, including the browser projects, builds without
  warnings or errors; all 234 automated tests pass.
- Both Gallery playback samples now use the window's AwAUI
  StorageProvider.OpenFileAsync. Windows displays the OS-owned modern
  file picker; the same API can provide streams on other platforms.
  Filtering preserves the application's media extensions. Cancel
  leaves the current source unchanged. The non-ASCII Windows path
  workaround remains in the stream path, with UI-dispatched completion.
- Windows native acceptance: artifacts/media-picker-acceptance/
  20261217-203203-483/results.json. The dialog was verified to belong
  to the isolated playback window and native class #32770. Selected
  two copies of Microsoft's packaged WMV demo with ASCII and Chinese
  filenames and verified advancing playback positions. Closing the
  native picker with Cancel preserved the selected video. No personal
  media was accessed. The reusable harness is tools/accept-media-picker.ps1.
- Reference: https://awaui.com/zh-CN/docs/platforms and
  https://www.nuget.org/packages/AwAUI.Desktop.Windows/0.2.22.
- The package migration requires final desktop chrome acceptance
  against the updated Release in addition to evidence from earlier
  AwAUI versions.

### Media transport auto-hide no longer leaves a black bottom slot

- Reproduced at 192 DPI with the reference Gallery's packaged WMV.
  Native video playback continued normally, but opacity-only hide
  left the transport control in the layout. At 4.59 s of capture
  the lower 231 out of 680 physical crop rows were near black across
  over 91% of the 220-pixel central stripe.
- Keep a non-overlapping transport row for the Win32 child HWND while
  visible, fade it for 167 ms, then remove the hidden row from layout
  so the video reclaims its height. While visible the slot uses the
  themed surface. If focus moves into the row the delayed hide is
  canceled; full-window mode keeps the exit controls visible.
- Same media, crop and scaling after the fix: 4 bottom rows in the
  same darkness threshold at 4.57 s rather than 231. Evidence:
  artifacts/media-picker-acceptance/20261217-203409-780/playerFrames
  versus 20261217-203556-600/playerFrames. Those residual pixels are
  not a reserved transport panel. The native picker, Cancel and
  advancing playback for both names also passed on the fixed binary.
- Added a headless layout regression proving that hiding the strip
  expands the video viewport to the entire specified height, and
  showing it again restores the prior viewport. Latest ordinary
  Release for the complete solution built cleanly, 235 tests pass.

### Chrome retest after AwAUI 0.2.22

- 20261217-203249-979 passed caption maximize/restore. A combined
  run's first left resize failed and later inputs halted on lost
  foreground; the follow-up 20261217-203700-268 passed left in
  isolation. 20261217-203724-932 passed all four edges and all four
  corners in the new regular Release. Each case records hit code,
  owned input point, before/after physical bounds and post-drag
  foreground ownership. For example, left returned HTLEFT and
  expanded exactly 64 px without moving the right edge.
- 20261217-203746-916 proved that Alt+Space started with the verified
  Gallery foreground and transferred it to Doubao immediately
  afterwards. The harness sent nothing else. No shortcut settings
  were changed; Alt+Space is blocked on this desktop, not a product
  pass or proof of a product failure.
- Optional -OpenSystemMenuWithoutGlobalShortcut posts SC_KEYMENU
  to the owned Gallery window instead of using Alt+Space, for a
  separately labeled native menu diagnostic. 20261217-203821-146
  stopped at the initial foreground guard even in this case. The
  taskbar and mixed-DPI portions remain open.

### TreeView: basic branch layout and single-selection chrome

- Microsoft WinUI Gallery 3.0.4.0 basic Work Documents tree, light at
  192 DPI. Native rows are 56 physical pixels on a 64 px pitch, with
  text beginning 80 px after the top-level row start and moving 32 px
  per child depth. The open chevron threshold extent is 12×6 px and
  the blue selection marker occupies 6×32 px, independent of focus.
  References: https://raw.githubusercontent.com/microsoft/WinUI-Gallery/main/WinUIGallery/Samples/TreeView/TreeViewPage.xaml
  and https://raw.githubusercontent.com/microsoft/microsoft-ui-xaml/main/controls/dev/TreeView/TreeViewItem.xaml.
- Updated basic TreeView to 28 DIP row height plus 4 DIP vertical gap;
  40 DIP expander zone and 16 DIP nested indent, mask-based chevron,
  WinUI row-state resources and separate row-scoped keyboard focus.
  The new fixture shows equivalent height, pitch, top-level width and
  first two indentation levels. The nested item paint area still
  narrows with indentation, unlike the native full-width row.
- Registered WGC static: winui-treeview-selection-204650 versus
  awa-treeview-selection-204846 in artifacts/parity-capture-tools.
  Chevron crop 36 / 247 RGBA differences (max 66); selected pill
  crop 24 / 192 (max 81); combined crop 6,119 / 109,020 (not exact).
  The root marker and chevron threshold bounds align.
- Native expand/collapse capture winui-treeview-basic-204416 had two
  content changes with UIA ExpandCollapse. Candidate real owned-window
  chevron clicks demonstrably collapsed and expanded the item in
  awa-treeview-pointer-205002. Input paths differ, so this is not
  strict motion parity. Headless test also verifies keyboard Left/Right.
  Current AwAUI 0.2.22 reports UIA ExpandCollapse on a branch but
  dispatches it as the tree item's click; the candidate UIA request
  did not fold a branch. Keep that issue open with multiple-selection
  hierarchy, dark/contrast, virtualized and RTL visuals.
- Updated-release Win+Z preflight 20261217-204303-829 stopped before
  the shortcut, because the owned window was not foreground. Prior
  true keyboard selection evidence remains a previous-version result.

### TreeView descendant selection now covers the full viewport

- Follow-up resolves the previous narrowed child-row diagnostic.
  Styled row chrome extends over the inherited group/virtualized item
  indent; the text and chevron still advance by 16 DIP per level.
  The scoped observer updates only inserted/changed tree elements
  and does not traverse unrelated trees or override their styles.
- Microsoft Gallery 3.0.4.0, light at 192 DPI: same child selected in
  winui-treeview-child-selection-210204 and
  awa-treeview-child-selection-210222. The registered blank left
  part of the selected row is 0 / 2520 differing RGBA pixels with
  #EAEAEA fill. The selected marker extents and main fill align;
  its contour has 24 / 192 differing pixels. Registered 345×56
  crop: 2132 / 19320 differ. Entire composite and font not exact.
- Geometry/keyboard regression covers regular and virtualized
  modes, including branch hide/show and re-created children.
  Taskbar run 20261217-210257-007 again stopped before minimizing
  because foreground did not belong to the test window.

### TreeView multi-select and three-state check animation

- Native WinUI Gallery 3.0.4.0 reference: winui-treeview-multiple-211011,
  192 DPI. UIA AddToSelection of one child produces a mixed parent;
  adding the second checks the parent, and RemoveFromSelection at
  the parent clears both children. The two box levels use 40×40
  physical pixels with a 32 px indent delta. Mixed uses a white dash,
  not a row selection background. The checked row has a subtle fill.
- AwA TreeView now supports None, Single (unchanged default), and
  Multiple. Multiple uses one focus stop per row, hierarchical
  checked/partial state, controlled SelectedKeys, deferred child
  propagation, plus independent visual glyphs. Both the normal
  Gallery TreeView page and --parity-treeview-multiple expose it.
  Existing expand/collapse navigation and virtual layout are kept.
- Matched UIA sequence in the final normal Release:
  awa-treeview-multiple-211846. Both child selections, full parent
  and removal of all descendants were affirmed from live UIA state.
  Registered 40×40 regions: unchecked 242/1600 (mean max-channel
  delta 1.007), mixed 110/1600 (1.566), checked 158/1600 (3.550).
  These local ROIs are not pixel-exact.
- Plate and mixed dash remain immediate; completed check draws in
  stages, clears with a fade, and skips both effects under reduced
  motion. Exact settled child ROI after UIA AddToSelection observed
  at 367.6 ms native and 353.1 ms AwA. Intermediate start and
  white-pixel coverage differ (40 native vs 22 AwA at threshold),
  so no strict timing/contour pass claimed. Framebuffer tests cover
  actual partial vs completed glyph with and without reduced motion.
- All 243 regression tests passed; entire desktop/browser Release
  solution built with no warnings or errors. Single-tree accessibility
  expansion bridge issue remains; no claim that multiple selection
  changes the expandable UIA bridge.

### Latest ordinary Release keyboard Snap retest

- 20261217-211859-166 PASS: the current AwAUI 0.2.22 Release opens
  the owned Windows Win+Z picker and a real keyboard selection
  places the window in a work-area zone. This supersedes the earlier
  pre-input foreground blocker for this Win+Z case.
- Taskbar 20261217-211936-953 reached actual minimize, but the shell
  did not expose exactly one button under the temporary test-caption
  lookup. No ambiguous button was invoked. This is not a product
  failure/pass; the taskbar identity proof is still incomplete.

### Current Release: restore from the real Windows taskbar

- 20261217-212331-829: passed actual minimize -> taskbar button
  click -> same HWND restored, not iconic, and active in the
  foreground. No ShowWindow restore was used.
- The isolated fixture assigns an ephemeral AppUserModelID before
  creating its window. The normal Gallery does not change its
  AppUserModelID. Explorer exposed the exact UIA identifier
  "Appid: AwA.FluentUI.Acceptance.<fixture nonce>" but did not expose
  InvokePattern. The harness therefore rechecked the exact process ID,
  shell button identity, physical bounds, hit-root and foreground,
  then clicked the verified taskbar location. No pin, user shortcut
  or taskbar setting was changed. Evidence: results.json,
  12-taskbar-identity.json and 12-taskbar-restored.png.
- Run this independently with:
  tools/accept-window-release.ps1 -IncludeShellInput -Only 'Taskbar*'.
  Alt+Space is still held by the alternate launcher on this machine;
  the separate bypass test 20261217-212353-619 stopped before input
  when the test app was not foreground.

### ProgressRing: measured spinner cycle and determinate arc

- Microsoft WinUI Gallery 3.0.4.0, both 60×60 DIP at 192 DPI.
  Indeterminate reference winui-ring-indeterminate-212622; determinate
  reference winui-ring-determinate-212628. Candidate baseline
  awa-ring-indeterminate-212654 and awa-ring-determinate-212700.
  Primary sources:
  https://raw.githubusercontent.com/microsoft/WinUI-Gallery/main/WinUIGallery/Samples/ProgressRing/ProgressRingPage.xaml
  and https://raw.githubusercontent.com/microsoft/microsoft-ui-xaml/main/controls/dev/ProgressRing/ProgressRing.xaml.
- Fixed spinner activation drawing an arbitrary phase derived from
  the already-running UI clock. It now starts at its own zero phase.
  Calibrated normalized radius 43.8, stroke 9.25 and cycle target
  125 frames at 60Hz (2083.33 ms). Honor platform/UI media reduced
  motion by rendering a steady arc and stopping animation.
- Final awa-ring-indeterminate-213135 has first/second measured
  peak threshold coverage 1969/1991 px vs native 1997/1995; old
  baseline was 1652/1641. Two observed peak timestamps differ by
  2074.5 ms in both the reference and this candidate sample (old
  was 1999.5 ms). Measured absolute candidate first presentation
  is later in the trace; Toggle vs Invoke and initial GPU frame
  latency differ. No strict pixel or phase pass is inferred.
- Determinate ring intentionally retains its radius, width and
  update logic. The separately captured 120×120 crop showed
  441 / 14400 differing RGBA pixels at 55 and 211 / 14400 at 25
  (awa-ring-determinate-212943 vs reference). Final reference capture
  companion awa-ring-determinate-213141. Tests distinguish blank
  spinner starting frame with a nonzero root clock from steady
  reduced-motion rendering. Entire Release clean; 245 tests pass.

### ProgressBar (light theme, 192 DPI)
- Microsoft Store WinUI Gallery 3.0.4.0, Status & info > ProgressBar.
  Same 130-DIP width, 3-DIP bar against #F3F3F3; lossless 276x22
  WGC crop, measured 260x6 RGBA ROI. Corrected a 13px offset for the
  maximized reference frame; earlier winui-bar-* captures before
  214532 do not contain the full region and cannot be compared.
  References: https://github.com/microsoft/WinUI-Gallery/blob/main/WinUIGallery/Samples/ProgressBar/ProgressBarPage.xaml
  and https://github.com/microsoft/microsoft-ui-xaml/tree/main/controls/dev/ProgressBar.
- Running: winui-bar-running-214532 (269 frames), AwA baseline
  awa-bar-running-214515 (241), candidate awa-bar-running-214637
  (251). Gray rail visible in baseline 241/241; not in the native
  or candidate running sequences. Same two advertised lengths
  (40% and 60%) are maintained. Theme-derived rail only appears
  for determinate bars: center RGBA #868686 instead of #949494
  in this light background. Reduced motion keeps a stationary
  accent pill rather than running CSS indefinitely.
- Paused/error captures: winui-bar-interrupted-214539,
  awa-bar-interrupted-214521 (old), awa-bar-interrupted-214643
  (new). Settled error #C42B1C instead of #B10E1E; error ROI
  differs in 20/1560 pixels vs 1556/1560. Paused #9D5D00;
  sampled near 360ms the native amber interior has 186 pixels
  on the center row, candidate 190 vs previous 221. Residual
  edge blending and early transitions remain different, including
  handoff from the arbitrary incoming running phase; not strict.
- Determinate sequence: winui-bar-determinate-214544,
  awa-bar-determinate-214525 (old), awa-bar-determinate-214648
  (new). The native decrease (55 to 25) shifts the updated short
  indicator, rather than just animating width from the left.
  At representative ~100ms frames, native/old/new solid blue
  spans in the center are x18..79 / x1..68 / x25..87 respectively.
  Late in decrease the new candidate differs at 22/1560 pixels vs
  old 408/1560. This is a diagnostic, not phase-locked: reference
  uses UIA RangeValue/SelectionItem, candidate UIA Invoke. Settled
  edge antialiasing and timeline still differ. Dark/high contrast,
  other DPI, and mirrored RTL still require original captures.
- Repro: opt-in AwA desktop fixture --parity-progress-bar; default
  app unchanged. Regression coverage includes a stationary reduced
  motion indicator, no indeterminate track, and critical theme fill.

### Native window system menu (Release, 192 DPI)
- Acceptance 20261217-215008-402 verified the HWND's active system menu,
  native GUI Move/Size loop ownership, and resulting window rectangles.
  Physical left edge moved +66 px; width increased +44 px. System menu
  opened by the owned HWND's SC_KEYMENU, not Alt+Space; global conflicts
  are not bypassed in normal use and operating-system settings were not changed.
- Earlier mixed test 20261217-214930-340 used undifferentiated keys and
  did not resize. Confirm command entry and select the resize edge
  separately before asserting measured width. No product workaround
  or simulated geometry is involved.
- The latest hover identified Explorer's native Xaml_WindowedPopupClass
  in 20261217-214854-186 but it dismissed before a click. A rerun at
  214930-340 did not find the point in the overlay, so the ownership
  guard stopped. Do not infer a current-release hover-to-zone pass
  from those runs; the earlier Win+Z-to-zone evidence remains valid.

### Expander, basic downward sample (light theme, 192 DPI)
- Microsoft WinUI Gallery 3.0.4.0 Layout > Expander, first sample:
  https://github.com/microsoft/WinUI-Gallery/blob/main/WinUIGallery/Samples/Expander/ExpanderPage.xaml ;
  native template https://github.com/microsoft/microsoft-ui-xaml/tree/main/controls/dev/Expander .
  Physical width 457px, closed height 96px, open height 200px.
- Lossless capture root artifacts/parity-capture-tools; reference
  winui-expander-215656, baseline again without a focus adorner
  awa-expander-215912, candidate before background clip
  awa-expander-215953, final awa-expander-220147. Candidate fixture:
  --parity-expander; its separate off-crop automation button changes
  controlled state so the test does not paint a focus border on the sample.
- Put border on the header and body, rather than a stationary outer
  stroke showing beneath the sliding panel. Clip both backgrounds
  inside the border; center default body text; use an actual 48 DIP
  header and slim 12 DIP rounded chevron artwork. Both reference and
  final capture have #E5E5E5 on sampled header borders and body rim,
  as well as matching outer height; residual glyph and edge differences
  are visible in the pixel metric. The header now uses one full-width
  semantic button including the arrow, and separate HeaderControls
  still receive their own hit/click and do not toggle the expander.
- Settled RGBA differences: open region 9032 -> 2424 / 91400,
  closed header 3464 -> 1258 / 43872, closed chevron rectangle
  176 -> 63 / 1008. Mean max-channel difference in the open region
  8.694 -> 0.802. Content text baseline is now aligned and its
  left ink bound is within one physical pixel in this sample.
- Entrance remains behind the native compositor in these traces.
  Candidate uses a separate UIA Invoke rather than native
  ExpandCollapse, so neither timing nor frame equality is certified.
  Upward motion, focus, theme, RTL, and DPI matrix remain open.
  Reduced motion uses immediate visibility. Layout, arrow hit target,
  independent actions, expand/collapse, and all 248 tests pass;
  full Release build has zero warnings/errors.

### Expander, upward sample and keyboard focus (light, 192 DPI)
- The native Gallery switches to Bottom alignment for Up; this is a
  sample layout choice rather than a global Expander behavior.
  Verified physical closed rect 457x96 at x740/y598, and opened
  457x200 at x740/y558, with the body above the header. The closed
  title starts 40px below the open region top, and its header moves
  down 64px on expansion as the sample height grows. Candidate
  --parity-expander-up uses the matching 68-DIP minimum bottom-
  aligned slot and reproduces both measured positions.
- Native WGC winui-expander-up-221521 and candidate
  awa-expander-up-221651, registered to the open region top. Initial
  winui-expander-up-221449 crops 40px of the body; initial candidate
  awa-expander-up-221510 uses top alignment and is not comparable.
  Final steady RGBA differs at 1258/43872 in the closed header,
  1195/43872 in the open header, and 2422/91400 in the full open
  region. The open frame mean max-channel difference is 0.8053.
- Native recording reaches full coverage in the diagnostic center
  stripe at ~439ms and candidate ~376ms; near-middle reveal is about
  50ms ahead. Inputs were UIA ExpandCollapse vs UIA Invoke and
  the first actual paint / RPC delay differs. Keep the native
  source timeline and don't calibrate absolute timing from this
  comparison alone. Close geometry and screenshot reviewed.
- Reproduced a separate lost-focus bug: with reduced animation,
  content gets unmounted before the close effect can see focus.
  Detect whether the focused element is in the body before updating
  the tree, and restore the title button only if focus was not moved
  elsewhere. Added Up and Down controlled-close tests; both failed
  before the fix and now pass. Entire Release clean; 250 tests pass.
- Native window hover replay 20261217-221734-420 used the low-latency
  verified HTMAXBUTTON path, but the foreground guard stopped
  before pointer movement. No new hover-zone pass is inferred.

### TabView selection and keyboard (light, 192 DPI)
- Microsoft WinUI Gallery 3.0.4.0 Navigation > TabView, first dynamic
  sample; Window Graphics Capture winui-tabview-select-221839.
  Verified 2090px sample width, 480px equal base tab width with
  selected outline overhang, 64px high strip tabs, 64x48 Add/Close.
  References: https://github.com/microsoft/microsoft-ui-xaml/tree/main/controls/dev/TabView ,
  https://github.com/microsoft/WinUI-Gallery/tree/main/WinUIGallery/Samples/TabView ,
  https://learn.microsoft.com/windows/apps/develop/ui/controls/tab-view .
- Comparable candidate fixture --parity-tabview uses real controls
  with matching width/names/document symbol. Baseline awa-tabview-select-222443;
  intermediate awa-tabview-select-222647, final awa-tabview-select-222850.
  Registered ROI x8..1545, y24..87 (98432 RGBA pixels), excludes
  different sample pages and surrounding Gallery card. Of the three
  selected states, native vs old differs at 75540/79393/83179 pixels;
  native vs final differs at 4927/4939/4924. Mean max-channel delta
  12.7891/13.4622/14.0308 becomes 4.7890/4.7501/4.7520.
- Matched max equal-width, label and close layout, selected fill and
  outline, outward join corners, and separators hidden beside selection.
  Removing the generic page entrance effect and animated selected
  chrome/text gives two discrete changes in the final WGC recording
  as in the native selection recording; old had 33 changes. Different
  UIA actions and sparse change-only WGC sampling preclude exact time
  or pixel equality. Remaining visible differences include glyph and
  border antialiasing and close/icon placement by approximately 2px.
- Left/Right move focus, not selection, skip disabled tabs, do not
  wrap, and can reach Add. Enter selects. Closing hands focus to a
  remaining tab (or Add when empty) if focus was inside the closed
  header/page, without taking focus from outside. Added actual
  key-event regressions. Whole Release clean, all 252 tests pass.
- Separate official lossless add/close reference winui-tabview-close-222842:
  added only disposable sample Document 3, which was not selected
  by the Gallery's handler, then closed it and confirmed Document 0
  remained selected. 32 frames / 22 changes over the recording;
  candidate add/close and exact resizing cadence not yet compared.

### TabView addition and close (light, 192 DPI, unconstrained equal widths)
- Native Gallery's handler adds a temporary unselected Document 3.
  Both native sequences winui-tabview-close-222842 / 223715 were
  captured with UIA Invoke, then that document (and no other tab)
  was closed and Document 0 remained selected. Same candidate
  fixture policy, without changing the library's public AddTab
  selection behavior. Candidate baseline awa-tabview-close-223649;
  fixed awa-tabview-close-223826.
- The new slot is already laid out before the new content becomes
  visible. On the registered Document 3 title stripe, native contrast
  first rises at 600.9/610.6ms and is full at 934.2ms in the
  longer trace. A separate pre-fix fixture jumped straight to full
  contrast at 82.0ms. Added 525ms pre-roll (relative to mount)
  followed by a 333ms fade of inserted inactive items. Fixed
  capture first nonzero contrast at 622.7ms and full at 914.2ms;
  normalized opacity does not match every frame. Initial tabs,
  selection, and reorder don't replay this animation. The new
  tab remains immediately visible when selected/focused and when
  the platform prefers reduced motion.
- Close is fast in this native fixed-width sample; no exit fade was
  added. Native title disappeared between ~6 and 31ms in the
  second run (~25 to 42ms in first); the first sampled AwA post-
  close state was already removed at ~51ms. A remaining Add focus
  rectangle appears at a different location after UIA actions;
  focus appearance and exact exit phase are not certified.
- Covered addition, stable identity under reorder, close, and
  reduced animation with new cases. Release build clean and all
  254 tests pass. Narrow-width redistribution, drag animation,
  and other themes/scale remain open.

### 2026-12-17 22:57 — NumberBox inline, focus, and stepping
- Reference: installed Microsoft WinUI Gallery 3.0.4.0, Text → NumberBox → `NumberBoxSpinButtonPlacementExample`, Inline, light at 192 DPI. Official template uses a TextBox surface with 32 × 24 DIP horizontal repeat targets, Segoe symbol glyphs, and a blue focused lower edge. [Native template](https://github.com/microsoft/microsoft-ui-xaml/blob/main/controls/dev/NumberBox/NumberBox.xaml), [native behavior](https://github.com/microsoft/microsoft-ui-xaml/blob/main/controls/dev/NumberBox/NumberBox.cpp).
- Lossless evidence (within `artifacts/parity-capture-tools`): `winui-number-inline-224031` (6 frames, 4 changed), old desktop fixture `awa-number-inline-225407` (2/1), revised fixture `awa-number-inline-225701` (16/15). Both native and candidate Windows UI Automation Invoke verified `10 → 20 → 10` (fixture SmallChange=10). Compare equal locally cropped 286 × 118 px without sampling/resizing: native 2.png, old 1.png, revised 15.png. Exact RGBA mismatches decreased from 8,085 to 3,178 of 33,748; mean max-channel delta from 28.24 to 6.52. Caret phase and intermediate frames are not exact, and the official sample can grow its measured extent when the text changes.
- AwA replacement uses native glyphs, real 32 × 24 DIP hit targets, header gap matching the 118px physical control height, single editor tab stop, select-all on focus, and clear only with focus/nonempty text. Empty input no longer steps to zero; range-limited versus wrap or validation-disabled behavior and finite ARIA range properties follow the underlying value. Compact now uses a focus-scoped vertical overlay rather than permanently stacked buttons; its acrylic placement, boundary repositioning, separate native popup/WGC motion and repeated pointer hold are pending comparison. Hidden and Compact keyboard stepping (including PageUp/PageDown) and blur are covered in headless tests. No strict pass.

- Compact follow-up: native main-window WGC `winui-number-compact-225826` (4 frames, 2 changed) shows idle indicator, editor selection and clear on focus. The selected text is white on blue; the separate popup is not visible in this main-window capture (UIA UpDownPopup reported empty/offscreen), so this is not evidence of its geometry or motion. Candidate `--parity-numberbox-compact` matched field width to within one physical pixel, and `awa-number-compact-225918` (18/16) verified both 72 × 72 physical pixel buttons appear on focus and disappear on blur. The candidate selection is currently pale blue with dark text; indicator glyph size and native popup placement remain open. Full regression: 257 tests passed; full Release solution and final desktop fixture build each completed with zero warnings/errors.

### 2026-12-17 23:10 — NumberBox compact popup and selection evidence
- Native popup verified with Microsoft package PID, owner HWND, anchor proximity, and `Microsoft.UI.Content.PopupWindowSiteBridge` class. Its physical capture is 140 × 220 including shadow, with a 96 × 176 px plate (local x22,y6) and two 36 DIP rows spaced by 4 DIP. Relative to the editor the plate begins at approximately +163, −52 physical px. `winui-number-compact-owned-230723-popup` settled frame; `winui-number-compact-cycle-230928-popup` captures 3 compositor frames (2 changed) with actual hide and reopen, first reopen frame 23.8ms after UIA SetFocus. The main WGC capture cannot show this independently composed popup; no desktop capture was used.
- Updated AwA footage `awa-number-compact-230914` (19 frames, 16 changed). Geometry now roughly +163, −53 px relative to input, plate roughly 96 × 176, two 72 × 72 px targets. Replaced opaque white with backdrop material; diagnostic upper interior 68 × 60 ROI mean max RGBA channel delta 8.45→5.73, interior side strip 6.04→2.37, without resampling. Background behind the popup differs from the official Gallery. This is not a pixel pass, nor an input-aligned reveal analysis; lower hover differs.
- Measured native text selection exact fill #0078D4 in this setup; AwA now uses its theme selection brush and white glyphs (system Highlight/HighlightText in high contrast), replacing the pale default. The scoped framebuffer regression fixes the test accent and checks actual selected pixels. Neither high-contrast nor dark appearance is certified.
- Windows Snap hover-to-first-zone retest `artifacts/window-acceptance/20261217-231022-033` was blocked before any OS-wide input because the test window was not foreground. Do not infer any change from the earlier genuine keyboard Snap and resize passes.
- Full solution verification after Compact tuning and color regression: Release build zero warnings/errors, 258 tests passed.

### 2026-12-17 23:15 — TextBox caption, placeholder, and focused outline
- Native sample “Enter your name:” / “Name”, WinUI Gallery 3.0.4.0 light at 192 DPI. UIA SetFocus followed by SetValue("Fluent"), then restored original empty field. Lossless reference `winui-textbox-caption-231223` (33 frames, 5 changes); baseline AwA `awa-textbox-caption-231323` (15/14); revised `awa-textbox-caption-231418` (16/15, before a high-contrast-only selector guard cleanup; light images shown are diagnostic). Field 210×109 → 210×117 physical pixels versus native 210×118. Equal 210×118 native-pixel crop at x8,y8: cold placeholder 7,393→3,843 mismatches of 24,780; focused placeholder 8,646→3,603; filled 8,765→3,831. These still include different glyph rasterization/caret appearances and are not exact frames.
- TextBox now uses the native 8 DIP header gap, an active text-field surface with blue lower edge and no generic black focus ring, theme selection background and white selected text, and a 32×24 DIP cleanly centered Segoe symbol for Clear. The real input pipeline regression verifies entering “Fluent” shows Clear, clicking it empties the input and retains focus. The vendor AccessibilityTree.SetValue sets the input value directly, bypassing the ordinary component OnInput handler; the WGC UIA-filled screenshot therefore still lacks Clear and does not certify the actual input path. Need a guarded desktop physical-key capture, and investigation of the vendor access path is separate from theme work.

### 2026-12-17 23:29 — Editable ComboBox near the bottom and TextBox desktop input
- Official editable ComboBox Font Size (Combo3), Gallery 3.0.4.0 light at 192 DPI, initially 10. UIA verified all 14 numeric options are present and visible; the popup is immediately above the face near the viewport bottom, not overlapping it as the non-editable selector does. `winui-combo-editable-232630` and owned `winui-combo-editable-232630-popup`. Native row bounds 376 × 66 physical pixels, pitch 74. The layer is wider than the text input itself, spanning the full editable control minus a one-DIP inset on either side.
- Old code reused AutoCompleteBox's default prefix filter, which narrows the list on the current text; the editable ComboBox now keeps all options by default, preserves explicitly provided ItemFilter and the underlying AutoSuggest behavior, and seeds the edit text from the initial selection. The floating list chooses below if the complete measured list fits, otherwise the roomier side, and respects explicit height and viewport bounds. Acrylic/row styling and reduced-motion behavior are scoped to this popup only.
- Actual candidate `awa-combo-editable-232841`: after UIA Invoke all 14 rows visible above the edit field at 376 × 66 / 74 px pitch; preceding iteration `232812` used 372 × 66 rows. The methods differ (native UIA Expand against candidate Invoke). Border, glyphs, tint and input-aligned transitions remain unverified as exact. Headless regression confirms above placement + full versus explicitly filtered list, plus existing below placement.
- Actual TextBox edit path: `awa-textbox-char-232257` (18 frames, 17 changed). Send only ordinary character messages to the fixture-owned HWND, invoke the real Clear button, assert empty + editor focus. No global keys. The upstream UIA SetValue path remains separate. Native PasswordBox empty baseline `winui-password-caption-232319` 600 × 118 physical px (4 frames, no entered password); not compared with a candidate.
- Snap retest `20261217-232500-134`: standard exact-window focus request refused by Windows, so no mouse events sent. Keyboard Snap and the actual resize/restore passes are unchanged. 23:24 coverage report: 20/220 entries have candidate-vs-native visual diagnostics (19 with motion); 200 have no matched capture, 0 strict visual passes; functional tests are counted separately.

### 2026-12-17 23:39 — Editable ComboBox upward reveal
- Keep the near-bottom light 192-DPI Font Size sample with 14 options. Native popup class/owner/geometry verified again. Two native close/reopen captures: `winui-combo-editable-cycle-233622-popup` and full-height 80 px slice `winui-combo-editable-strip-233654-popup` (48 frames, 39 changed); close hides the window from WGC, so there is no useful native exit trajectory. On reopen, the lower edge is fixed and the top edge recedes upwards. Native 46.9 ms first visible interval y379–1057 (679 rows), top stable at y6 at 213.5 ms relative to the reported UIA call.
- The old AwA `awa-combo-editable-cycle-233700` faded the entire sheet and translated it without exposing the same cropped shape. Apply an above-placement-only inset reveal with fixed bottom and sampled progression; leave the unmeasured below placement distinct. Disable it under reduced motion. Revised `awa-combo-editable-strip-233859` (12/9): first visible at 46.7 ms (y391–1067, 677 rows), top stable at y20 at 213.3 ms; first and top times are close in this take, not exact intermediate phases. Candidate thresholds use bright pixels, native uses alpha and brightness. Candidate compositor omitted some intermediate samples and input types remain UIA Invoke vs Expand. These are diagnostics, not a strict pass.

### 2026-12-17 23:41 — Empty captioned PasswordBox
- Native Gallery light 192-DPI caption “Password”, hint “Enter your password”, empty. UIA focus only; never accessed a real password or typed into the control. Native `winui-password-caption-232319` (4 frames, 3 changed), AwA baseline `awa-password-caption-234010` (14/13), AwA revised `awa-password-caption-234033` (15/14).
- Candidate reuses the TextBox header spacing and focused blue lower border. No changes to masking, reveal/pointer, clipboard, or sensitive input code. Measured candidate height 109→117px vs native 118px at 600px width. For equal unresampled 600×118 interior crops, idle mismatches 17,430→7,227 / 70,800; focused 20,909→7,573 / 70,800. The first compositor focus frame arrives ~77ms in both take pair; sampled caret phases and fonts still differ. Exact animation, masking/reveal and other color modes/DPI are not verified.

### 2026-12-17 23:54 — InfoBar wide and four severities
- Official Gallery 3.0.4.0, first InfoBar sample light at 192 DPI. WGC `winui-infobar-wide-234317` (43 frames, 2 changes), AwA old `awa-infobar-wide-234404` (16/2), AwA geometry/close-symbol take `awa-infobar-wide-234445` (17/2). The collapsed/open states were discrete in both crops, not an added cosmetic fade. Native first visible close ≈96.6ms after Toggle and reopen ≈27.1ms; candidate ≈94.2ms and ≈15.3ms. Frame cadence/focus differ; do not mark strictly equal.
- Replaced made-up signs with the actual two-layer symbol font glyphs, measured plate from 1389×96 to 1389×100, and fitted the symbol close control. The 38×38 DIP button still calls existing programmatic close, cancellation, and close-reason contracts. Both pointer invoke and cancellation are covered in the headless tests. Typography retains renderer differences.
- Four severities were switched only through the official sample's severity selector and restored. Native `winui-infobar-severity-234525` (12 frames, 3 changes); AwA `awa-infobar-severity-234556` and repeated `234632` (4/3). All four modal interior colors match exactly: neutral #F4F4F4, success #DFF6DD, warning #FFF4CE, error #FDE7E9. Neutral whole-region 25,705→14,316 of 138,900 pixels different, mean max-channel residual 0.65. Icon ROIs are closest for Success, Warning, and Error; the information glyph geometry matches but its blue is #006FC4 in AwA versus #0078D4 in the reference. Do not hardcode an accent that would ignore the current user's theme.
- Still open: narrow/wrapped layouts, icon-hidden and action-button positioning in the official samples, dark and high contrast, and strict input-aligned replay.

### 2026-12-17 23:55 — Strict Windows half zones and InfoBar responsive group
- A focused parallel review found a real gap in earlier Snap results: `20261217-211859-166/06-snap-choice.png` was 1800×1704 physical pixels. The old 30–69 percent check accepted placement against the edge even though the Gallery minimum of 900 DIP (at DPI 192) prevented the exact 1440-pixel half. This corrects, rather than replaces, the earlier genuine shell-placement finding.
- Gallery-only min changed to 440×400 DIP, without reducing minima for consumers of the public window shell. The verified test now checks the DWM visible rectangle against all four requested half-work-area edges. Both keyboard Win+Z `20261217-235410-923` and genuine maximize-hover / Explorer popup pointer selection `20261217-235431-437` recorded exact [0,0,1440,1704] at 192 DPI on a single 2880×1704 work area. Maximize/restore and all eight borders/corners retest `235616-034` passed before the narrow-caption fix; the minimum-fit case found a clipped close affordance. The caption strip is now pinned to the right edge and reserves its size while toolbar/title shrink; real combined retest `235726-569` was foreground blocked, without injected input. A targeted headless test with a 440-DIP window and oversized title/search/tool content verifies the right-aligned close button remains actionable. Mixed DPI/multiple displays remain open.
- InfoBar now chooses row versus stack for the complete group using children constrained individually by the actual panel width, instead of independently flex-wrapping title, message, and action. Independent original long baseline `winui-infobar-long-234745` (1676×226, 48 frames, 2 changed), first AwA stack `awa-infobar-long-235143` (1676×237), adjusted vertical metrics `awa-infobar-long-235351` (1676×226, 16 frames, 2 changed). Both cameras cropped the left 1239 pixels without scaling; right close button tested separately in the wide specimen. Headless tests verify stacked left edges, vertical action spacing, and reversibility to one row after widening. Matching outer height is not exact typography or timing.
- A separate WinUI accessibility/functionality fix keeps original ComboBox option objects in ItemsSource, including distinct options with duplicate display labels, while default display templates preserve labels and custom templates. Verified original-object filters and disabled semantics in three tests. It is not a visual or keyboard-transition strict pass.

### 2026-12-18 00:08 — ToggleButton matched state sequence
- Official first ToggleButton sample, light 192 DPI, verified class/ID/pattern and restored controls. Native `winui-togglebutton-states-000554` (42 frames, 25 changed); AwA `awa-togglebutton-states-000648` (32/21), calibrated `awa-togglebutton-states-000732` (33/23). All captures use scoped UI Automation Toggle for checked→unchecked and the separate fixture enable check box, no global input. True settled colors match #0067C0 blue, #FBFBFB normal and #F5F5F5 disabled at the sampled paint point. Equal native-pixel 214×64 crops differ by 806, 809, 842 and 705 pixels across initial unchecked, checked, unchecked again and disabled. The timing edit does not alter those settled pixels.
- Native checked fill progressed across about 100 ms between first captured unchanged and fully settled frame; old AwA about 75 ms, the scoped checked transition now 100 ms in its reference capture. Input-to-frame delay still varied (27.7→127.7 ms native; 46.8→146.8 ms candidate), so this is not a strict motion pass. Uncheck easing also scoped, and reduced-motion preserves immediate state. The new framebuffer test verifies visible accent and actual aria-pressed changes without depending on Windows timing.

### 2026-12-18 00:13 — RatingControl: measured star baseline
- Official Simple RatingControl (caption “312 ratings”), light 192 DPI, rating 0/unset → 4 → 2 → 0, via scoped native UIA RangeValue, then restored. Native `winui-rating-states-001026`; old AwA `awa-rating-states-001127`; revised `awa-rating-states-001210`. Updated AwA used fixture buttons and verified prepared control values via actual UIA RangeValue readback; no global input. All states stable, transition capture sparse, not strict motion.
- The glyphs were centered inside the entire input target, placing them ~16 physical pixels too low. Native content is top-aligned inside a 32 DIP input target. Keep the input hit area and move only the rating content; caption vertical and font width residual adjusted independently. Same 365×64 unresampled region: unset differences 4,255→1,628, four stars 5,359→1,292, two stars 4,807→1,460 of 23,360 pixels. Selected glyph center uses #0067C0 in both. Gaps remain in antialiasing, pointer-motion paths, themes and caret-independent interaction states; no strict pass.

### 2026-12-18 00:22 — InfoBadge icon, value, and dot
- Official Gallery second InfoBadge example, verified sample selector and restored the original style. Light/192 DPI `winui-infobadge-styles-001823` (15 frames, 3 changes), old AwA `awa-infobadge-styles-001952` (4/3), revised `awa-infobadge-styles-002019` (4/3). The native badge elements are decorative and not listed independently by Windows UIA, so the native crop is constrained to the measured sample panel next to its unique scoped styles combo. In AwA the test drive uses a fixture button; not strict input alignment.
- Official sample uses a 32×32 physical pixel icon plate, numeric pill roughly 36×32, and 8×8 dot. AwA now recognizes the private-use symbol as a real Segoe icon and uses the 16 DIP plate (38→32 physical px), preserving the existing numeric 36×32 and dot 8×8. This restores native spacing of the three badges in the sample. Equal unresampled 174×48 sample view mismatch improved from 1,254→546 Attention, 1,104→443 Informational, 1,172→491 Success, 1,134→506 Critical. The color values in the fixture were explicitly drawn from the official sample; this does not certify automatic style mapping, high contrast, or perceptual equivalence. Remaining differences include antialiasing, inner glyph placement and background around the badges.
- Minimum-size post-titlebar latest true Windows retest `20261218-002103-739` was stopped at foreground guard, no OS-wide input; prior exact two Snap proofs and narrow headless regression remain valid. No new window failure was observed.

### PipsPager, standalone horizontal, Windows Light, 200% (2026-12-18)

- Native WinUI Gallery 3.0.4.0: winui-pipspager-states-003443 (40 WGC frames, 3 pixel changes). Official standalone TestPipsPager2 has 10 logical pages, five visible; UIA Invoke selects pages 2, 3, and 1 again, confirmed via SelectionPattern. Source for dimensions, theme and glyphs: https://github.com/microsoft/microsoft-ui-xaml/blob/main/controls/dev/PipsPager/PipsPager_themeresources.xaml .
- AwA baselines: awa-pipspager-states-003609, then awa-pipspager-states-003719, then awa-pipspager-states-003906 (19 frames, 17 pixel changes). Rail width went 328 to 216 physical pixels (native 216); individual horizontal pip hit areas are 24 x 48 physical pixels and arrows are 48 x 48. Uses 4/6 DIP circle glyph and 8 DIP arrow, themed foreground and discrete selected sizing. Corrected horizontal glyph rotation; the fixture reserves the previous hit slot at the first page but hides its disabled symbol to match the selected stock sample. No default global visibility behavior was changed.
- Initial settled image: 1,119 old mismatches (left/top aligned and padding flat background to common 344 x 80 band), 150 final mismatches on the identical 232 x 64 native and AwA ROI. Subsequent settled selection comparisons 890, 890 and 858 mismatches, including focus outlines on candidate UIA Invoke not present on the stock capture; focus was deliberately preserved, not hidden just for comparison. Both source images have the same crop background, #F3F3F3. No claim of strict animation or visual equivalence; keyboard focus, pointer, disabled, vertical, wrap, dark and other DPI cases need independent captures.

### Editable ComboBox: two independent blue treatments (2026-12-18)

- Native WinUI Gallery 3.0.4.0, Combo3 Font Size, current value 10: winui-combo-editable-left-004209-popup (50 WGC frames) and AwA win32 awa-combo-editable-left-004218 (14 WGC frames), both Light 200%. All 14 entries are visible in order on reopen, with measured row rectangles 376 x 66 physical px and 74 px pitch. In the settled third row, both captures have 172 fully covered RGB #0067C0 pixels at the blue selection pill. Both pill bounding boxes are 6 x 30 physical px for exact-color pixels and 2 px from the row's left edge. The exact-color pixels sit 18 px from the native row top, 17 px from the AwA row top. The native true edit rectangle is 740,1473,400,64; last row bottom 1462. The AwA accessibility edit rectangle excludes its separate dropdown button; its top is 1392 with last row bottom 1378. Do not compare that edit width directly to the native composite or equate raw screen positions.
- Text selection inside the focused input is different from the row pill and focus underline: official winui-combo-editable-cycle-233622 has 838 exact #0078D4 pixels at selected text 10; underline is #0067C0. Added scoped editable ComboBox ::selection using the system TextControlSelectionHighlightColor and system high-contrast foreground/background. With reference color pinned in a headless image regression, explicitly setting selection [0,2] paints #0078D4 and collapsing it removes those pixels. No automatic text selection was added just for the comparison.
- Stable row geometry and blue color do not prove overlay/shadow, exact channel values on rounded edges, keyboard versus pointer interaction or equal elapsed animation. Native UIA Expand/Collapse and AwA Invoke still differ in input path. The original matrix retains diagnostic status.

### AutoSuggestBox Basic sample, Light 200% (2026-12-18)

- Gallery official Basic sample Control1 contains native TextBox named Basic AutoSuggestBox, 300 x 32 DIP. UIA SetValue Fold returned Foldex and Scottish Fold in source order; zzq produced No results found, then Fold restored the expected two rows. Native winui-autosuggest-fold-005356 (main face) and -popup (stable 640 x 212 owned popup). Native first item 740,626,600,80, second 740,706,600,79; pitch 80 physical px; first row begins 4 pixels after the edit's bottom. Full control owner, reference Gallery version 3.0.4.0, and PopupWindowSiteBridge verified.
- AwA UIA ValuePattern setter changed text but did not open the popup, so the verified owned fixture button dispatches actual AwA input into the focused editor; it does not modify system input. Before: awa-autosuggest-fold-005507, rows 580 x 64 and 68px pitch. Interim awa-autosuggest-fold-005643 expanded geometry but still default Popper gap. Final awa-autosuggest-fold-005748 rows 600 x 80, 80px pitch with 4px after outer border. Final input element reports 596 x 60 physical inside a 600 x 64 physical face. Popup position and styles are scoped to portaled AutoSuggestBox only. Added a rendered headless assertion for input width/height, same-width suggestions, row height and pitch.
- Equal row geometry is not equal pixels: 73,336 out of 95,400 RGBA pixels differ in the aligned 600 x 159 list areas, including focus, tint, and glyph raster. Native popup capture is stable only; changing the number of items resized its separate HWND, invalidating capture of its motion. AwA fixture input path is not the same native UIA mechanism. Keep static diagnostic, motion not captured, and strict false. Search sample query/clear and arrow suggestion preview remain work.

### AutoSuggestBox search face and actions (2026-12-18)

- Native Control2 "Type a control name" has a 600 x 64 physical edit surface at 200%. Setting Split exposed ToggleSplitButton, SplitView and SplitButton in that order via UIA; its suggestions were above the edit in that run. Official reference: https://github.com/microsoft/microsoft-ui-xaml/blob/main/controls/dev/AutoSuggestBox/AutoSuggestBox_themeresources.xaml . Later face capture was refused because the native window stayed minimized; did not steal foreground. Do not treat that attempt as a pixel comparison.
- AwA places the 32 x 28 DIP search and delete actions in the same edit border, with independent identity across renders. Headless control test verifies actual input, one submission, deleting text without submitting, and retained editor focus. Clear uses the real text editor edit path. Latest candidate WGC awa-autosuggest-query-010523 (9 frames) exercised Split and observed the same three suggestions with 600 x 80 physical rows. The candidate popup was below in that viewport; its open path and exact idle/typed state are not yet native-equivalent. Arrow preview still does not reproduce the stock suggested-text behavior. The first Basic AutoSuggestBox static diagnostic remains, with no increase in strict or dynamic checks.

### ContentDialog, stock Save example, Light 200% (2026-12-18)

- Official WinUI Gallery 3.0.4.0 reference winui-contentdialog-save-010900, 21 WGC frames with 16 changed. Confirmed original stock title, body, unchecked checkbox and default primary. Invoked the sample launcher, then only the real native Cancel and verified the sample returned "User cancelled the dialog". Candidate awaui baseline awa-contentdialog-save-010955 and final awa-contentdialog-save-011323, final 12 frames with 6 changes, same UIA Invoke path on the owned fixture.
- At 192 DPI, native outer plate 640 x 440 physical pixels, centered. Candidate 840 x 446 before, 640 x 442 after; fixed 420 DIP was replaced with default max-content bounded to the template's 320–548 DIP, and width customization retained. FullSizeDesired no longer changes width. Title Y=681, body text Y=759, checkbox Y=797 and button Y=959 agree on both final runs. The title text width and glyph raster, unequal stock button widths and the smoothed plate corners still differ. Stock third button starts X=1552; candidate starts X=1541. Candidate text body and stock width are both 540 physical.
- Latest matching centered capture 656 x 456 contains 55,085 differing RGBA pixels of 299,136 (includes background margins; inner upper 620 x 270 has 9,723 differences). Native/candidate clocks remain independently recorded; no claim of synchronized phase, mask, opacity, or animation equality. Tests verify centered transformed geometry, width constraints and full-height behavior. Original previous evidence appended without changing other groups.

### CalendarDatePicker in December 2026, Light 200%

- Installed WinUI Gallery 3.0.4.0, stock empty Calendar / Pick a date sample. The button's scoped UIA Invoke was used to open the owned PopupWindowSiteBridge; no date was selected. Stable reference: winui-calendar-date-012508-popup, body screenshot top 468 pixels (whole owned window 640 x 744 includes shadow). Native empty face reports 222 x 118 physical pixels including header, and reference text scan from stable crop gives the date pitch 84 pixels. Source: https://github.com/microsoft/WinUI-Gallery/blob/main/WinUIGallery/Samples/CalendarDatePicker/CalendarDatePickerPage.xaml .
- AwA before: awa-calendar-date-012624 and -popup. Revised: awa-calendar-date-012827 and -popup, with header-to-trigger gap now 8 DIP, visible face 222 x 117 including header, group 600 x 706 excluding Windows shadow, and day row height and pitch 84 physical pixels. The candidate plate grew from 592 to 600 px. Metrics are scoped to this calendar picker popup, not the standalone CalendarView. Existing picker focus and cancellation channels remain.
- Stable 580 x 443 inner crop (centered horizontally, start at 10px from native popup top and 2px from AwA plate top) yielded 28,294 previous vs 20,767 revised RGBA differences out of 256,940. Remaining differences include glyph, outline, weekday row and radius details as well as unknown opener focus conditions. Native second Invoke did not act as Close; a later navigation attempt produced two coincident native overlay HWNDs, so only the previously isolated native stable popup is used. No date was selected and no timestamp/motion parity is claimed. Motion is not captured against a verified equivalent native cancellation.

### MenuBar simple File menu on Windows, Light 200%

- Native WinUI 3.0.4.0 sample Example1, winui-menubar-file-013419 and -popup. Sample File/Edit/Help widths 82, 87, 98 physical px at 64 high, and 16px gaps. File submenu options New/Open/Save/Exit each 176 x 56, with a 64px pitch and top row 10px below the File button. Captured through scoped UIA Expand/Collapse; no item action ran.
- AwA same-menu old capture awa-menubar-file-013504: heading widths 90/95/106, no separate gaps; submenu 252 x64 with pitch68. Latest awa-menubar-file-014148: headings 82/87/98 with gaps16; rows 176 x 56 on pitch64, 10px below File, same option text/order. MenuBar rules are scoped separately from the standalone flyout and nested submenus.
- Equal row geometry is still not exact visual parity: 43,421 of 43,648 RGBA pixels differ in the normalized 176 x 248 File item strip. Separate popup material, text rendering and exact elapsed appearance still require work. This is matched content with diagnostic evidence, not a strict result.


### MenuBar File surface and state brushes, follow-up

- Used the MenuFlyout family’s fill/foreground state resources for direct MenuBar entries instead of inheriting ComboBox brushes; scoped light/dark tint, backdrop blur and solid high-contrast fallback to this popup. No changes to standalone or nested menu presenters. Reference template: https://github.com/microsoft/microsoft-ui-xaml/blob/main/controls/dev/MenuBar/MenuBar_themeresources.xaml .
- The same Windows fixture recapture awa-menubar-file-015238 reported ten WGC frames (seven changed), File/Edit/Help widths 82/87/98 unchanged, and all four 176 x 56 rows at 64-pixel pitch with UIA open/close. Diagnostic settled comparison uses frames named 3.png in both candidates, last capture before collapse, 258.7 ms before-change and 266.3 ms after-change from the opening request. Reference is winui-menubar-file-013419-popup/0.png, same normalized 176 x 248 strip.
- Exact RGBA differences reduced 43,421 to 39,126 out of 43,648. Average absolute error per RGB channel reduced 6.5725 to 4.6901 for the full strip and 3.0769 to 1.0940 when every RGB channel in both images exceeds 230. This is a diagnostic color improvement, not exact material equality: text rasterization and desktop-backed acrylic remain different; no close or frame-phase parity claimed.


### HyperlinkButton Microsoft home page sample, Light 200%

- Official WinUI Gallery 3.0.4.0 HyperlinkButton page, Example1 Control1. Only the verified Disable hyperlink button checkbox was toggled; the link was not opened. Candidate production control in --parity-hyperlink has no destination. Both accessible targets measured 314 x 64 physical, cropped 338 x 88 with 12px surround at DWM visible frame origin (not the expanded maximized UIA window rectangle).
- Reference winui-hyperlink-control-020329 frames 0/21, baseline awa-hyperlink-control-020355 frames 0/12, final awa-hyperlink-control-020813 frames 0/12 (normal/disabled). Stock normal had no persistent underline. Original library defaults now match while Underline=true stays available. The sample thread reads the actual OS Dark2 / Light3 accent text shades, rather than derived colors; reference and candidate both have 830 solid text pixels in #003E92 normal and #9B9B9B disabled. Existing app control accent is unaffected.
- Exact RGBA differences on 338 x 88 crops: normal 2,428 to 1,084; disabled 1,449 to 929. Remaining pixels include glyph rasterization. The transitions were not compared for equivalent timing, no hover or keyboard-focus claim. Mark static diagnostic only. WinUI sample: https://github.com/microsoft/WinUI-Gallery/blob/main/WinUIGallery/Samples/HyperlinkButton/HyperlinkButtonPage.xaml .


### HyperlinkButton residual analysis (read-only)

At both colors, native winui-hyperlink-control-020329 and final awa-hyperlink-control-020813 have exactly the same 1,914 non-background glyph positions and the same 830 full-ink positions inside the identical 338 x 88 crop; moving the glyph by 1px worsens the mask. All remaining differing pixels are fractional coverage. Normal has 1,084 differences, maximum per-channel delta 20; disabled has 929, max 4. Both produce 17 blend grades and each AwA RGB grade maps consistently to exactly one native RGB grade per state, but the mapping shifts in opposite directions on the two foregrounds. A constant alpha correction or theme color change would damage already exact pixels. No renderer gamma, LUT, geometry, or other global changes were applied. Different text-renderer blending is a diagnosis, not a strict pass.

### RepeatButton, stock Click and hold, Light 200%

- Verified scoped UIA Invoke incremented the Microsoft Gallery sample counter by one (its page keeps a static count). Actual AwA --parity-repeat counter reported Number of clicks: 1 in the newly launched fixture. Verified checkbox disables the real sample before starting each separate settled capture. No native long-press or Space input was injected. Source: https://github.com/microsoft/WinUI-Gallery/blob/main/WinUIGallery/Samples/RepeatButton/RepeatButtonPage.xaml .
- Native winui-repeat-control-022339 and -disabled/0.png; candidate baseline awa-repeat-control-022242 and final awa-repeat-control-022534 plus -disabled/0.png. Faces 224 x 64 vs 223 x 64; removed a one-physical-pixel vertical baseline difference with a scoped half-DIP padding transfer. At y34..54, normal ink y-bounds and sampling counts now agree. Both now show matching key interior colors including RGB251 normal fill, RGB245 disabled fill, RGB27/RGB157 main ink. Stable common 223 x 64 ROI (x12,y12 on both): 839 normal and 737 disabled exact RGBA differences. The residual one-pixel width and subpixel edges prevent strict parity.
- AwA default changes from 500ms/33ms to the documented native 250ms/250ms; programmatic Delay and Interval overrides remain intact. ManualUIClock tests assert 249/250 and 499/500ms boundaries and no repeat after mouse or Space release. This is timed AwA behavior, not matched desktop playback. Native defaults: https://learn.microsoft.com/windows/windows-app-sdk/api/winrt/microsoft.ui.xaml.controls.primitives.repeatbutton.delay and https://learn.microsoft.com/windows/windows-app-sdk/api/winrt/microsoft.ui.xaml.controls.primitives.repeatbutton.interval .


RepeatButton follow-up: Microsoft WinUI's RepeatButton::Initialize explicitly sets ClickMode.Press (https://github.com/microsoft/microsoft-ui-xaml/blob/main/dxaml/xcp/dxaml/lib/RepeatButton_Partial.cpp). The original AwA wraps its native control timer, whose non-repeated ordinary mouse activation follows release and suppresses the trailing release after a repeat. 250/250 ms locks the repeat timetable, not the first immediate press event. Preserve this remaining contract difference before claiming functional parity.


### SplitView, official Inline sample, Light 200%

- Official Gallery SplitViewPage uses 400×300 DIP component, left pane 256 DIP, option toggle IsPaneOpen and Inline selected at runtime. UIA toggled only that option and restored it. Scoped reference winui-splitview-controlled-024221/0.png and its separate -closed/0.png. Native crop anchored to PaneHeader with x margin 60 DIP; native visible fill edge x510 in this crop. AwA baseline awa-splitview-controlled-024454 and -closed, revised awa-splitview-controlled-024647 and -closed.
- Standalone AwA now lets the host background show through (no inappropriate white card or frame), leaves Inline pane content padding to the consumer, and exposes a PaneBackground CSS brush property. NavigationView keeps its separately established chrome and its popup styling. Real unchanged opening remains 256 DIP; when closing the real AwA content title moves 512 physical pixels. Stable sample pane #F2F2F2 and host #F3F3F3 match stock surface; final fill edge x512 vs stock x510 in the chosen crop. The extra 2 px may include native origin/inset rather than different OpenPaneLength.
- On 800×280 comps open differing RGBA 92,129→13,168 and closed 223,981→4,115; exact icon/text rasterization and the left visual origin remain different. Headless verifies custom pane fill, native backdrop and collapsed content position. Closing event data is not a phase-equivalent comparison. No strict or dynamic status is promoted. Reference: https://github.com/microsoft/WinUI-Gallery/blob/main/WinUIGallery/Samples/SplitView/SplitViewPage.xaml .


### BreadcrumbBar custom collection sample, Light 200%

- Installed WinUI Gallery 3.0.4.0 second sample (BreadcrumbBar2): Home/Folder1/Folder2/Folder3. Its actual nested Folder1 button invoked through UIA; the source removed Folder2/Folder3 and marked Folder1 as final. The named stock Reset sample control restored its collection afterward. AwA equivalent --parity-breadcrumb uses ObservableCollection item data and invokes an actual callback by original index, no filesystem navigation or external links. The new library implementation processes ItemsSource, retains ItemTemplate, subscribes to collection changes (with mounted cleanup), and updates focus/current item from the rendered path. A headless regression also checks append after truncation.
- WinUI bar=463 x 50 (its measured width covers many actual crumbs only); old AwA rendered 64 high and excessive gaps. Revised templated item targets are 50px high; initial glyph range x4..456/y19..39 vs native x5..458/y20..40, previous x18..579/y26..47. Actual same UIA truncation successful. Reference winui-breadcrumb-controlled-025723, initial candidate awa-breadcrumb-controlled-025808, final awa-breadcrumb-controlled-025934, each 0.png and its independent -short/0.png. 720 x 88 crop RGBA differences 5,373→3,454 full path, 3,075→1,712 truncated. Remaining glyph details, separator, focus ring and width/wrapping may differ. The shortened candidate has focus decoration unlike the official scope; full display width and wrap/overflow behavior are not certified.
- No native kinetic/keyboard paired frame attempt; treat as matched interaction and static diagnostic only. Source sample: https://github.com/microsoft/WinUI-Gallery/blob/main/WinUIGallery/Samples/BreadcrumbBar/BreadcrumbBarPage.xaml .

### TimePicker Arrival time empty face, Light 200%

Official WinUI Gallery Example2 uses Arrival time and a 15-minute increment. Native winui-timepicker-arrival-031414/0.png, AwA awa-timepicker-arrival-031603 and final awa-timepicker-arrival-031748 /0.png. Matching trigger 484 x 60 physical pixels and a 492 x 114 normalized crop. AwA now has the correctly localized English hour/minute empty prompts for the en-US fixture and independent 30 DIP sizing. Top/side RGB229, bottom RGB204 and separator RGB236 verified; correcting the brush/background clipping reduced differing RGBA from 4,512 to 2,445. Font raster and remaining contours differ. No flyout opening, wheel, selection, commit, or animation comparison was performed. Official reference: https://github.com/microsoft/WinUI-Gallery/blob/main/WinUIGallery/Samples/TimePicker/TimePickerPage.xaml .

### Arrival TimePicker: live rolling and confirmation contract

- Windows WinUI Gallery TimePicker Example2 owner and exact Arrival time UIA; native two List controls, 239 x 710 physical each at 192 DPI, native scoped Accept/Dismiss. WGC left crop winui-timepicker-wheel-032430/0.png from exact owned same-process PopupWindowSiteBridge, 524 x 836 physical total including shadow. The wheel showed nine rows (80 physical pitch). Only scoped cancellation was invoked; official time selection was not altered.
- In actual AwA fixture, awa-timepicker-wheel-032534/0.png displays the nine contiguous hours (23, 0..7 in that run), native-sized 239 physical wheel width, 720 physical height and matching row pitch. Real Cancel closes via its actual button. Native/our viewport, control glyph, material and opener position differ; the 10 px wheel-height difference and unmatched timeline preclude visual or motion equivalence. Time-specific sizing, unpadded hour wheel labels and surface token are scoped away from DatePicker.
- Headless deterministic cases at 18:15 verify only 00, 15, 30, 45 appear in the minute span, button and Escape discard draft changes, and button/Enter confirm once with no duplicate callbacks. This complements scoped GUI Cancel and is not desktop selection/animation proof.

### TimePicker 355-DIP rolling viewport refinement
Final actual AwA wheel awa-timepicker-wheel-033106 measured 239 x 710 physical, exactly the verified native Arrival time column dimensions; previous AwA height 720. Native and AwA row pitch 80 physical. Same Cancel success. AwA's new modal wheel plate base RGB251, closer to, but not equal to the native modal value RGB249 plus irregular noise. Focus state, foundation material, placement and time-aligned rolling sequence are not qualified. Avalonias separately authored version 0.1.0-preview.16 true Gallery trigger is 484 x 60 and native 15-minute rolling popup closes via real UIA Cancel; its existing 296-DIP popup continued to have 293-pixel columns in that test, not equal to this reference.

### 2026-12-18 03:39（192 DPI）TeachingTip：双按钮诊断
- WinUI Gallery 3.0.4 的第二例（非目标提示、允许在外部关闭）真机点击打开，UIA 实测内容区 494×216；标题/副标题分别 38 物理像素高。真实 Action button 219×64、Close button 207×64，两者间隔 16 像素。调用此例 Close button 后收起；未发现单独 PopupWindowSiteBridge，这次未做逐像素对比。
- 原库标题和副标题归入同一文本栏、图标独立，12 DIP 内边距；底部动作等分、间隔 8 DIP，允许外部关闭时省去未指定的标题区关闭按钮。隔离真机夹具用相同文案，两按钮等宽 286×64，间隔 16 像素；实际关闭操作通过。比原版明显宽，缩小外框/比较字体与材质尚未完成。夹具关闭尾尖但仍使用原库触发器作为实际位置基准，不能当成相同摆放或动画的证据。新增 2 项行为断言通过。
- 参考微软 TeachingTip.xaml、TeachingTip_themeresources.xaml 与 TeachingTip.cpp 的模板/按钮状态；本次不增加严格通过计数。

### 2026-12-18（原库）FlipView 键盘与导航尺寸
- 水平导航按钮使用专属样式，按 WinUI 横向模板声明设为 16×38 DIP、1 DIP 内侧距离，使用 Segoe Fluent 系统字形及 FlipView 的普通/悬停/按下颜色。键盘只处理控件本身和直属翻页按钮的左右键，不捕获幻灯片内容的箭头键。
- 3 项 Headless 回归验证首尾边界、禁用状态与焦点路径；含 TeachingTip 新用例后原库整套 290 项通过。不把声明与 Headless 断言当真机可见、逐像素或动画结果；正版 270 DIP 照片示例也不与现有 180 DIP 彩色 Gallery 示例直接比较。

### 2026-12-18 03:42（192 DPI）FlipView 真机功能补测
- 正版 Gallery 首例在未悬停快照中首项 Cliff 的控件实测 800×540，图像 800×532；没有在此快照中暴露导航箭头。
- 原 AwA 独立参数 --parity-flipview 实测自身容器 800×540、左右两按钮 32×76，各离内边缘 4 像素。通过隔离窗口的 UIA Invoke 实际跑第 1→2→3→2→1，两端禁用正确；不动用户前台键盘，不当作鼠标悬停态、箭头像素、配图或逐帧等价。

### TeachingTip 有目标与无目标样例不可共用固定宽度
- 同次正版 Gallery 3.0.4 在 192 DPI 下，第一例有目标、图标、两行文字、右上关闭，UIA 内容区 448×128，右上按钮 80×80 且实际关闭成功；第二例无目标、轻触关闭并有两个底部动作，实测 494×216。只改一个固定宽度无法同时对齐两例；下一步要还原各状态的内容测量、图标和不同位置的尾尖。

### 2026-12-18 03:52（192 DPI）TeachingTip 尾尖
- 以最终位置的实际 data-side 决定方向。20×10 DIP 双层 clip polygon 替换旋转菱形，外层沿用卡片描边、内层沿用表面颜色，不拦截指针；四方向与隐藏开关的 5 项新增回归全过，整库 295 项通过。
- 真实隔离窗口 --parity-teachingtip-targeted 的无损片 awa-teachingtip-tail-035212/0.png 可见向下的三角尾尖、连贯的卡片下边线，实际关闭按钮通过。仍未对齐主体宽度、焦点框与原生动画；不算严格通过。

### 2026-12-18 03:56（192 DPI）TeachingTip 持久提示的焦点与局部像素
- 微软 TeachingTip.cpp 只在可轻触关闭时自动把焦点给弹层。原库按该规则处理；显式 AllowFocusOnInteraction 优先，普通 Popup 不变。3 项新增焦点测试通过，原库一共 298 项。
- 正版 Gallery 图 winui-teachingtip-targeted-035238；AwA 与其同文案、同 Refresh 图标并仅在诊断夹具宽度定为 224 DIP。最终图 awa-teachingtip-targeted-glyph-035559，正文实拍底色从白到 #F9F9F9 与正版同；打开时不再在提示右上画明显黑焦点框；下方触发器仍可显示键盘焦点，与正版 UIA 打开状态不等同。
- 448×126 的整数平移局部诊断（正版 x11/y7；AwA x16/y70），还有 6,890/56,448 个 RGBA 像素不同，均值最大通道误差 7.863；比同一小区域最优平移旧字形/行距 7,004 像素、9.880 有改善。不算严格通过，主体默认宽度并未锁到这一个样例、其它布局和逐帧另验。

### 2026-12-18 04:00（192 DPI）FlipView 纵向导航
- 原 AwA 现在明确支持 Orientation=Vertical，不依赖上游仅横向 Carousel 的固定轴。专属 viewport 裁切真实纵向轨道；上下按钮/方向键、首尾边界及可选循环/指示点按所选页同步。默认横向保留既有上游实现。
- 独立真机 --parity-flipview-vertical：两按钮各 76×32，实际 1→2→3→2→1 与两端禁用通过；Release 无警告，原库全量 299 项通过。纵向拖拽/虚拟化尚未实现，不当作完整 WinUI 第三例，未比较逐帧。

### 2026-12-18 04:14（原库）纵向 FlipView 触摸与鼠标事件
- 纵向拖拽只在 Y 轴移动占优后捕获，鼠标/触摸跟随指针；释放才提交，短拖、回拖、取消和非循环边缘不跳页。受控只发请求，循环边界及子滑动区域保留。默认横向仍用 vendor Carousel。
- Headless 实际输入管线的专项 10/10（新增 6 项）通过，全库 305 项通过，桌面 Release 成功。测试让幻灯片内原生滚动子区消费触摸，实际 OffsetY 变更且不误翻页。没有真实触摸硬件、水平手势抢占或嵌套同轴父滚动器的真机证据；未声称虚拟化/逐帧完全对齐。

### 2026-12-18 04:17（192 DPI）SemanticZoom 真机换视图和输入
- 正版 Gallery 示例 Control1 真 UIA TogglePattern 往返（实物详情 On，概览 Off）；概览含 Fundamentals/Design/Accessibility 等，首项行实际 80 物理像素。原 AwA 隔离夹具实际缩小/放大按钮两次都换到了对应视图。夹具并非正版数据组，按钮与原生容器 TogglePattern 不是同一接口，未坐标配对、未逐像素或逐帧。
- 禁用、没有目标视图或已在目标视图时不消费父级 Ctrl 组合，父级已阻止的事件不硬抢；尊重减少动效并即时替换。专项键盘 3/3、原库整套 308 项通过，隔离 Release 零告警。触摸轮/讲义动画仍待真机对比。

### 2026-12-18 04:25 原 AwA RefreshContainer 输入边界
- 拒绝横向/错向、在可交互子控件上的起手，不在第一次 PointerDown 就捕获。沿有效方向过 6 DIP 且仍在 scroll 边缘才捕捉；真正释放坐标达条件才刷新，回拖/取消不触发。
- 5 项 Headless 实际 DOM 输入管线模拟验证：正确释放刷新一次、横拖/回拖/取消零次、子按钮单击保留。原库全量 313 项通过，桌面 Release 零告警。硬件触摸、嵌套同向滚动和视觉帧尚未真机核验。

### 2026-12-18 04:33（192 DPI）原 AwA 播放器与 InfoBarPanel 复验
- 原 AwA 最新独立 Release 静音夹具 --parity-media-picker-muted 保留原生文件选择/自动视频画面/隐藏控制条，控制器静音仅作用于夹具。工具 accept-media-picker.ps1 -MutedVerified 使用公开样本的已批准SHA256；选择英文/中文实际 Windows #32770、取消保留和两次播放进度均通过，证据 artifacts/media-picker-acceptance/20261218-043335-323。
- 同一老诊断中心条 710,48,220,680：artifacts/media-picker-acceptance/20261218-043237-902/playerFrames 完整保存149帧、127变化。上下半区各74,800个像素都随时间变化；最后边缘仍4行符合旧阈值（像素RGB均≤20占行超过91%），对照最初的231行黑槽。捕获编码曾超出旧等待，文件实际完整，已增等待上限并可用 -SkipFrames 单独复验选择器。不把静音结果当作声画同步或其它格式保证。
- InfoBarPanel 的标题和消息从普通 Div 裸文本改用带文本角色的真实 Label。窄/宽的旧布局与新布局严格相同的 Headless 测试持续通过；Windows 真机 UIA 实际看到 Sync completed 和 Uploaded three files 各一真实 Text，按钮仍独立。原整套316项，独立桌面 Release 零告警。

### 2026-12-18 04:39（192 DPI）SwipeControl 手势输入修复
- 原 AwA 不在按下就抢手势；只有方向允许且真正过阈值才捕获，另外触点不能劫持；按实际松手而非最后 Move 判断，取消恢复原边。Execute 只操作一次，子按钮、文本键和滚动不中断，连续 Move 不重建。10 项专项（含复用既有性能回归）、整库 325 通过。
- 真机独立 --parity-swipe-actions 用真实 UIA 先调用显式打开屏幕前缘动作，Archive 按钮实际 160×216，只执行一次且关闭。真机没有做物理 swipe（不是打开命令的等价输入）。微软真实 Gallery 第一、第二例有 Reveal / Execute 两类，官方 SwipeControlPage.xaml 的主面 500×68 DIP；本次测试不同尺寸未比较像素。拖动中动作显示/图标与动效另验。
- 核对上游依赖：项目 pin AwAUI 0.2.22，与使用时 GitHub AwAUI/AwAUI releases/latest 当前正式发布一致。未升级或做发布操作。

### 2026-12-18 04:46（192 DPI）SwipeControl 静止主面与未松手露出
- 原库真实模拟鼠标/触摸四边：越过有效阈值未释放时，真实 Headless 像素已露出预览托盘，隐藏部分不会点中或朗读；确认后动作可达并执行。连续位移零重建，反向切边、取消和已有子项输入均保留。专项15/15、全量330项过。
- 真实 WinUI winui-swipe-rest-044033/0 和同尺寸原AwA旧 awa-swipe-rest-044419/0、主题修正后 awa-swipe-rest-color-044632/0。原AwA面色RGB255→243=正版；以文字中心整数平移、避开四周边线的940×80内部裁区，严格RGBA不同75,200→1,433，RGB MAE 13.4086→1.5943。文字抗锯齿、边框和实机滑动/逐帧另验；只算诊断。
- 原 SwipeItem 新增可选 IconSource，不改动作名称；同文案验收入口提供官方例用的 Accept、Flag 字形。图标打开态暂未和真实 WinUI 同帧比较。

### 2026-12-18 04:48 原播放器额外文件名边界
- 原 AwA 可选静音验收用 --parity-media-picker-muted，控制器延迟创建并在测试组件退出时释放，正常 Gallery 不创建这一控制器。复验 -MutedVerified -SkipFrames -ReservedName，原生 Windows 选择器接受 literal#%23.wmv 及含中文的 # % 同名组合，实际两次视频进度推进，取消保留。最新证据 artifacts/media-picker-acceptance/20261218-044841-881。仍是同一已批准测试视频，静音，没有以 URI 编码替换选中的字面文件名。

### 2026-12-18 04:56 原 SemanticZoom 保留编辑
- 旧切换卸载详情输入，Headless 在正常及减少动效下均复现 Seed draft 回到 Seed。改成稳定控件槽，两侧状态保留，隐藏侧不参与焦点、可达树、布局或命中；250ms 进入的 ManualUIClock 中间帧与减少动效即时行为有专项。
- 8项相关专项与整库 335 项阶段全过。真实 Windows 在详情输入再切概览后返回，内容保持；隐藏时实际 UIA 不发现该编辑器，未宣称退出动画/完整视觉对齐。

### 2026-12-18 05:00 原 AwA ToggleSplitButton 真机修复
- 正版 WinUI Bullets：真实 TogglePattern 由 Off 到 On再恢复；WinUI实拍 winui-togglesplit-Off-045228 与 -On-045232，156×66。原库隔离--parity-togglesplit-bullets face158×66，旧 awa-togglesplit-On-045712 的箭头小区无亮白像素；修正后 awa-togglesplit-final-On-045938 中每通道至少240的箭画像素28个，正版26个。关状态不受作用域影响。两边大面基色 #005FB8 / #0067C0 仍不同，焦点场景/几何没有完整配对，未宣称严格像素。
- 图标主按钮之前的实际 UIA 名为问号，现真正的两个可访问 Button 读作 Bullets 和 Bullet alternatives。保留 vendor 私有/调用者 Ref，显式名字清除后恢复从内容生成。相关专项通过，整库341项，全 Release 桌面构建无警告/error。

### 2026-12-18 05:02 ToggleSplitButton icon-only 宽度复验
- 只将纯图标型 ToggleSplitButton 主按钮上下左右内边距中的左右各收 0.5 DIP；普通 SplitButton 和文本型不受此类影响。最终原 UIA 外框从 158×66 到 156×66，与正式 Gallery 的 Bullets 同为156×66；原两段分别84×66与72×66。Checked 按钮面改用 SplitButton 的资源链（含高对比），没有重写系统强调色。
- 46 项范围回归通过，桌面 Release 零告警。宽度匹配不抵消此前强调蓝的系统/样例不同值，不算逐帧或其它状态通过。

 
### 2026-12-18: Pivot programmatic direction
 
The email example uses the All, Unread, Flagged and Urgent headers from the Microsoft WinUI Gallery [Pivot sample](https://github.com/microsoft/WinUI-Gallery/blob/main/WinUIGallery/Samples/Pivot/PivotPage.xaml). Original AwA now picks the direction from the previous and **resolved** next index, including disabled-item fallback, when SelectedIndex is set after mounting. Selecting the same effective page does not remount it. User selection retains its existing event contract. Release regression: 342/342. This checks direction selection, not native full-frame timing or pixels.


### 2026-12-18: Pivot email body placement and native diagnostics

Authentic installed WinUI Gallery 3.0.4.0 at 192 DPI exposed the email Pivot at 1994x800, with tab top 92, height 96 and widths 100/198/212/190 physical pixels. Its initial body relative to the control was (24,188), 1946x612. AwA themed headless baseline demonstrated a missing 12-DIP horizontal inset and an extra inherited 12-DIP gap beneath the header. The fix is Pivot-only and preserves SelectorBar spacing. Isolated AwA Gallery --parity-pivot-email --software then matched the real body rectangle exactly at (24,188), 1946x612, and tab top/height at 92/96, after setting a 20-DIP minimum title line box. AwA tab widths remain 102/203/217/195; this is a geometry diagnostic, not font raster, active indicator, motion or strict parity. Full Release regression 343/343 after the main layout fix; final line-box change passed both Pivot-specific tests; isolated desktop Release zero warnings or errors.


### 2026-12-18: Pivot labels and selection ink, scoped true Windows crops

The user-supplied WinUIonWeb Pivot reference spells the header tracking as -.025em. Direct transfer made AwA widths 99/195/209/187 physical pixels at 192 DPI (native 100/198/212/190). The AwA-shaped calibrated value -.015em yields 100/198/213/190, previously 102/203/217/195, without moving the body or changing font size. These are layout widths, not evidence that the text outlines are identical.

Using WGC window-only crops artifacts/winui-pivot-all-ink-052426-642 and artifacts/awa-pivot-all-ink-052426-642, both blue indicators occupied x=24..75 and y=86..91 in the aligned 160x100 crops, with 308 blue-classified pixels and 292 solid stop-color pixels. Native stop color #0067C0; AwA #005FB8 under this palette. Antialiasing and text dark-ink coverage remain different; no forced global accent or frame equivalence.


### 2026-12-18: Pivot pipe changes with the selected header

WGC compositor captures at 192 DPI on the email fixture, All to Unread. Native sampled 47 frames (44 image changes) and exactly two blue-pipe geometry states, x=24..75 / x=124..273 at y=86..91. Old AwA 14 sampled frames showed 11 pipe states, including nine cross-header stretches. Replaced the shared moving strip with a decorative selection pipe hosted by the selected tab; body animation remains unchanged. New AwA 13 frames (11 image changes) shows only the same two native geometry states, with the same classified pixel counts (308, 896). Sources: winui-pivot-switch-long-052905-287, awa-pivot-switch-repeat-052823-363 and awa-pivot-switch-attached-053030-453. Native UIA call itself took around two seconds; no exact input alignment or body-animation match inferred. Color and rendered text remain distinct.


### 2026-12-18: Pivot separates body exit, entry translation and entry opacity

Using 192-DPI WGC, the native old page moved left from x=25 to x=17 while darkest ink rose from 26 to 185 (winui-pivot-body-switch-053254-343). Old AwA (awa-pivot-body-switch-053314-342) cut the old page and moved the new page too quickly. New AwA (awa-pivot-body-keyframes-053537-833, 47 frames, 41 changes) restores the outgoing x=25 to x=17, darkest ink 27 to 178, then an empty sample followed by the new page. First detectable incoming x=58 vs native 59; both settle at x=26. Composition uses 83 ms translation and 67 ms opacity on exit; 767 ms translation and 333 ms opacity on entry. Display and pipe commit together. Public selection remains immediate, rapid requests retain only the latest destination, and reduced motion bypasses the hold. Crop y differs by 1 px, AA differs, and strict animation timing is not certified. Release 345 tests passed.


### 2026-12-18: ComboBox closed keyboard navigation

Microsoft ComboBox MainKeyDown distinguishes navigation with a closed select-only trigger from expanded focus movement. Source: https://github.com/microsoft/microsoft-ui-xaml/blob/32788e80db681b12c12727128afaf9a9f3be588b/dxaml/xcp/dxaml/lib/ComboBox_Partial.cpp#L2848-L2882 . Original AwA no longer opens the popup on unmodified Up/Down/Home/End while focused and closed. Closed keys commit the real picker index and text, retain the focused trigger, skip disabled options and do not wrap or duplicate a callback at a boundary. Source positions remain distinct even for equivalent items. F4 still opens, and navigation in an already open popup still previews until Enter. Real routed input exercised via the desktop-style software headless host, not physical Windows keys. Full Release: 347 tests, including 20 ComboBox-specific tests. No new claim on visual close animation or strict parity.


### 2026-12-18: ComboBox committed and live keyboard selection

Microsoft's ComboBox API defaults to selection on commit, and offers Always to apply the new selected item when arrow focus moves in the open list: https://learn.microsoft.com/windows/windows-app-sdk/api/winrt/microsoft.ui.xaml.controls.combobox.selectionchangedtrigger and https://learn.microsoft.com/windows/apps/develop/ui/controls/combo-box . Original AwA now implements explicit Always for the select-only picker. It waits for the native event path to resolve the actual active descendant, uses that same row for the visual blue selection and model update, and leaves the dropdown open. It uses the stable opening row to position the popup instead of re-centering on each keyboard-selected item. Edge presses and confirming an already-committed item do not fire a duplicate event. The default/Committed mode still previews arrow movement and commits on confirmation. Routed headless coverage: 21 ComboBox checks, 348 full Release. Not evidence of editable Always or real Windows animation/physical keyboard parity.


### 2026-12-18: ComboBox search with the popup closed

The select-only trigger now honors IsTextSearchEnabled. Closed letter input selects the matching value without opening an overlay, accumulating a prefix for one second and restarting after timeout. New searches look from the next item, continuing searches include the current item; comparisons are culture-sensitive and ignore case and accents, and disabled results are skipped. Enter during closed search does not reopen the popup; Space after timeout still opens normally. Disabled search leaves both closed and open selection unchanged on printable keys while preserving explicit activation and navigation; the editable text path is unchanged. This aligns the closed behavior with Microsoft's character handling and ProcessSearch: https://github.com/microsoft/microsoft-ui-xaml/blob/32788e80db681b12c12727128afaf9a9f3be588b/dxaml/xcp/dxaml/lib/ComboBox_Partial.cpp#L3538-L3975 . Regression 23 ComboBox / 350 full Release; routed headless input, no claim about physical IME input or open-search reference parity.


### 2026-12-18: Narrow player keeps the video slot; muted picker route correction

A 168x156 DIP headless player with extended transport commands previously allocated 0 DIP to video: the wrapping controls consumed the full height. Transport is now independent, capped at half the available player height and scrollable when it overflows. Regression verifies at least half remains for video, no overlap, and scrolling the commands does not move either viewport. The ordinary 680x340 DIP case remains non-scrolling. This is a layout regression with no media loaded, not a comparative native framebuffer claim.

Audit: the earlier -MutedVerified -SkipFrames combination selected the normal rather than the muted fixture. The affected old result marked muted cannot prove silence. Launch selection now depends on -MutedVerified alone; -SkipFrames only suppresses WGC. Reverified the intended muted path with the approved Microsoft ladybug.wmv hash using -MutedVerified -SkipFrames -ReservedName; Windows native picker accepted both literal # % 23 (without spaces) and Chinese names, cancellation retained the loaded selection, and playback advanced on both. Evidence artifacts/media-picker-acceptance/20261218-060011-236. No system audio settings were modified.


### 2026-12-18: Actual narrow Windows playback after transport layout fix

The explicit muted fixture requires the approved Microsoft sample SHA256 E11F335F56D6DF371F10DFDBADA6BB55BBEB80324F0800096C2F4BAE439BDDFD. At 192 DPI the owned player measured 336x312 physical pixels and the transport began 156 px below the top, leaving 156 px for video. WGC recorded only a central 160x124 video crop: 108 frames, 105 changed; all 9,920 pixels in each half changed by more than 3 intensity levels in at least one channel over the take. The full transport child exceeds its slot as expected for a scroll panel. This does not establish identical formats, lack of legitimate letterboxing, or WinUI transport pixel parity. Evidence artifacts/awa-narrow-muted-060506-216. Validator tools/accept-media-narrow-muted.ps1 uses isolated Gallery build artifacts/original-narrow-muted-build.


### 2026-12-18: PipsPager keyboard focus and true vertical geometry

Microsoft PipsPager handles arrows by moving focus; the page changes when the item is activated: https://github.com/microsoft/microsoft-ui-xaml/blob/main/controls/dev/PipsPager/PipsPager.cpp . Original AwA now separates the keyboard focus pip from the selected page, reveals the focused pip beyond the initial visible group without selecting it, and restores the selected tab stop on exit. Horizontal and vertical routed tests move across the rendered window, then Enter commits exactly once. Native PipsPager Gallery orientation was switched to Vertical via scoped UIA and restored afterwards. At 192 DPI it exposes a 48x216 physical control, with top/bottom buttons 48 px tall and the five pips 24 px tall at offsets 48/72/96/120/144. The AwA vertical fixture produced identical control geometry, including the nav ends. No physical key or per-pixel glyph equivalence was established. Original Release 354/354; fixture build zero warnings/errors.


### 2026-12-18: Determinate ProgressRing retarget during a running increase

When 10% was animating toward 90% and the target changed to 45% while the drawn arc was still below 45%, the old frame stayed at the earlier arc while exposing 45 via accessibility. Deterministic rendered-pixel regression measured 136 blue pixels before and 136 after on the old branch. A lower target now snaps to its correct displayed value even without another scheduled tick. Windows WGC from the same 192-DPI dedicated fixture: direct 45% and Reset, animate toward 90%, then retarget to 45% at 160 ms produced exact equal 120x120 RGBA crops (0 of 14,400 pixels different). Evidence artifacts/awa-ring-retarget-062133-679-direct and artifacts/awa-ring-retarget-062133-679-retargeted. This is agreement between two AwA update paths, not a WinUI reference or every animation frame matched. Full Release 355/355.

### 2026-12-18 06:30 +08 – ToolTip placement and templated hint

* Before the change four side-offset cases and the external target case all failed: every tooltip stayed at the default 6 DIP gap, and the exclusion rectangle was ignored. The implemented behavior follows the WinUI documentation and the user-supplied WinUIonWeb ToolTip source: horizontal offset only affects left/right, vertical offset only affects top/bottom, and positive numbers move outward. An explicit zero replaces the fallback gap. PlacementRect is relative to the chosen anchor and follows its 2D transforms. The accessible description remains on the owner even with an external placement target; ContentTemplate now really renders.
* Windows Release, 192 DPI: `tools/accept-tooltip-placement.ps1` opened and closed only the standalone gallery fixture. With a 360 px target, the actual tooltip center/top offsets were exactly 70/106 DIP as expected; visible tooltip width 182 px. This verifies real position and visibility, not native tooltip pixels, hardware hover timing, 3D transforms, or an OS popup outside the client window.
* Full AwA Release regression: 361/361; desktop Release: zero warnings, zero errors.
* References: [Microsoft Tooltips](https://learn.microsoft.com/en-us/windows/apps/develop/ui/controls/tooltips), [WinUIonWeb](https://github.com/Furry-Xiyi/WinUIonWeb) (`src/components/ToolTip.vue`).


### 2026-12-18 06:42 +08 – Source AwA ToolTip input anchor

* In the deterministic input baseline the popup followed the owner's center, missing the mouse rest point by 31 DIP and the touch contact by 47 DIP. Fixed mouse hover to remember the last point inside the owner during its 800 ms delay, without pulling an already-open tip around. Touch uses the initial contact after 400 ms; keyboard uses the owner box, cancels pending mouse placement, and keeps its 12 DIP spacing. Default pointer gaps follow the WinUIonWeb reference (mouse 20 DIP, touch 44 DIP measured from 5 DIP above contact); explicit placement target/rect and offsets still override default positioning.
* Complete headless regression 364/364. Desktop Release zero warnings/errors; independent `tools/accept-tooltip-placement.ps1 -Build tooltip-pointer-build` on Windows at 192 DPI revalidated the explicit rectangle path (70/106 DIP, close succeeds). This run did not simulate a hardware pointer or verify spatial safe-zone behavior, rapid focus reshow, or native animation frames.


### 2026-12-18 06:46 +08 – ComboBox arrow: no early-release jump, static geometry unchanged

* Stock [WinUI AnimatedIcon](https://github.com/microsoft/microsoft-ui-xaml/blob/main/controls/dev/AnimatedIcon/AnimatedIcon.h) defaults to QueueOne, and the [ComboBox template](https://github.com/microsoft/microsoft-ui-xaml/blob/main/controls/dev/ComboBox/ComboBox_themeresources.xaml) uses the 12 DIP AnimatedChevronDownSmallVisualSource with 14 DIP trailing margin. The local ComboBox formerly cut an in-flight press to the fully depressed first frame of the release segment. It now starts the rebound after the down segment actually ends, limited to non-editable ComboBox; reduced motion/coalesced input do not leave a stale phase. The deterministic regression verified 30 ms early cancellation, no Y jump at release, full +1.875 DIP down endpoint, −0.75 DIP rebound, and settled reset. No new true-WinUI animation time is claimed.
* Static 192 DPI WGC: new `artifacts/awa-combo-queue-rest-064552-200/0.png` (60×38 at x426 y592 in the candidate window) matches the earlier AwA crop 0/2280 different and still differs from native `winui-combo-full-180237/0.png` reference ROI (345,182,60,38) in 62/2280, max channel 13. At thresholds 130/155/165 the corresponding 30 strong pixels match locations, and below 225 the same 62 coverage pixels match locations. A one-pixel shift markedly worsens error; uniform recoloring does not help. This is coverage/antialiasing at the shared vector silhouette, not evidence for changing the glyph, inset or weight. No captured assets are used as runtime artwork.
* Full 366/366; desktop Release 0 warnings/errors. Exact cross-engine static and native interrupted timing still not passed; do not promote matrix.


### 2026-12-18 06:51 +08 – Windows rapid-cancel chevron replay

The opt-in `--parity-combo-chevron-queue` fixture uses the shipped ComboBox and routes a pair of synthetic pointer events inside its own process (30 ms requested down-to-cancel). Nothing is injected into Windows or another application. `tools/accept-combo-arrow-queue.ps1` records only the 60×54 arrow crop at 192 DPI and asserts a visible descent, overshoot, and return. Two usable WGC takes, `artifacts/awa-combo-queue-motion-064921-969` and `artifacts/awa-combo-queue-motion-065000-240`, yielded peak descent +3.700 physical px, rebound −1.508/−1.498 px, then exact original centroid. The second yields 26 frames; timestamps include missing display refreshes and are not a physical mouse or paired native WinUI rapid-cancel take.


### 2026-12-18 07:02 +08 – Closed ComboBox focus plate and blue selection

The light [WinUI ComboBox template](https://github.com/microsoft/microsoft-ui-xaml/blob/main/controls/dev/ComboBox/ComboBox_themeresources.xaml) draws separate keyboard-only focus backing, outer stroke and an accent pill; pointer focus does not use that backing/pill. The original AwA style previously left the narrow gap between stroke and face at the surrounding #F3F3F3. The 2-DIP inset fill restores the authored semantic backing without repainting the text plate or turning the outer stroke blue. The regression confirms the two states.
Windows 192 DPI `tools/accept-combo-focus-paint.ps1`, ROI pairs `artifacts/awa-combo-focus-070156-975-keyboard` and `-pointer`: keyboard gap #FBFBFB, independent outer stroke #1A1A1A, pill 172 fully filled pixels #0067C0; pointer gap and stroke sample #F3F3F3 and 0 blue pixels. Focus origin was supplied inside the owned application; this is not physical Tab or native-comparator capture. No change to the open-popup selection marker. Full Release 367/367, desktop Release zero warnings/errors.

Windows dark variant, same 192 DPI and internal focus route: `tools/accept-combo-focus-paint.ps1 -Dark`, `artifacts/awa-combo-focus-070305-837-{keyboard,pointer}`, reports 172 exact #4CC2FF pixels only on keyboard focus, #2D2D2D keyboard gap, white outer stroke, and unchanged #202020 surroundings with 0 blue pixels under pointer focus. The comparison changes only the scoped fixture theme, not the Windows theme.

### 2026-12-18 07:12 +08 – AwA SwipeControl Accept/Flag reveal diagnostic

The opt-in standalone `--parity-swipe-reveal` and `tools/accept-swipe-reveal-candidate.ps1` use the same 500×68 DIP production surface and Accept/Flag item factory as the earlier static sample. At 192 DPI, `artifacts/awa-swipe-reveal-candidate-20261218-071148-214` records 13 samples of an owned 350×44 crop. The exposed width is 0 before input, then 24/56/96/136/168/204/240/280 physical px and 320 px settled. The closed automation tree contains no action buttons. The two native action rectangles finally measured 160×132 px each, starting at (2,2) and (162,2) within the surface, with no horizontal seam. Desktop Release 0 warnings/errors. The fixture synthesizes only in-process touch events. This is candidate diagnostic evidence; a matched official WinUI open/drag capture is not yet available and no comparison or hardware gesture is implied.


### 2026-12-18 07:19 +08 – AwA SwipeControl outside press and preserved sibling click

The [WinUI SwipeControl source](https://github.com/microsoft/microsoft-ui-xaml/blob/main/controls/dev/SwipeControl/SwipeControl.cpp) dismisses the reveal on a press outside the full host bounds, without absorbing the neighboring input, and exempts a retained Execute action. The original adapter had only a face-tap dismissal. Three out of four new input tests failed before (the one passing case was Execute + RemainOpen). The brief root listener now exists only while an action tray is open, unhooks on close/removal, checks the whole unshifted host, and does not intercept the trigger. All 18 Swipe cases, 371 full tests and desktop Release with 0 warnings/errors passed.
The unchanged two-action size and subsequent outside closure were verified in Windows at 192 DPI, `artifacts/awa-swipe-reveal-candidate-20261218-071833-642/candidate-summary.json`: real action peers closed and outside click count 1. The previously written "in-process touch" line is a description error: both takes replayed an in-process **mouse-kind raw event**; no desktop input was injected. Stock WinUI declares no public Open/Expand action; its official open capture is still unpaired. The source's action MinWidth=68 DIP/Auto and actual-height rules indicate a likely physical size difference, not an observed official screenshot.


### 2026-12-18 07:28 +08 – Original AwA Reveal default action brushes

The [official SwipeControl resource definitions](https://github.com/microsoft/microsoft-ui-xaml/blob/main/controls/dev/SwipeControl/SwipeControl_themeresources.xaml) use a tertiary normal fill, primary text and a separate alt fill on press. The AwA Reveal renderer had used the app accent instead; red regression observed #005FB8 instead of the locally specified neutral token. Reveal now uses the shipped theme resources, switches its pressed brush immediately, and keeps explicit color overrides for the resting state. Execute policy and color path are unchanged.
* Windows 192 DPI `tools/accept-swipe-reveal-candidate.ps1 -Appearance`: crop `artifacts/awa-swipe-reveal-candidate-20261218-072827-222`, both default actions RGB245, surrounding base RGB243, outside action clicks exactly once and dismissal still succeeds. This is AwA rendered geometry/palette, not an exact official open-state screenshot.
* The separate contrast replay keeps its original accent paint as explicit diagnostic colors only, so the motion can be measured in its crop (confirmed in `...-072724-579`, 320 px endpoint unchanged). It is not a screenshot of the new default. Full original 372/372; Desktop Release zero warnings/errors.


### 2026-12-18 07:34 +08 – AwA SwipeControl requires a new gesture to cross sides

Like the [WinUI InteractionTracker rules](https://github.com/microsoft/microsoft-ui-xaml/blob/main/controls/dev/SwipeControl/SwipeControl.cpp#L810-L830), a gesture starting with an open side is clamped at zero on both axes, rather than exposing or invoking the opposite side on the same sweep. A cold gesture can still reverse direction; cancellation restores the committed side. Lengths, timing and invoke/RemainOpen policy are unchanged. Four new routed-input tests failed on the old crossing path and now pass (24 targeted). Full original Release 376/376; desktop Release 0 warnings/errors.
Windows `tools/accept-swipe-no-cross.ps1`, isolated `--parity-swipe-cross` fixture, proves actual UI Automation state Left→None→Right over two app-internal raw pointer gestures; no action from the opposite side was exposed on the first sweep. This is a real running Windows candidate, not physical input or official paired animation. The fixture now uses named raw-event button arguments so the replay cannot accidentally omit the held state.


### 2026-12-18: SwipeControl Reveal centered action content

The native WinUI template defines a 4/4/4/2 content inset, 16 DIP icon and 2 DIP gap to centered 12 DIP text (Microsoft SwipeControl_themeresources.xaml, SwipeItemButtonStyle). AwA adopts those Reveal-only metrics. Its built-in FontIconSource/SymbolIconSource now create 16 DIP Reveal glyphs; custom sources retain their dimensions and text-only actions add no icon slot. ActionSize, Execute size/behavior and accessibility names are unchanged. Focused Release 27/27 exercised measured boxes and software-rendered foreground pixels; full Release 379/379 and isolated Desktop zero warnings/errors.

Windows: accept-swipe-reveal-candidate.ps1 -Appearance passed again (artifact awa-swipe-reveal-candidate-20261218-073825-879, 350 x 44 physical-pixel region). Both action backgrounds RGB245 against surface RGB243; a single outside click closed the tray and still reached its target. This window run checks palette and dismissal, not matching native font glyph pixels, intermediate frames or physical gestures.

### 2026-12-18: Editable ComboBox closed input ArrowUp

The [Microsoft ComboBox key handler](https://github.com/microsoft/microsoft-ui-xaml/blob/32788e80db681b12c12727128afaf9a9f3be588b/dxaml/xcp/dxaml/lib/ComboBox_Partial.cpp#L2848-L2852) opens the closed editable list for either vertical arrow. AwA's generic AutoCompleteBox swallowed unmodified Up when closed. Only the AwA editable ComboBox now intercepts that input while closed; the generic AutoSuggestBox, noneditable trigger, modifier shortcuts and open-list routing are unaffected. The actual 14-option Font Size control reproduced Up failing while Down passed, then both passed with initial selection/text 10, retained editor focus and a single open callback with no index commit.

Windows fixture `--parity-combo-editable-keyboard` and runner `tools/accept-combo-editable-keyboard.ps1`: the exact owned Release Gallery window (0 warnings/errors) showed 0 then 14 options in UI Automation after one local Up replay. The edit stayed 10; its top at 1392 px was 14 px below the last option's bottom (1378 px). Isolated app-routed keyboard replay, not physical input. No new claim for full-popup pixels, exit frames or Escape transaction parity.

- Full original AwA Release after the editable keyboard fix: 381 passed, 0 failed/skipped.

### 2026-12-18: HyperlinkButton keyboard double focus

The [WinUI HyperlinkButton template](https://github.com/microsoft/microsoft-ui-xaml/blob/main/controls/dev/CommonStyles/HyperlinkButton_themeresources.xaml#L60-L63) uses the shared system focus visual. Unlike AwA Button, HyperlinkButton previously used the outer-only focus CSS. A real Headless Tab-to-link case failed in both light and dark (first outside pixel was backing R128); scoped .fw-input-link:focus-visible now uses the existing 1 DIP inner and 2 DIP outer strokes. Actual raster checks see inner at 1 DIP outside, outer at 2/3 DIP and backing at 4 DIP; mouse press focuses and activates once without the outline. No gradient/layout/interaction changes or new high-contrast/Windows stock pixel claim.

Targeted Release 4/4 including link activation and the existing Button double focus, full original AwA Release 383/383 passed.

### 2026-12-18: Noneditable ComboBox SelectedPressed

The [WinUI ComboBox template](https://github.com/microsoft/microsoft-ui-xaml/blob/main/controls/dev/ComboBox/ComboBox_themeresources.xaml#L720-L736) gives SelectedPressed separate fill/ink resources. AwA used selected hover during down because the hover selector won. Only enabled selected rows in the noneditable dropdown now select the pressed background/foreground; blue pill timing/geometry/tokens, editable rows, menus and disabled rows are otherwise unchanged. Release real rendered Headless on normal/reduced motion was red before (hover RGB unchanged on raw Down) and green afterward; 30 focused and 385 full passed.

Owned Windows Release Gallery (0 warnings/errors) now has opt-in --parity-combo-selected-press; tools/accept-combo-selected-press.ps1 records the same Green row while hovering, holding, and after cancel. Light 192 DPI crop awa-combo-selected-press-075358-253: fill RGB244 -> 241 -> 244; exact blue span 30 -> 18 -> 30 physical pixels, counts 172 -> 104 -> 172. The control remains expanded with Green selected. App-local pointer replay, three settled windows only; no matched stock WinUI pressed capture or precise intermediate-frame claim.

- Dark 192 DPI Windows (awa-combo-selected-press-075506-301): fill RGB55 -> 59 -> 55; exact light-blue #4CC2FF span/count 30/172 -> 18/104 -> 30/172. Identical scoped replay, not a stock reference capture.

### 2026-12-18: Editable ComboBox Escape restores committed state

Pinned [Microsoft ComboBox source](https://github.com/microsoft/microsoft-ui-xaml/blob/32788e80db681b12c12727128afaf9a9f3be588b/dxaml/xcp/dxaml/lib/ComboBox_Partial.cpp#L2248-L2275) records cancel then restores the prior committed item/text. The shared generic autocomplete kept draft text here. Original AwA's editable Committed path now owns this rollback when its own popup handles Escape (including the root-dismissal-before-route order), retains editing focus and avoids a transient selection callback. Original undefined selection restores empty, and generic AutoSuggestBox still keeps draft. Does not assert native CustomTextSubmitted, Always, blur policy or physical IME coverage; the path leaves active composition alone.

Targeted Release 36/36; full original 388/388. Owned Windows Release build 0 warnings/errors, tools/accept-combo-editable-keyboard.ps1 -Escape: actual ValuePattern 10 -> 101 -> 10 with keyboard events inside only the project fixture; re-open returned all 14 above the editor at 192 DPI, edit top 1392 and last row bottom 1378. The Windows run did not assert an externally generated physical key or exact animation pixels.

### 2026-12-18: Windows uses actual composited video behind transport

Original 192 DPI isolated Windows acceptance, tools/accept-media-overlay-muted.ps1: stock HWND baseline in the same approved-muted 720 x 340 DIP viewport displayed a 720 x 226 DIP video with a separate 114 DIP dock below. New same-clock Media Engine frames occupy the full 720 x 340 DIP viewport with the 110 DIP control layer covering its own lower region (230–340 DIP). Actual self-contained reproduction captured a local 210 x 52 px band within the overlay: 124 frames, 92 changed, 93 distinct colored video samples while controls stayed visible. Windows Media Engine local-file default is composited; other source types, explicit HWND backend and unsupported decoder cases deliberately retain the native dock and do not claim overlay. No real audio or foreign applications sampled. The isolated run used the permanent-muted SHA-approved ladybug clip in the installed reference app; it is not included in release files.

