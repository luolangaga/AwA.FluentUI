# Avalonia visual parity against AwA.FluentUI

This is the **AwA.FluentUI → AwA.FluentUI.Avalonia** comparison. For this lane, AwA's actual Win32-rendered control is the reference, even where it differs from Microsoft WinUI Gallery. Microsoft screenshots, the 220-entry WinUI matrix, matching type names, and Avalonia native/headless behavior tests do not count here. Separate functionality and API evidence: [avalonia-feature-acceptance.md](avalonia-feature-acceptance.md).

## First matched case: non-editable ComboBox, selected Green

| Record | Status | Evidence |
|---|---|---|
| AV-CB-01 light, non-editable / Green | AwA reference only; Avalonia unmeasured | Actual AwA build capture, isolated fixture, Light, 192 DPI/200%. |
| AV-CB-02 dark, non-editable / Green | AwA reference only; Avalonia unmeasured | Actual AwA dark capture; queue after AV-CB-01. |
| AV-CB-03 light, editable Font Size / 10 | AwA reference only; Avalonia unmeasured | Distinct fixture and popup behavior; not a substitute for AV-CB-01. |

Matched comparisons: **0**. Strict visual passes: **0**. These are fixture-level rows, not a whole-API or whole-library denominator.

### Reference inputs and existing actual AwA frames

Relative to the repo, reference paths are under **artifacts/parity-capture-tools/**. Record their contents as reference evidence, not as candidate screenshots or a substitute renderer. These were captured before later work on other controls; re-capture the current AwA binary with the same fixture before marking parity, and retain these as calibration snapshots.

| AWa capture | Verified manifest / on-disk image | What it gives |
|---|---|---|
| **awa-combo-text-baseline-184747/** | At 192 DPI, item 720×1004, crop [81,420,435,560], 22 frames/20 changed, has input.json. **9.png** SHA-256 **004f7ab2cc7e53c25ec343e9bbc3b82faf699792779633c632940fa5163d4fea**. | Settled Green. In raw crop coordinates, 172 exact RGB #0067C0 pixels in inclusive x29–34, y176–205. Row geometry in the project notebook: 376×66 physical px, pitch 74; raw popup crop includes more than the options. |
| **awa-combo-ready-reveal-184514/** | Same item/crop/DPI; 28 frames/27 changed. **input.json** records UIA ExpandCollapse and actual QPC call bounds with frequency 10,000,000 Hz. | Parent-window composite; calibrated asymmetric opening trajectory (roughly 200 ms long-side tail in that take). Raw WGC does not sample every display refresh or imply exact input origin. |
| **awa-combo-chevron-cancel-184532/** | At 192 DPI, item 720×1004, crop [426,587,60,44], 31 frames/30 changed. **input.json** contains down/up QPC bounds. | Isolated pointer-down, leave/cancel and release without popup covering chevron. Notebook: resting vertical centroid 23.27 px; rebound extremum 21.70 px in its measurement ROI. Distinct from ExpandCollapse; run separately. |
| **awa-combo-dark-refined-185200/** | At 192 DPI, item 720×1004, crop [81,420,435,560], 19 frames/17 changed. **7.png** SHA-256 **c6966f632553edfe731c19e5820e1bd752b9af0f5acd6a7b7f0488f33588e834**. | Dark settled Green: same bounds and 172 exact RGB pixels of #4CC2FF. Prior source notebook reports modal interior modes #2E2E2E and #3A3A3A for unselected/selected. |
| **awa-combo-editable-left-004218/** | At 192 DPI, item 600×1480, crop [44,220,160,1099], 14 frames/11 changed. **13.png** SHA-256 **6d80c8d1d7075b54967addaccabf198b0a0afc32a42d788b174f3d77a7e6590b**. | Light Font Size settled. 172 exact RGB #0067C0, x26–31/y183–212 inclusive; separate text selection and input bottom line are not this row marker. |
| **awa-combo-editable-strip-233859/** | At 192 DPI, item 600×1480, crop [306,208,80,1100], 12 frames/9 changed. **input.json** has UIA Invoke/QPC and all 14 option bounds. | Above-popup motion. For that take all rows were 376×66 px, pitch 74. Use first-visible and settled bounds relative to fixed lower popup edge, not raw desktop coordinates. |

The preceding counts are from AwA WGC manifests; the settled marker counts are from the saved PNGs without resizing or re-encoding, ignoring alpha for the marker-color count only. The actual strict image comparator still checks **RGBA**. See also [AwA's original calibration notebook](gallery-parity.md#combobox-option-text-baseline-200-light).

### Create the matched Avalonia fixture before measuring

1. **AwA reference process:** launch the real Release **samples/AwA.FluentUI.Gallery.Desktop/bin/Release/net10.0/AwA.FluentUI.Gallery.Desktop.exe** with **--parity-combo-green**. The fixture in **samples/AwA.FluentUI.Gallery.Desktop/Program.cs** uses label/header **Colors**, placeholder **Pick a color**, width **200 DIP**, **Blue, Green, Red, Yellow** in that order, non-editable, default index **1**. It uses top 267 DIP and client height 502 DIP; historical WGC item is 720×1004 physical px at 192 DPI. Read the new window bounds and guarded crop rather than assuming same origin. **--parity-combo** gives no selection; **--parity-combo-green --parity-dark** gives the dark branch. The editable AwA **--parity-combo-editable** branch uses Font Size, width 200 DIP, index 2/value 10, values 8/9/10/11/12/14/16/18/20/24/28/36/48/72, near the viewport bottom; run separately.
2. **Avalonia candidate process:** add a separate opt-in fixture branch in **samples/AwA.FluentUI.Avalonia.Gallery/Program.cs**; this ledger does not add it. The existing showcase has editable Colors and minimum width 180, and is not eligible for this case. Mount the **real** public Avalonia **ComboBox** from **src/AwA.FluentUI.Avalonia/Controls/Selection/ComboBox.cs** with **IsEditable=false**, **SelectedIndex=1**, 200-DIP face, matching options and **WithHeader("Colors")**; apply matching placeholder through its native implementation. Install shipped **AwATheme** and choose local Light without changing Windows globally. Copy fixture surroundings, not pixels: same document color, typography intent, header, relative anchor position, usable viewport, and popup background composition. Do not use a fixture-only control template to make the comparison pass. Keep control styling/resource work in the library; the fixture only configures it.
3. **Confirm both processes** on one Windows session: record exact exe path and SHA-256/version, fresh PID, exact HWND/owner/title, selectedIndex, accessible name **Colors**, required action patterns and bounds, UI theme, OS accent, 192 DPI, viewport and reduced-motion flag. Record render backend, monitor and font identity. Verify same menu item names/order and one selected Green. Preserve role and control IDs in output. If an implementation requires a different input action, that shot is diagnostic, not timing parity. Where possible use same exact UIA ExpandCollapse for settled open/close and the same guarded pointer action on both for actual pressed/reveal semantics; UIA call bounds are not the physical event time. If the popup is separate, prove owner PID/HWND and capture that permitted surface or a true same-composition viewport. Do not flatten transparency onto an invented background or compare an owned transparent popup directly against a composited parent for strict acceptance.
4. **Acquisition guard:** use the window-only sampler **tools/capture-gallery-window.cpp** with a unique Avalonia fixture title gated to the trusted started project executable and PID. Existing sampler does not automatically allow arbitrary Avalonia window/popup titles. Use a fresh artifact directory per attempt, fixed dimensions within a capture, crop in physical pixels, no desktop-wide captures/input. Check the title and actual PID before each scoped action; abort if target/visibility/owner/layout changes. Use multiple identical preconditioned passes if display cadence is sparse; record failed and excluded passes separately.
5. **Save results** without modifying old artifacts: candidate and reference capture.json/input.json; absolute screen window/item rectangles and local ROI boxes; exact original PNG files/hashes; sample selected/unselected options and keyboard focus; per-state RGBA result JSON. Take **idle**, **open settled**, **closed**, and **reopened**. A separate keyboard focus probe should distinguish input modality and verify a focus ring is not erroneously permanent on pointer-selected rows. Add **pointer hover, press/cancel and interrupted reversal** after the core fixture is stable.

### What must match

| ROI / behavior | Test method |
|---|---|
| Face, label, chevron | Compare geometry in client coordinates first, then unscaled aligned crops for independent component diff. Compare face outline, bottom focus color, label baseline, right spacing, chevron bounds and pixels. Headless check that disabled state prevents open, keyboard path preserves selection, and Esc/cancel restores face/no selection change. |
| Open panel and selected Blue/Green treatments | For AV-CB-01 Green first, verify selected-row center relative to face center on unconstrained popups; rows ordered as configured, second row selected, no all-row marker. Record panel and 4 row rectangles, left inset, text baseline, corner radius/outline, tint, blur, shadow and exact selected-pill RGBA. Use a frame interior plus full panel+surroundings, not selected-color samples alone. A selection pill is not a keyboard focus outline. Add other selections and short/long/RTL after initial comparable case. |
| Open/close and chevron motion | Measure input-relative times and physical shape trajectories against AwA: face, selected pill, popup upper/lower visible edge, clip asymmetry, opacity/tint at fixed points, and pointer down/rebound centroid. Save actual compositor times and action boundaries. Do not duplicate/interpolate frames or round onto comparator timeline and claim exactness. Require reduced-motion as separate condition and no lingering transition after close. |
| Editable extension | Verify initial text 10, independent text selection, focus edge and option pill, all 14 rows, stable width and 74px pitch, above reveal anchored at bottom when near bottom; below placement and explicit filtering are separate fixtures. Current AwA applies system text selection separately from its row marker. |

### Evidence rules and source gaps

- AwA reference implementation: **src/AwA.FluentUI/Input/Selection.cs** positions the non-editable portal around the selected row (or middle row if unselected), clamps to viewport and initializes scroll once; editable uses separately anchored above/below positioning. **src/AwA.FluentUI/Input/ComboBox.css** scopes arrow, backdrop, selection marker, text selection, and reduced-motion; non-editable asymmetric reveal and editable upward reveal are different.
- Avalonia current implementation inherits its native control, exposes native style key, gives a class and 32-DIP minimum height; **ComboBoxField.cs** wraps with 4-DIP spacing and targeted Label. **AwATheme.cs** installs Avalonia FluentTheme; the inspected snapshot has no library template/style consuming the combo class names in **AwAOverrides.axaml**. These are source differences to investigate, not visual measurements or proof normal Avalonia behavior is broken.
- Existing **InitialControlsTests.cs** checks duplicate identity/selected displayed Text and fields; it is not a desktop visual test. Candidate behavior tests should add measured popup anchors and selected-content rendering, plus keyboard/disabled/cancellation cases. They permit safe regressions without claiming desktop raster parity.
- Static result: **diagnostic** until equal preconditions and physical origin are justified. Use **compare-gallery-pixels.py** with explicit crops and no tolerance for a strict pass: geometry/placement agrees independently and all image regions match exact RGBA without resampling. A marker match can close one measured sub-check only. If font rasterization differs, record the exact remaining pixels, not a pass.
- Motion result: **diagnostic** until clock and action equivalence, full relevant frame coverage, and raw lossless frames agree on the same input-relative sample times. **convert-gallery-wgc-sequence.py --diagnostic-first-frame** and cadence projected into legacy **compare-gallery-sequence.py** are useful diagnostics only. Keep originals and use exact comparison only with defensible origin and cadence; sparse or contradictory capture remains unresolved, not skipped.
- Mark **passed strictly** only with linked matching static + motion evidence for the specific row/state/theme/DPI. Do not migrate status from the WinUI matrix, mark unmeasured states complete, or present a fixture emulator as the shipped implementation.


## First paired AwAUI.FluentUI → Avalonia check: non-editable selected Green, Light, 200%

- Target is the **shipping AwAUI.FluentUI implementation** running on Avalonia, not just stock Avalonia Fluent and not a new visual design. This ledger is separate from the original AwA-to-WinUI matrix. The dedicated window uses the shipping port through --parity-awa-combo; no substitute renders a reference image.
- AwA reference: awa-combo-text-baseline-184747/9.png Green row at (27,158), 376 × 66 physical. Avalonia native-template baseline: avalonia-awa-combo-green-014157-popup/0.png, selected row 396 × 62; its dominant selected fill was RGB 145,193,230 and no exact RGB 0,103,192 pill. Geometry-only iteration: avalonia-awa-combo-green-014322-popup/0.png, 376 × 66 row and 172 full-intensity pixels of RGB 0,120,212, still the wrong blue. Final paired candidate: avalonia-awa-combo-green-014514-popup/0.png rectangle (12,86,376,66) in the owned popup. Matches AwA row geometry, 74 physical px pitch, RGB 0,103,192 on 172 exactly filled pill pixels at the same local position. The dominant selected fill is RGB 241,241,241 in both (the AwA translucent acrylic still varies locally).
- Final face screen (181,394,400,64) gives y=426 center; selected row (193,393,376,66) also gives y=426. This is a short non-editable fully visible list only; long/virtualized and editable placement continue to use a dedicated route. The candidate popup is an actual separately verified Avalonia window, not an overlay screenshot. Both live selection and the short-list dropdown were verified through scoped UIA.
- Of 24,816 aligned Green row pixels, 8,675 RGBA pixels still differ. Remaining type raster, acrylic, native focus and the full open/close motion are not one-to-one. Source chevron contour uses the exact AwA static vector in a 12 DIP box with 14 DIP right inset, verified in control tests, not a claim of exact animated path. Count this as the first static diagnostic check, not a strict pass.
- Gallery now starts through a branded AwA shelf with fixed search and persistent category/pane, shipped local licensed art, sample controls available through the gallery routes, and actual system frame kept. This is a source/layout change, not a shell pixel-parity result. Not counted as an additional paired fixture.

Windows shell verification: opt-in --parity-awa-shell opened the real branded home owning its own HWND. Scoped UIA found the persistent Navigation/Footer structure and Home controls; selecting the actual ComboBox navigation item loaded both Colors and Font Size controls on its content page. This verifies the working route and original native OS frame, not a visual equality claim.


## AwA Button and ToggleButton, Light/Dark 200%, route smoke

- Shipped Button/ToggleButton now use scoped AwA templates, including 32 DIP plate, 4 DIP corners, elevation stroke, native interaction, outward dual keyboard focus, explicit reduced motion and 83/100 ms brush timing. Three Skia headless tests cover the plate palette and sizing, pointer/command and three-state toggling, focus pixels and motion settings. Ordinary Avalonia controls keep their own template.
- Button real desktop 355 x 88 crops compare original AwA normal awa-button-normal-170625, disabled awa-button-disabled-170631, dark awa-button-theme-alt-172052 to Avalonias avalonia-button-015358735, avalonia-button-disabled-015404252, avalonia-button-dark-015409554 respectively. Matching geometry: 331 x 64 button face. Representative center fill/elevation values match exactly: light #FBFBFB/#E5E5E5/#CCCCCC, disabled #F5F5F5/#E5E5E5/#E5E5E5, dark #2D2D2D/#353535/#303030. Whole aligned crops still differ on 2,151, 2,146 and 2,109 pixels respectively out of 31,240, including text antialiasing. Desktop focus animation has not been paired.
- ToggleButton real control exposes native TogglePattern; verified Off/On/Off. Pinned default AwA accent to #0067C0 in the acceptance window, the same seed as the original fixture, without overriding runtime system accent. In the 230 x 80 crop: original awa-togglebutton-states-000732/0 was compared to avalonia-toggle-button-015521903/0 (1,238 differing RGBA out of 18,400); original /5 to candidate /7 had matching checked fill at x25,y36 but 4,612 differing pixels. Candidate WGC contains open-side transition frames; request bounds cross a UIA dispatch delay, and the off transition was not fully captured. These are diagnostic snapshots and not phase-equivalent animation measurements.
- The shell now has 37 independent example routes on Windows (36 elsewhere) in 11 adapted AwA categories. The actual Home search UIA edit accepted ComboBox, displayed Search Results and navigated from the result button to real Colors and Font Size controls. Categories expand in the sidebar. The shell still uses the operating system frame, and shell imagery and other route interactions are not matched against exact pixels.


## Editable ComboBox Font Size: actual AwA and Avalonia, Light 200%

- Both use the real library control and identical numeric values/default 10. AwA stable awa-combo-editable-left-004218/13.png; Avalonia stable overlay avalonia-awa-combo-editable-015736/3.png. On Avalonia the 14 unique rectangles measured 376 x 66 with pitch 74, matching AwA. The last row stops 12 physical pixels before the whole Avalonia ComboBox; AwA's measured last row stops 14 px before its edit element (not the same UIA bounding element).
- Both settled 10 option markers contain exactly 172 fully filled #0067C0 pixels. The candidate retained a neutral selected row and differentiated the initial keyboard preview from the committed selection. The reference acrylic sampled into the selected plate remains variable, the candidate is flat #F1F1F1 there and text rasterization also differs. The app window owns the entire editable overlay, not a native separate popup.
- UIA Expand successfully revealed all 14 options; the raw subtree showed each same-named/same-rectangle item twice. This is an accessibility-tree follow-up, not 28 display rows. The later Collapse call returned, but no corresponding fully settled close frame was captured in this record. Headless tests cover both directions, real editor selection and focus underline, Escape cancel and Enter commit. This is an editable diagnostic, not an animation or accessibility parity pass.


## Editable ComboBox opening and actual AwA ToggleSwitch, 200%

- ComboBox reuses the editable popup's native canvas, applies one temporary rectangular clip driven by the render clock on opening, and never delays selection or native closing. Above uses the original AwA 167 ms sampled inset curve (35.5% initial inset); below mirrors the curve. ReduceMotion skips and clears the clip, and fast close/reopen shares one queued frame. Headless verifies actual clip anchoring in both directions, cancellation and disabling motion.
- Actual window avalonia-awa-combo-editable-020837 captured six compositor frames (three changed). In the constant x34..55 strip the visible popup top moved from y441 to y68 across 150ms between frames 2/3, a 373-pixel difference; all fourteen rows then measured 376 x 66 on 74px pitch. This is sparse and does not prove original phase/timing. UIA call gained about two seconds of dispatch latency, and input-aligned motion timing was not equated to the original. The candidate still closes immediately; no matched close animation claim.
- ToggleSwitch uses a native Avalonia control with retained input/selection, AwA 40 x 20 DIP track, native 20 DIP thumb travel, 12/14/17 DIP thumbs for idle/hover/press and different press anchors. Tests exercise effective track and thumb geometry, pixel paint, pointer/keyboard/drag, boolean state, and reduced motion. Dedicated production-control capture avalonia-toggle-switch-021034055 returned Off/On/Off through real TogglePattern. Fixed accent #0067C0 in this control fixture, same as the original, only for testing.
- 80 x 40 actual track crops (8,28) in candidate /0 and /12 vs (96,116) from parity-20261217-toggle/awa-toggle-off.png and /awa-toggle-on-matched-accent.png differ on 440/3,200 (off) and 268/3,200 (on), with matching dominant palette and geometry. Reference omits labels. Candidate also captured blue fill and moving knob opening segment, but cadence/hover/press/focus/close were not exactly paired. No strict result.


## AwA/Avalonia CheckBox three-state crop, Light 200%

- Actual original AwAUI.FluentUI reference awa-checkbox-off-172821 / awa-checkbox-on-172825 / awa-checkbox-mixed-172829 and Avalonia production template frames avalonia-checkbox-off-022804071 / avalonia-checkbox-on-022807749 / avalonia-checkbox-mixed-022811161, all 0.png, verified through the fresh exact-title app and actual native TogglePattern Off, On, Indeterminate. 48 x 64 crops from x94/y96 native client pixels. Exact differences 344/3,072 off, 194/3,072 on, 134/3,072 mixed. Representative fills match #EDEDED off and pinned #0067C0 on/mixed. Bright checked bbox x12..31 / y26..39 and mixed bbox x14..29 / y31..32 agree; anti-alias differences remain, with 61 vs 40 fully white tick pixels. Mixed has 30 vs 32 fully white pixels and the same bright bbox.
- Open/close and animation require separate paired real captures, not implied by settled state evidence. The port uses operational Avalonia native pointer/Space/UIA/two-way binding, actual original check glyph path and stepped reveal while retaining the line for mixed and a reduced-motion jump. Real mixed glyph is visible at 200%; the 1x hardware-independent headless test must sample partially covered pixels on the half-pixel stroke rather than assume a full-white interior.
- RepeatButton: actual Avalonia Gallery search opened the real component page and one scoped UIA Invoke incremented the counter to 1. Template reuses AwA Button geometry/colors/focus while RepeatButton timer and AutomationPeer remain Avalonias. Both default 250ms delay and 250ms interval; custom values still accepted. Mouse hold/release is tested headlessly, not an exact timing sequence on Windows.


## Non-editable ComboBox centered split reveal

- Green uses the independent native PopupWindow and preserves the case geometry. Both clip edges initially remain around the selector, with the nearer one clearing first and the farther one using the source AwA sampled 225ms progression. First native overlay layout coordinate is only used once assigned; otherwise realized Green bounds provide the center. Temporary clip cleans up during re-open, native close or ReduceMotion. The two focused headless tests verify actual double edge clipping and native open/selection preserved.
- Real Green av-022902 retained the four 376 x 66 rows on a 74 px pitch, face center y426 and selected Green row center y426, preserving the original selection pill. Independent early popup capture avalonia-awa-combo-green-022943-fast-popup identified exactly one same-process PopupWindow and observed it ~7 ms after UIA returned, but the first WGC frame landed ~451 ms later and was already fully revealed. It did not capture a meaningful early frame and must not count as dynamic verification. The real button checks do not certify closing animation or phase parity. Preview 12 now contains 59 passing headless tests; local package only.


## Green reveal bug proven and fixed on the real windowed renderer; RadioButton settled state

- --parity-awa-combo-overlay applies the shipped control in an owning-window overlay explicitly for WGC prearming; the normal production popup continues to use its own window. Diagnostic pre-fix avalonia-awa-combo-overlay-024047 had just two distinct changed-band bounds (y162..317 from 32 to 199 ms after UIA response, then y121..432) captured in 21 compositor frames, because mutating a held RectangleGeometry did not invalidate the compositor clip object. Fix gives the animation-priority lease a new geometry each time the rectangle changes with no frame between without a clip; Close releases the lease, not the selection.
- Identical normalized 168 x 520 viewport/crop in avalonia-awa-combo-overlay-024406: 22 compositor frames, fourteen changed, twelve distinct nonempty vertical extents in x30..69. Key bounds y162..317 (33.1ms), y121..363 (49.7ms), y121..405 (99.7ms), y121..425 (166.4ms), y121..432 (233ms). This is real visual intermediate progress, not a strict same-clock comparison. UIA action end measured with QPC; variant's container is different, and an ordinary native PopupWindow prearmed capture is still needed. Do not reinterpret this as shipping popup static equality or close animation.
- RadioButton uses native Avalonia selection/group behavior over AwA 20 DIP circular plate, 12 DIP settled selected dot, separate unselected pressure preview and explicit reduced motion. 192 DPI actual app reference awa-radio-off-174243 / awa-radio-on-174337 versus Avalonias avalonia-radio-off-024432184 / avalonia-radio-on-024436060, each 0.png and 48 x 64 with owned SelectionItem False/True. Settled RGBA differences 369/3,072 and 300/3,072 respectively. Representative normal and checked colors and circular extents agree, edges differ. Native pointer/Space/group/UIA/press-preview and reduce-motion tests are headless, not captured as matched desktop sequences.


- Dark Green dedicated separate-popup capture after token correction: from Avalonia avalonia-awa-combo-dark-024026-popup/0.png to avalonia-awa-combo-dark-024526-popup/0.png, row (12,86,376,66), compared against actual AwA awa-combo-dark-refined-185200/7.png row (27,158,376,66). Selected mode #3B3B3B→#3A3A3A and popup base #2F2F2F→#2E2E2E; all captures retain 172 exact #4CC2FF selected marker interiors and equivalent geometry. 15,278→9,912 differing pixels out of 24,816; mean absolute per RGB 2.4653→2.2570. Candidate material is still flat and edge rasterization differs. Dark is diagnostic; system high contrast only headless/resource-semantic, no Windows theme mutation or actual high-contrast visual pass.


## Standalone SplitView: real native Avalonia inline arrangement at 192 DPI

- The port applies a scoped AwA pane paint layer without replacing the Avalonia template's native position, clipping, compact width, cancellation or light dismiss. Explicit pane brush is confined to the pane. Headless covers unbordered inline pixel seam/color, custom brush changes, native right overlay input, and 48-DIP compact layout without applying these changes to unwrapped Avalonia controls.
- Actual candidate avalonia-splitview-controlled-030226 (/0 and -closed/0) vs real original AwA awa-splitview-controlled-024647 (/0 and -closed/0), 800 x 280 aligned sample crop. True GUI TogglePattern moved content 512 physical pixels. On open, both y260 scanlines have exactly 512 #F2F2F2 and 288 #F3F3F3 pixels. Closed, all 800 are #F3F3F3. Full crops differ on 13,277 open, 4,321 closed out of 224,000, mainly labels/icons/antialias. Avalonia captured RGB subpixel edges, AwA mostly neutral grayscale; do not alter application-wide text settings on the basis of one fixture. Native compact/overlay were not paired in this real GUI run.


## Actual Avalonia Save prompt, Light 200%

Reference original AwA awa-contentdialog-save-011323/3.png; paired owned Avalonias avalonia-contentdialog-save-030323/0 and revised -030432/0. Actual owner-client modal in the verified app; native cancel only, status returned User canceled the dialog. No external save/writing happened. Same physical 656 x 456 centered capture, plateau white bounds agree on local y9..284 at x40; same modal white and #F3F3F3 action area. Three real measured action rectangles 169 x 64 physical. Default Save blue was corrected from #0067B6 to real #0067C0 when Windows uses its default #0078D4 seed; explicit user/app accent still overrides.

Compared to actual reference, full crop exact difference improved 63,945 -> 54,806 of 299,136; inner body (18,18,620,248) differs on 10,982 of 153,760. WGC captures candidate as its own transparent modal window (original is app overlay), so RGBA halo/scrim outside the plate are not directly comparable as an app screenshot. Font rendering, exact filled control plate details, and open/close movement remain unresolved. All shown static cases are product controls, not rendered reference assets.

### TimePicker real Avalonia wheel refinement

- Actual Windows Gallery UIA at 192 DPI: face 484 x 60, 24-hour/15-minute variant. preview.16 wheels exposed rows 293 x 80 physical. Revised native TimePickerPresenter 242 DIP gives 239 x 80 per row, matching native WinUI Arrival time and actual AwA reference width/pitch. Native roles and wheel data retained; observed minutes 00, 15, 30, 45. Actual Cancel closed the native editor. New supported readable names Confirm/Cancel from local language, not grid/path type descriptions. Custom names remain possible.
- The trigger and two sample wheel rows match dimensions, not the entire viewport. Native footer buttons here 240 x 82; WinUI measured 228 x 66 and AwA 228 x 64. True screenshots from WinUI and AwA document flat-vs-backdrop differences; no paired Avalonia frame/material/animation strict pass. Test gate checks 242 vs 296 width when optional columns present, accessible name override, and native cancellation.

### 2026-12-18 03:39（192 DPI）TimePicker 的底部
- preview.18 的 24 小时 15 分钟例真机 UIA：两按钮各 228×64（与同 DPI 原 AwA 相符，WinUI 228×66），按钮间间隔 8 像素；原生滚轮仍 239×80，真机取消正常退出。底部浅色分隔按 AwA 取样 #D1D1D1，仍需完整画面与动画逐帧采样。
- Release 零警告/错误，80 项全过，NuGet 本地预览包已生成，未发布。

### 2026-12-18 03:44（192 DPI）TeachingTip
- preview.19 按原 AwA 补 320 DIP 面板、12 DIP 内容留白与间隔、标题/副标题、单个动作填满/双动作等分；保留实际 Avalonia popup、原生命令/关闭，加图标与 Hero 上/下位置。右上按钮只在需要且无指定页脚关闭时出现；显式关闭与轻触关闭可共存。
- 最新真机实际 Gallery 的单按钮示例：标题、副标题与正文可读，Close 按钮 588×64 并实际收起。双按钮、Hero 实为专项测试证据，非独立真机或原 AwA 帧差；尾尖和逐帧待补。
- Release 零警告/错误，整库 82 项通过，preview.19 本机打包未发布。

### 2026-12-18 03:52（192 DPI）真机 MenuFlyout 与 FlipView 专项
- 新 Gallery MenuFlyout 入口用原 AwA Email 菜单文案 Send / Reply / Reply All。Avalonia 原生模板对没有快捷键的文本仍预留 24 DIP 空列；限定在 AwA 自己的 Flyout Presenter 内隐藏空列，但有或更新快捷键时仍保留。
- 修前实测 199×56；修后三行均 176×56、行距 64，与原 AwA 在本机相同。第一行左边相对 trigger +10、距 trigger 底部 +18 物理像素，也与原 AwA 诊断相同。Reply 实际回调成功并关闭；UIA 实际展开 Forward 子菜单，执行 Send as attachment 成功。
- 原 AwA 触发器 155×64，Avalonia 147×64；尚未逐像素比较材料、文字、边线、阴影或逐帧对齐。未把本处诊断计入严格通过。
- Avalonia FlipView 专属箭头 16×38 DIP，支持 hover/focus、禁用边界和 RTL/方向键。原生保留布局及输入；3 个新增专项测了键盘、编辑子项、边界等，尚未真机测完箭头。
- preview.20 的 Release 构建无警告/错误，整库 85 项通过，包已本机生成，未发布。

### 2026-12-18 03:56（192 DPI）FlipView 的真机键盘以外验收
- 隔离 --parity-awa-flipview 隐藏启动，非循环、不带 indicators、三页、400×270 DIP，与原 AwA 同受控输入。Windows UIA 两个原生按钮各 32×76 像素；实际操作 1→2→3→2→1，两端正确禁用。与原库的对应数值相符；未验证桌面悬停效果、箭头完全像素一致、物理鼠标/键盘或逐帧。

### 2026-12-18 03:58（192 DPI）指定几何的 MenuFlyout 局部帧
- 同一 365×330 实拍裁切：原 AwA awa-dropdown-menu-material-190135/0，Avalonia 专用 overlay 夹具 avalonia-menu-email-035837/1；两边未聚焦 Reply 的 176×56 区域严格 RGBA 不同 1,012/9,856（最大通道误差均值 7.213），主体内同 #FAFAFA。两端图像未缩放。
- 原 AwA 首项是清晰黑描边；Avalonia 此时仅灰底。弹层阴影、字形、首项焦点和动画未对齐。捕获只得到初始/展开两帧，不认定打开或关闭时序。夹具用已知固定标题/进程路径以及创建窗口的PID，只裁该窗口，常规 Gallery 使用原生 Popup。

### 2026-12-18 04:04（192 DPI）可选库级自绘边框、菜单揭幕和尾尖
- FluentWindow.TryEnableAwAChrome 已进入库，默认原生不变，非支持平台/已展示窗口/已有自定义主题不部分改动。新隔离 --parity-awa-library-chrome 使用公共API，支持标题栏 User 区块。实际 Win11 HWND：最大化 HTMAXBUTTON=9、最小化=8、关闭=20、输入=1，四边四角 10–17 都通过。真实 UIA 操作并用 Win32 核验最大化、还原、最小化，缩窄至 330 DIP 后关闭/最大化命中仍正常且真实关闭。初测发现还原按钮仍朗读 Maximize，修为随状态的 Restore，复测通过。没有检验实际 Win+Z、鼠标悬停 Snap、大小拖动和混合 DPI。
- AwA MenuFlyout 原生现有开启裁切（225ms 曲线、按实际位置方向、尊重关闭动画效果设置），非关闭位移/fade。Windows overlay 定位的无损 avalonia-menu-reveal-040333 收到 16 帧/14变化；中段采样列中 #FAFAFA 从 44 px增长到144 px，首个填充截面到稳定约192ms。与原版242ms记录的像素判据不同，且未输入时钟同步；不算逐帧时序一致或关闭证据。
- TeachingTip 的实际方向选择三角尾尖：头less overlay 4项包括靠边自动翻面、可关闭且不拦截、四朝向，普通窗口真机尾尖位置仍待独立复拍。
- preview.21 Release 零警告，92 项通过，对本机 NuGet 解包确认内含 DLL 与最终测试版本逐字节一致，未发布。

### 2026-12-18 04:13（192 DPI）Windows 原生 TeachingTip 与纵向 FlipView
- 真机隔离 --parity-awa-teachingtip-native 走 PopupRoot，不是 OverlayPopupHost。子弹层验证同PID、明确owner与window class，采集只限该弹层。前版图 avalonia-teachingtip-native-041117/0，尾尖可见且指向触发器、实际 Close tip 收起；真机发现底色 RGB242。
- 持久版本改为原 AwA 的底色，浅色 RGB249、深色 #282828（深色专项通过，未真机复拍），并改同款系统关闭字形且文字继承主色。avalonia-teachingtip-native-final-041308/0 平坦取样 1,575 像素全部 RGB249，真实尾尖/关闭仍通过；边缘偏置、动效、RTL等并未严格验收。
- 新 Avalonia FlipView Orientation=Vertical 用原生 Y 轴 PageSlide 和虚拟容器；默认仍横向。新增保持页内键盘、RTL 上下不反转、上下箭头边界及减少动效的回归。真实 --parity-awa-flipview-vertical 两按钮各 76×32，原生 UIA 1→2→3→2→1，首尾禁用。未声称真实手势或逐帧相同。
- preview.22 Release 零警告/错误，全量 97 项通过，验证本机 NuGet 内 DLL 与最终产物逐字节相同，未发布。

### 2026-12-18 04:19 Windows 自绘窗可重复后台验收
- tools/accept-avalonia-library-chrome.ps1 -Build IsolatedFix -Passive 在实机 Windows 192 DPI 输出通过：标题空白区 HTCAPTION=2、搜索 HTCLIENT=1、最大化=9/最小化=8/关闭=20，并拿到八向 resize 码10–17。系统菜单读取出现标准命令，未实际打开或执行。
- 仅精确同项目构建路径、同开启进程 PID/起始时间、测试标题、无 owner 的测试 HWND；若成为前台则退出。Passive 不写搜索、窗口状态或缩小窗口，另有 04:04 的真实按钮状态检查记录，不能拿本次作为真实拖拽、Snap 面板、Win+Z 或跨显示器 DPI 的通过证据。

### 2026-12-18 04:21（192 DPI）ExpanderBase 独立页眉
- 正式 Avalonias ExpanderBase 以及其 Expander 子类接原生 TwoWay 展开、可取消操作与 ExpandCollapse peer；支持标题、说明、图标、独立页眉、上/下和减少动效。正常保留原 AwA 间距，没有空间时先缩空白，长文仍换行。带真实页眉 CheckBox 的 330 DIP 回归从 55 DIP 收到 48 DIP。
- 真机实际 Gallery ExpanderBase 通知案例的 header UIA 1286×92 像素（内部按钮区域，不含边线的外框），页眉 CheckBox 240×64。用原生命令勾选不影响已展开；再收起和展开，勾选不变，通过。真机输入为 UI Automation，不等于点击命中/所有键轨迹均已验证。
- preview.23 Release 无警告/错误，99 项测试通过，本机包 DLL 逐字节等于测试产物，未发布。尚未验动画逐帧、主题与像素。

### 2026-12-18 04:26（192 DPI）ComboBox 深色文字 / SemanticZoom
- 深色非编辑的默认选项文字仅自身改为灰阶抗锯齿和下移 0.5 DIP；使用同原生 PopupRoot，四选项原尺寸 376×66、74 px pitch 未变。真实候选 avalonia-combo-dark-typography-042548，旧 avalonia-awa-combo-dark-024526-popup，原 AwA awa-combo-dark-refined-185200/7。对齐绿色整行 RGB 平均绝对误差 2.2570→1.0455；仍 9,826/24,816 个 RGBA 不同。四行所测文字小区彩偏像素由 314/392/305/547 降为0，蓝色选中条继续为172个 #4CC2FF。未改 editable、Light、高对比或自定义模板；真实暗色静态改善，不是逐帧通过。
- 新原生 retained SemanticZoom 真机例：对详情视图编辑框赋值，实际按钮前往组概览再返回，编辑内容保持不重置。4 项独立测试过去，绑定与减少动效可重复。未复制 WinUI 容器 TogglePattern、捏合手势、组同步或做逐帧配对。
- preview.24 尚未发布/打包验收，InfoBarPanel 独立测试待修；最近可靠包仍 preview.23。

### 2026-12-18 04:28（192 DPI）InfoBarPanel 可访问真机与预览包
- 新 InfoBarPanel 跟随原 AwA 的独立标题、消息、额外内容和动作，宽度不够时整组自动转纵，也可显式选择。未添加 InfoBar 容器才有的严重度或关闭契约。
- 实机 Gallery 行布局切至列布局，动作相对标题从 -13 到 +108 物理像素；前后两次原生 History 按钮都实际执行且同一计数器从0→1→2。原生 UIA 控件树清楚暴露 PART_Title 与 PART_Message 两个文本，按钮不重复。未以该夹具宣称全像素。
- 最终 preview.24：Release 零警告/错误，107 项通过，正式 NuGet 本机文件内 DLL 与通过回归的产物逐字节相同。组合包含实机深色 ComboBox 和 SemanticZoom；未发布。

### 2026-12-18 04:29 preview.24 媒体静音真机回归
- 最新 DLL 本机校验后的全量通过。两个获准测试文件经 Windows 原生 #32770 对话框选择：英文文件播放时间0.24秒，含中文字/井号/百分号的文件0.32秒。取消后仍原文件，暂停的2.28秒不动，没有发送全局物理键鼠。
- 最新 Avalonia 静音播放器 WGC：avalonia-media-acceptance/20261218-042925-056，54个无损帧，53个变化；中心180×518 stripe的上下各46,620个像素都随时间变化，所有记录整行黑像素为0。真实暂停2.80秒，跳到4秒后恢复。只覆盖该视频、静音、这块Windows真机裁区，绝非有声或全部格式保证。

### 2026-12-18 04:37 RefreshContainer 与 RefreshVisualizer
- 新 Avalonia 使用原生 RefreshContainer/ScrollViewer 的拖拽手势和 deferral，保留四方向配置、阈值、AwA 圆形视觉器、F5/按钮、异步防重入、卸载取消以及错误回调。
- Release 9 项独立测试，包括实际 Headless 模拟 MouseDown/Move/Up：40 DIP 短拉不刷新、110 DIP 长拉刷新；真实子按钮普通点击、四方向 native wiring、异步与取消。四方向 wiring 不等于实体鼠标测试；子按钮拖动隔离、每方向手势和帧动画未真机。
- 真机独立 Gallery 通过按钮的同一事件发两次刷新，只记录 Loaded revision 1；正常按钮后续一次产生 Loaded revision 2。两次分开的 UIA Invoke 本身间隔2秒，不能用来声称是并发请求。
- preview.25 Release 零警告/错误，116 项过，包内 DLL 与测试版本一致；未发布。真机的输入来自已验证 HWND 的 UIA，不代表物理下拉。

### 2026-12-18 04:46（192 DPI）Avalonia SwipeControl
- 新四向动作控件保留独立子输入，支持每侧 Reveal/Execute、阈值、取消、RemainOpen，使用真实原生按钮。Release 3项专项测试含 Headless 鼠标、UIA与子编辑，整库122项过。
- 真实 Gallery 先确认收起时无可达 Archive，再显式打开前缘动作。实际按钮160×216，与同配置原AwA夹具一致；归档只执行一次，随后关闭并从可达树消失。物理拖动、图标、逐帧未验。
- preview.26 本机包已解包校验最终 DLL，Release零警告，未发布。另包括新 ItemContainer 的 Headless 选择/Action测试。

### 2026-12-18 04:46 ItemContainer 真机无障碍
- Windows Gallery 独立实例暴露原生 SelectionItem；实际 Select/RemoveFromSelection 状态正确。用 UIA 点击内部 Item tools 真调用一次，行的选中状态保持不变。不是列表虚拟化测试，也不当成双击动画/所有手势像素通过。

### 2026-12-18 04:56 ScrollBar、Swipe面层及锁定边框
- 独立 Avalonia ScrollBar 保留原生 Track/Thumb/RepeatButton、两轴、真实双向 Source 和原生 RangeValue。Headless 4项含真实事件模拟拖/翻页、滚轮/键盘和源更换解绑。真正 Windows Gallery RangeValue 写入 20→64→38，显示值同步，控件644×28（横向14 DIP）。真实物理拖与逐帧另验。
- 关闭状态 Swipe 来自同一输入500×68 DIP；Avalonia avalonia-swipe-rest-045739 与原 awa-swipe-rest-color-044632 均实拍RGB243，内部940×80注册仍有1,336像素不同，RGB通道MAE0.6802。新增可选操作图标（Avalonia 原生 Geometry/IImage/文字/生成器，不等同原自定义 IconSource 类型）。本次只有关闭态配对，不冒称图标/动画严格相同。
- 自绘窗锁定窗口 -Build Release -Locked -Passive：真实 Win32 WS_THICKFRAME 与 WS_MAXIMIZEBOX 均无，抽查456个边/角坐标无缩放码；最大化 UIA disabled 且中心HTCLIENT=1，不宣称Snap可用；搜索1、标题2、关闭20，系统菜单含Close。没有打开Snap/系统菜单或实际拖拽。首次清理等待警告后复查隔离窗已关闭。
- preview.27 在实际 Windows 本机已校验 NuGet 内 DLL，Release 零警告/错误，128项通过，未发布。

### 2026-12-18 05:02 SwipeControl 的容器可达性
- 新增真正原生 UIA Group，只暴露公开的控件名称与真实子树，不实现假的 Toggle / ExpandCollapse / Invoke。Headless Window 级测试验证正文保留、打开后恰好一个原生 Archive 按钮、动作文字装饰不重复朗读。
- Windows 真机 --parity-awa-swipe-surface 的 Control view 测到恰好一个具名 Group 1000×136；中心 Swipe Right 是真实 Text，收起时 Accept/Flag 不暴露。仍未做真实滚动父手势/触摸/各动画状态。
- preview.28 Release 零警告/错误，129 项通过，包内 DLL与测试产物逐字节验证一致，仅本机。

 
### 2026-12-18: ToggleSplitButton icon states (preview.29)
 
Against original AwA, the isolated light icon sample at 192 DPI measured a 156x66 physical-pixel named split control, 82x66 primary action, 72x66 dropdown action, with a 2-pixel center seam. Original AwA's primary segment reported 84x66 inclusive of its seam; no whole-image comparison is claimed. Windows UIA independently named the two actions Bullets and Bullet alternatives, and the root native TogglePattern went Off to On. Headless native pointer tests independently check primary toggle, dropdown open, no accidental retoggle, white checked chevron and the checked-open secondary background while the primary stays unchanged. Ordinary text sizing remains on the native 32-DIP layout. The Windows fixture uses representative vector artwork and text alternatives; glyph/popup imagery, transient animation and exact pixels remain unverified. Release: 131/131 and the preview.29 NuGet DLL hash matches the tested Release DLL. The package is local only.

### 2026-12-18 06:33 +08 – AwA horizontal PipsPager in Avalonia (preview.40)

* Original AwA 200% reference: `artifacts/awa-pipspager-states-003906/0.png`. Rest normal/selected dots share #868686 at their centers, dot bounds 8×8 and 12×12 px; the rail is 216×48 px. Avalonia uses native 24-DIP arrows and 12-DIP-wide pips, no added spacing, with a 4/6 DIP normal/selected mark and the original Windows glyph. This follows original AwA rather than forcing the stock Avalonia or WinUI selection paint.
* Release `tools/accept-avalonia-pips-vertical.ps1 -Horizontal`: real Windows native peers widths [48,24,24,24,24,24,48], x [0,48,72,96,120,144,168], heights all 48; actual selection from native provider commits page 3. Vertical sibling remained 48×216 with native selection. Skia 200% tests check the color, sizing, separate hover, press and keyboard focus, and theme resources. The rasterized Windows chevron still has an 11×16 dark footprint in Avalonia vs AwA 12×16; this is not strict screenshot or animation parity.
* Full Release regression 162/162, zero warnings/errors. Local `artifacts/avalonia-preview/AwA.FluentUI.Avalonia.0.1.0-preview.40.nupkg` packed; its tested DLL SHA256 is B2D38C07CB9403E7B1A0B8B22FC751C3F329CAB133BA9C03576CFAA7046BDE9D. Not published.


### 2026-12-18 06:40 +08 – Native Avalonia ToolTip placement (preview.41)

* Avalonia now keeps the real native Tooltip and the real input owner. It accepts a same-window external Control and an anchor-local rectangle, understands the 2D transformed bounding box, and applies only the chosen axis's offset (positive outward, with zero and negative valid). It preserves local native bindings and native collision flipping, timing, keyboard/Escape and removal. The first open or a native reposition uses the current anchor; external-target movement alone is not yet guaranteed to trigger reposition.
* `tools/accept-avalonia-tooltip-placement.ps1`: isolated Windows native Tooltip at 192 DPI. Target width 360 px; measured center and top relative to target origins exactly 70/106 DIP, same as the equivalent original AwA fixture. Native Tooltip width 182 px and close verified. This measures geometry and opening/closing, not full pixel or animation parity.
* Full 169/169, Release 0 warnings/errors. The local preview.41 packaged DLL matches tested SHA256 089245AE2E437E53AB8424CAB85703D395E3AB20D59067851B129636C4B668E8; not published.


### 2026-12-18 06:46 +08 – Avalonia Tooltip tracks an external layout target without reopening (preview.42)

* A true Windows native tooltip in `tools/accept-avalonia-tooltip-placement.ps1` followed the external target by exactly +110/+24 physical px at 192 DPI, held the same native UIA runtime ID, opened exactly once, and then closed. It preserves preview.41 initial geometry (70/106 DIP), aside from changed position. Headless tests also cover target hiding/removal and fallback, original timeout, focus, styling priority, and cleanup.
* Reposition is scoped to explicitly prepared or templated native Tooltip instances and layout changes; it does not silently replace bare string tooltips or poll transform-animation frames. Their existing open-time placement behavior is retained.
* Release 0 warnings/errors, 172/172, local `artifacts/avalonia-preview/AwA.FluentUI.Avalonia.0.1.0-preview.42.nupkg` matches the tested assembly hash 4CA2EE43F6EC5FC53DACB689AB1CD2E36690D092CF4B2A40CCE0E7E2858D8D5C. Not published.


### 2026-12-18 06:52 +08 – Light non-editable ComboBox chevron, Avalonia preview.43

* Reproduced the darker glyph on the current preview.42 in a separate non-activated Windows fixture (192 DPI). Its 60×38 rest crop `artifacts/avalonia-combo-42-rest-064810-761/0.png` was identical to the older screenshot. The 62 visible pixels occupied exactly the same coordinates as the original AwA glyph; the strongest RGB50 pixel, not the shape, differed from AwA RGB96.
* Scoped the fix to the native Blended normal chevron resource on light, non-editable AwA ComboBox. Use the AwA secondary ink (#9E000000 fallback), honor explicit resources and native local/ancestor bindings, and preserve all other native mode/state brushes. The default face on Avalonia is still #F8F8F8; no background changes. `tools/accept-avalonia-combo-arrow-color.ps1` captured `artifacts/avalonia-combo-43-rest-065144-558/0.png`: RGB50→94 vs AwA96, 62/62 spatial support unchanged, mean error for the 62 glyph pixels 29.258→3.903, max full-ROI channel error 46→8. The face and vector antialiasing are not identical.
* `tools/accept-avalonia-combo-selected-blue.ps1` used the separate owner-validated native popup, `artifacts/avalonia-combo-blue-065153-559`, and verified 172 fully painted #0067C0 pixels in the Green marker and real UIA collapse. Arrow motion and other themes are not claimed by these captures.
* Full Release 175/175 with zero warnings/errors. Local `artifacts/avalonia-preview/AwA.FluentUI.Avalonia.0.1.0-preview.43.nupkg` matches tested assembly SHA256 18E546C26EF6546F7275162AAFD54D92941EBCA2E508F06D73E4AAF755F5731E. Not published.


### 2026-12-18 07:09 +08 – Avalonia ComboBox arrow motion, preview.44

The non-editable port uses the original AwA sampled 150 ms down and 300 ms rebound, queues a rapid release behind the press sweep, and retains the native selection, popup and keyboard paths. The first Windows recording had only a baseline because the 2-second capture stopped before UIA delivered the replay. The clean scoped runner uses 5 seconds, records input and compositor QPC timestamps, and subtracts the per-frame local modal background (the native pressed face darkens). No desktop-wide input or diagnostic code is installed in the library.
* At 192 DPI the 30-frame short and long takes `avalonia-combo-queue-motion-070713-243` and `avalonia-combo-queue-motion-070704-276` measured down +3.752236 px, overshoot −1.502226 px, and settled +0.000707 px. Short actual hold 42.7315 ms reached the low point after cancel; long actual hold 370.651 ms reached it before. The final preview.44 build repeated the short case (`avalonia-combo-queue-motion-070904-813`): 29 frames, +3.752/−1.502/0.001. WGC may skip display refreshes and the scoped test uses synthetic routed events, not physical input; this is not every-state or exact native WinUI animation parity.
* `tools/accept-avalonia-combo-selected-blue.ps1`, `avalonia-combo-blue-070917-202`: still 172 exact #0067C0 pixels in the selected marker, with real UIA collapse.
* Full Release 180/180, zero warnings/errors. Local package `artifacts/avalonia-preview/AwA.FluentUI.Avalonia.0.1.0-preview.44.nupkg` includes the tested DLL SHA256 5E84A3DFB33635768823F2AF6539F161450CBD541FF3287CA3553D59ACC2073E. Not published.


### 2026-12-18 07:15 +08 – Avalonia Pivot uses the AwA selected-line height (preview.45)

* The production TabItem selection template already puts its underline on the selected item rather than moving a generic indicator. A controlled 192 DPI render showed the old height was 4 px. Align the local Pivot-only underline to 3 DIP high and 2 DIP above the bottom without changing native tab selection, focus, RTL, or page retention. The themable native TabItemHeaderSelectedPipeFill remains available; do not override the system palette globally.
* In the dedicated 4-tab opt-in Windows fixture, `tools/accept-avalonia-pivot-email.ps1` exercised native SelectionItem All→Unread. `artifacts/avalonia-pivot-email-071413-140` captures the two actual painted endpoint geometries (aligned crop x,y,w,h): [24,86,53,6], [125,86,151,6]. Original AwA reference gives [24,86,52,6], [124,86,150,6]; y/height match, remaining x/width differ by 1–2 px. Captured A blue #0078D4, original AwA #005FB8 and earlier official WinUI #0067C0; highlight color and typography remain separate differences. The two WGC endpoint frames do not prove timing parity or page-body animation; Headless render regression also covers the selected-item endpoint, live resource override, and native behavior.
* Full Avalonia Release 182/182, no warnings/errors. Local `artifacts/avalonia-preview/AwA.FluentUI.Avalonia.0.1.0-preview.45.nupkg` matches tested DLL SHA256 A56F0DAFB35F09036BE4D2FBDD300B935BDA9E10D722A43411DAD95653ACED02. Not published.


### 2026-12-18 07:20 +08 – Avalonia FlipView vertical drag (preview.46)

* The default native Carousel used to leave the Y offset at zero on a real test drag. The retained current page now follows a vertical pointer gesture after 6 DIP of travel, with release at 20% of viewport height required to change index. Headless raw pointer tests cover cancellation, below-threshold release, rejecting horizontal input, endpoint damping/looping, and leaving the nested button and ScrollViewer in control of their own input. The current page moves during drag; the unrealized adjacent page is still not drawn alongside it (so not a finished original-AwA trajectory match).
* Windows isolated `--parity-awa-flipview-vertical-replay`, `tools/accept-avalonia-flipview-drag.ps1`: 45 DIP keeps page 1, 75 DIP commits page 2, and the actual page-two automation element is visible. This is scoped routed input, not a hardware touch test. New focused Flip tests plus full Release: 187/187, 0 warnings/errors.
* Local `artifacts/avalonia-preview/AwA.FluentUI.Avalonia.0.1.0-preview.46.nupkg` matches the tested assembly SHA256 F9DBC8B8FB2D170E063ABCAC3C2C38160848672C0AC512E24ACE7EE7E375EAEF. Not published.


### 2026-12-18 07:28 +08 – Avalonia SwipeControl outside press (preview.47)

The live tray registers a same-window TopLevel press handler only when reveal is open, removes it upon closing/detaching, checks the full host rather than the translated face, and leaves the event untouched for sibling/scroll input. Armed drag is not interrupted; effective Execute + first item RemainOpen stays open, while Reveal + RemainOpen does not block outside dismissal. Headless tests cover 11 Swipe cases including real touch on a neighboring scroll viewer, reattachment across windows and action handling.
Windows isolated `artifacts/avalonia-swipe-outside-47`, `--parity-awa-swipe-outside` and `tools/accept-avalonia-swipe-outside.ps1`: initial action count 0, opened action count 2, a same-window routed replay preserved the outside native button's click exactly once and closed the tray. This is scoped input, not a hardware touch or native WinUI pixel comparison.
192/192 Release, zero warnings/errors. The isolated .47 assembly, Release test DLL, and local package `artifacts/avalonia-preview/AwA.FluentUI.Avalonia.0.1.0-preview.47.nupkg` share SHA256 8CCFB30EA6CBFB173F70819B4B1DADF5214AC62C1AD426758AA790D02EBA955E. Not published.


### 2026-12-18 07:33 +08 – Avalonia Reveal neutral painting (preview.48)

The Avalonia Reveal button gains the original semantic default, foreground and pressed brushes, escaping the native accent fallback while retaining its real Avalonia template, focus/selection/input, explicit resting color overrides and Execute palette. Headless actual render goes from #0067B9 to approximately RGB245 on RGB243, pressed approximately RGB220, dark approximately RGB39 on RGB32. Controls still tracked their ancestor resource changes, and a named high-contrast theme uses its system resource family; no OS theme changed and no claim of Windows high-contrast pixel matching.

Windows 192 DPI, `tools/accept-avalonia-swipe-outside.ps1 -MeasurePalette`, candidate `artifacts/avalonia-swipe-palette-073216-647`, 260×20 owned crop: Accept and Flag both exact flat RGB245, equal to the original AwA sample's settled flat areas. Outside-click dismissal and native neighbor click count 1 reverified. This is matching sampled default fill, not whole-control pixel/animation parity.
Full Release 195/195, zero warnings/errors. Tested, Windows fixture, and local `artifacts/avalonia-preview/AwA.FluentUI.Avalonia.0.1.0-preview.48.nupkg` DLL SHA256 D14CD1B322CADE33BA03BF212C4A0B904D41B76E74758F5368CD48D16D0360D3. Not published.


- Swipe preview.49: Windows fixture now confirms the two-gesture AwA side transition (Left -> closed -> Right), not an opposite tray preview during the first gesture. See the feature acceptance log; no pixel parity claim.

- Preview.50: Windows at 192 DPI verified real adjacent FlipView page paint while held, separate Reveal icon/label ink, and editable Font Size upward keyboard opening. Detailed evidence in avalonia-feature-acceptance.md; no strict pixel/animation pass inferred.

- Preview.51: deterministic FlipView release from held pose and actual Windows captured forward stages, with no backward jump. Measured crop is a diagnostic, not strict paired WinUI animation equality. See feature acceptance log.
