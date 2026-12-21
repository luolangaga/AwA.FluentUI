namespace AwA.FluentUI.Gallery;

/// <summary>Gallery stylesheet: shell layout, cards, tiles and the native file browser.</summary>
internal static class GalleryStyles
{
    /// <summary>File browser rules. Kept separate so the panel can carry its own scoped sheet: modal portals render outside the view subtree and miss view-scoped rules.</summary>
    public const string FilePickerCss = @"
.gal-fp { display: flex; flex-direction: column; gap: 8px; width: 100%; min-width: 0; }
.gal-fp-path { display: flex; flex-direction: row; align-items: center; gap: 8px; }
.gal-fp-body { display: flex; flex-direction: row; gap: 8px; height: 300px; min-height: 0; }
.gal-fp-places { display: flex; flex-direction: column; flex: 0 0 150px; gap: 2px; overflow-y: auto; }
.gal-fp-items { display: flex; flex-direction: column; flex: 1 1 auto; min-width: 0; gap: 2px; overflow-y: auto; }
.gal-fp-tiles { flex-direction: row; flex-wrap: wrap; align-content: flex-start; gap: 6px; }
";

    public const string Css = @".gal-root {
    --gal-layer: #f3f3f3;
    --gal-card: #f9f9f9;
    --gal-line: #e5e5e5;
    --gal-hover: rgba(0,0,0,.0373);
    --gal-pressed: rgba(0,0,0,.0241);
    --gal-selected: rgba(0,0,0,.0605);
    --gal-nav-selected: var(--SubtleFillColorSecondaryBrush, var(--gal-hover));
    --gal-nav-selected-hover: var(--SubtleFillColorTertiaryBrush, var(--gal-pressed));
    --gal-text: #1b1b1b;
    --gal-text-2: #616161;
    --gal-code: #f6f6f6;
    position: relative; width: 100%; height: 100%; display: flex; flex-direction: column;
    /* The window backdrop (Mica) is painted by DWM under the client area, so the layer must be translucent. */
    background-color: var(--gal-layer); color: var(--gal-text);
    font-family: ""Segoe UI Variable Text"", ""Segoe UI"", ""Microsoft YaHei UI"", system-ui, sans-serif;
    font-size: 14px; line-height: 20px;
}
:root[data-theme=""dark""] .gal-root {
    --gal-layer: #202020; --gal-card: #272727; --gal-line: #3a3a3a;
    --gal-hover: rgba(255,255,255,.0605); --gal-pressed: rgba(255,255,255,.0419);
    --gal-selected: rgba(255,255,255,.0837); --gal-text: #ffffff; --gal-text-2: #c5c5c5; --gal-code: #242424;
}
@media (prefers-color-scheme: dark) {
    :root:not([data-theme]) .gal-root {
        --gal-layer: #202020; --gal-card: #272727; --gal-line: #3a3a3a;
        --gal-hover: rgba(255,255,255,.0605); --gal-pressed: rgba(255,255,255,.0419);
        --gal-selected: rgba(255,255,255,.0837); --gal-text: #ffffff; --gal-text-2: #c5c5c5; --gal-code: #242424;
    }
}
:root[data-theme=""high-contrast""] .gal-root {
    --gal-layer: #000000; --gal-card: #000000; --gal-line: #ffffff; --gal-text: #ffffff; --gal-text-2: #ffffff;
    --gal-hover: #1a1a1a; --gal-pressed: #262626; --gal-selected: #333333; --gal-code: #000000;
    --gal-nav-selected: var(--gal-selected); --gal-nav-selected-hover: var(--gal-selected);
}

.gal-search { width: 100%; max-width: 700px; }
/* One focus cue across the rounded field, including the trailing icon. */
.gal-root .gal-search:focus-within {
    outline: none;
    background-color: var(--TextControlBackgroundFocused, var(--aw-control));
    border-bottom-color: var(--AccentFillColorDefaultBrush, var(--aw-accent));
}
.gal-root .gal-search > [part=""input""]:focus {
    outline: none; box-shadow: none;
}
:root[data-theme=""high-contrast""] .gal-root .gal-search:focus-within {
    outline: 2px solid var(--gal-text); outline-offset: -2px;
}
/* At the observed 840 DIP compact size, search ends near 60% of the client width.
   Width may contract further for a longer localised application title. */
@media (min-width: 760px) and (max-width: 1007px) {
    .gal-root .fwtb-lane { max-width: calc(60vw - 211px); }
    .gal-root .fwtb-has-back .fwtb-lane { max-width: calc(60vw - 255px); }
}
.gal-body { position: relative; display: flex; flex: 1; min-height: 0; }

.gal-shell-body { display:flex; flex-direction:column; flex:1; min-width:0; min-height:0; }
.gal-top-mode .gal-surface { border-left:0; border-top-left-radius:0; }
.gal-top-nav { position:relative; display:flex; align-items:center; flex:none; height:46px;
    padding:0 0 0 8px; overflow:visible; }
.gal-top-probe { position:absolute; left:0; top:0; display:flex; width:max-content; visibility:hidden; pointer-events:none; }
.gal-top-entry,.gal-top-more { flex:none; position:relative; }
.gal-top-face { display:flex; align-items:center; gap:8px; flex:none; white-space:nowrap; font-weight:400; pointer-events:none; }
.gal-top-chevron { display:inline-flex; align-items:center; justify-content:center; font-size:10px; line-height:12px;
    transform:rotate(0deg); transition:transform 167ms cubic-bezier(0.1,0.9,0.2,1); }
.gal-top-group[aria-expanded='true'] .gal-top-chevron { transform:rotate(180deg); }
.gal-top-button { position:relative; flex:none; height:36px; min-width:0; margin:0; padding:0 12px;
    display:flex; align-items:center; justify-content:center; border:0; border-radius:4px;
    background:transparent; box-shadow:none; color:var(--gal-text); font-size:14px;
    transition:background-color 83ms cubic-bezier(0,0,0,1); }
.gal-top-button:hover { background:var(--gal-hover); }
.gal-top-button:active { background:var(--gal-pressed); }
.gal-top-button:focus-visible { outline:2px solid var(--gal-text); outline-offset:-2px; }
.gal-top-settings,.gal-top-dots { width:48px; padding:0; }
.gal-top-mark { position:absolute; top:38px; left:0; width:16px; height:3px; z-index:1;
    border-radius:4px; background-color:var(--gal-selection-accent,var(--aw-accent)); pointer-events:none; }
.gal-top-mark-move { transition:transform 200ms cubic-bezier(.1,.9,.2,1); }
.gal-top-spacer { flex:1; min-width:0; }
/* ---------------- navigation pane ---------------- */
.gal-rail {
    width: 320px; flex-shrink: 0; display: flex; flex-direction: column;
    min-height: 0; overflow: hidden;
    position: relative;
    transition: width 167ms cubic-bezier(0,0,0,1);
}
.gal-rail-compact { width: 48px; }
.gal-rail-spacer { width: 48px; flex: 0 0 48px; }
.gal-rail-overlay {
    position: absolute; z-index: 3; left: 0; top: 0; bottom: 0;
    background-color: var(--gal-layer);
    transition: width 100ms cubic-bezier(.1,.9,.2,1);
}
.gal-rail-float {
    width: 320px; max-width: 90%;
    border: 1px solid var(--gal-line); border-radius: 0 8px 8px 0;
    box-shadow: 1px 4px 8px rgba(0,0,0,.12);
    transition: width 200ms cubic-bezier(.1,.9,.2,1);
}
.gal-rail-dismiss { position: absolute; z-index: 2; inset: 0; padding: 0; border: 0; background: transparent; }
.gal-nav {
    position: relative; display: flex; align-items: center; gap: 16px; height: 36px; flex-shrink: 0;
    margin: 2px 0;
    padding: 0 12px 0 16px; border: 0; border-radius: 4px; background-color: transparent;
    color: var(--gal-text); text-align: left; cursor: pointer; font-size: 14px;
    transition: background-color 83ms cubic-bezier(0,0,0,1);
}
.gal-nav-branch { position: relative; display: flex; flex-direction: column; flex-shrink: 0; min-width: 0; }
.gal-nav-branch > .gal-nav { width: 100%; padding-right: 36px; }
.gal-nav-expand {
    position: absolute; top: 2px; right: 0; width: 36px; height: 36px; padding: 0; border: 0; border-radius: 4px;
    display: flex; align-items: center; justify-content: center; background-color: transparent; cursor: pointer;
}
.gal-nav:hover, .gal-nav-branch:hover > .gal-nav { background-color: var(--gal-hover); }
.gal-nav:active, .gal-nav-branch:active > .gal-nav { background-color: var(--gal-pressed); }
.gal-nav:focus-visible { outline: 2px solid var(--gal-text); outline-offset: -2px; }
.gal-nav .gal-symbol { width: 16px; font-size: 16px; line-height: 20px; }
.gal-nav-label { flex: 1; min-width: 0; white-space: nowrap; overflow: hidden; text-overflow: ellipsis; }
/* WinUI 3 keeps nested rows at the top-level height and aligns their text with the parent label:
   16px padding + 16px icon + 16px gap. */
.gal-nav-sub { padding-left: 48px; height: 36px; font-size: 14px; }
.gal-nav-pill-clip {
    position: absolute; left: 0; top: 0; width: 3px; height: 0;
    overflow: hidden; pointer-events: none;
}
.gal-nav-pill-shape {
    position: absolute; left: 0; top: 0; width: 3px; height: 16px; border-radius: 1.5px / 2px;
    background-color: var(--gal-selection-accent, var(--aw-accent)); pointer-events: none;
    animation-name: var(--gal-pill-motion, none);
    animation-duration: 600ms; animation-timing-function: linear; animation-fill-mode: both;
}
.gal-nav-pill-outgoing { opacity: 0; }
@keyframes gal-pill-leave-a {
    from { transform: scaleY(1); opacity: 1; animation-timing-function: cubic-bezier(.9,.1,1,.2); }
    33.29% { transform: scaleY(var(--gal-pill-peak, 1)); opacity: 1; }
    33.3%, to { transform: scaleY(var(--gal-pill-peak, 1)); opacity: 0; }
}
@keyframes gal-pill-land-a {
    from, 33.29% { transform: scaleY(var(--gal-pill-peak, 1)); opacity: 0; }
    33.3% { transform: scaleY(var(--gal-pill-peak, 1)); opacity: 1; animation-timing-function: cubic-bezier(.1,.9,.2,1); }
    to { transform: scaleY(1); opacity: 1; }
}
@keyframes gal-pill-depth-out-a { from { transform: scaleY(1); opacity: 1; } to { transform: scaleY(0); opacity: 0; } }
@keyframes gal-pill-depth-in-a { from { transform: scaleY(0); } to { transform: scaleY(1); } }
@keyframes gal-pill-leave-b {
    from { transform: scaleY(1); opacity: 1; animation-timing-function: cubic-bezier(.9,.1,1,.2); }
    33.29% { transform: scaleY(var(--gal-pill-peak, 1)); opacity: 1; }
    33.3%, to { transform: scaleY(var(--gal-pill-peak, 1)); opacity: 0; }
}
@keyframes gal-pill-land-b {
    from, 33.29% { transform: scaleY(var(--gal-pill-peak, 1)); opacity: 0; }
    33.3% { transform: scaleY(var(--gal-pill-peak, 1)); opacity: 1; animation-timing-function: cubic-bezier(.1,.9,.2,1); }
    to { transform: scaleY(1); opacity: 1; }
}
@keyframes gal-pill-depth-out-b { from { transform: scaleY(1); opacity: 1; } to { transform: scaleY(0); opacity: 0; } }
@keyframes gal-pill-depth-in-b { from { transform: scaleY(0); } to { transform: scaleY(1); } }
/* Selected rows use the subtle secondary fill; pointer-over uses the tertiary fill.
   Keep the file picker's independent selected state unchanged. */
.gal-nav.gal-selected { background-color: var(--gal-nav-selected); }
.gal-nav.gal-selected:hover, .gal-nav-branch:hover > .gal-nav.gal-selected { background-color: var(--gal-nav-selected-hover); }
.gal-nav.gal-selected:active, .gal-nav-branch:active > .gal-nav.gal-selected { background-color: var(--gal-nav-selected); }
.gal-rail-compact .gal-nav { justify-content: center; padding: 0; }
.gal-rail-compact .gal-nav-label, .gal-rail-compact .gal-section, .gal-rail-compact .gal-chevron { display: none; }
.gal-section {
    flex-shrink: 0; height: 40px; margin: 8px 0 0; padding: 12px 16px 0;
    display: flex; align-items: flex-end; box-sizing: border-box;
    font-size: 12px; font-weight: 400; line-height: 16px; color: var(--gal-text-2);
}
.gal-section-first { margin-top: 0; }
.gal-chevron {
    font-family: ""Segoe Fluent Icons"", ""Segoe MDL2 Assets""; font-size: 12px; line-height: 12px;
    color: var(--gal-text-2); transition: transform 167ms cubic-bezier(0,0,0,1);
}
.gal-chevron-open { transform: rotate(180deg); }
.gal-rail-scroll { flex: 1; min-height: 0; overflow-y: auto; overflow-x: hidden; }
/* Inset each rounded row without shortening the footer's full-width separator. */
.gal-rail-inner { position: relative; display: flex; flex-direction: column; min-width: 0; margin: 0 4px; }
.gal-rail-foot { flex: 0 0 auto; padding: 10px 4px 4px; border-top: 1px solid var(--gal-line); }
.gal-rail-foot .gal-nav { width: 100%; }
.gal-settings-glyph { flex-shrink: 0; pointer-events: none; }
.gal-footer-pill { position: absolute; left: 1px; top: 10px; width: 3px; height: 16px; border-radius: 1.5px / 2px;
    background-color: var(--gal-selection-accent, var(--aw-accent)); pointer-events: none; }
.gal-rail-settings-active .gal-nav-pill-clip { visibility: hidden; }

/* ---------------- content surface ---------------- */
.gal-surface {
    flex: 1; min-width: 0; display: flex; flex-direction: column;
    background-color: var(--gal-card);
    border-top-left-radius: 8px; border: 1px solid var(--gal-line); border-right: 0; border-bottom: 0;
    overflow: hidden;
}
.gal-scroll { flex: 1; min-height: 0; overflow-y: auto; overflow-x: hidden; }
.gal-page { padding-bottom: 36px; }
.gal-page-padded { padding: 32px 36px 36px; }
.gal-category-page .gal-stack { gap: 18px; }
.gal-category-page .gal-grid { grid-template-columns: repeat(auto-fill, 300px); }
@media (max-width: 420px) {
    .gal-category-page .gal-grid { grid-template-columns: minmax(0, 1fr); }
}
.gal-category-page .gal-card { height: 96px; min-height: 96px; }
.gal-stack { display: flex; flex-direction: column; gap: 20px; min-width: 0; }
.gal-title { font-size: 28px; line-height: 36px; font-weight: 600; font-family: ""Segoe UI Variable Display"", ""Segoe UI Variable Text"", ""Segoe UI"", sans-serif; }
.gal-heading { font-size: 16px; line-height: 22px; font-weight: 600; }
.gal-muted { color: var(--gal-text-2); }
.gal-row { display: flex; align-items: center; gap: 12px; flex-wrap: wrap; }
.gal-spacer { flex: 1; }

/* ---------------- hero ---------------- */
/* Keep the artwork within the header; cards and filters reserve their space in flow. */
.gal-home-header { position: relative; display: flex; flex-direction: column; padding-bottom: 22px; }
.gal-hero-backdrop { position: absolute; inset: 0; overflow: hidden; pointer-events: none; }
.gal-hero { min-height: 203px; display: flex; align-items: flex-start; }
.gal-hero-art {
    position: absolute; left: 0; top: 0; width: 100%; height: 100%;
    object-fit: cover; object-position: 100% 0%;
}
.gal-hero-art-dark { display: none; }
:root[data-theme=""dark""] .gal-hero-art-light { display: none; }
:root[data-theme=""dark""] .gal-hero-art-dark { display: flex; }
@media (prefers-color-scheme: dark) {
    :root:not([data-theme]) .gal-hero-art-light { display: none; }
    :root:not([data-theme]) .gal-hero-art-dark { display: flex; }
}
:root[data-theme=""high-contrast""] .gal-hero-art,
:root[data-theme=""high-contrast""] .gal-hero-fade { display: none; }
.gal-hero-bottom-fade {
    position: absolute; inset: 0;
    background: linear-gradient(180deg, transparent 73%, var(--gal-card) 94%);
}
.gal-hero-fade {
    position: absolute; left: 0; top: 0; width: 100%; height: 100%;
    background: linear-gradient(90deg, rgba(243,243,243,.92) 0%, rgba(243,243,243,.55) 32%, rgba(243,243,243,0) 62%);
}
:root[data-theme=""dark""] .gal-hero-fade {
    background: linear-gradient(90deg, rgba(39,39,39,.92) 0%, rgba(39,39,39,.55) 32%, rgba(39,39,39,0) 62%);
}
.gal-hero-copy { position: relative; display: flex; flex-direction: column; gap: 6px; padding: 48px 36px 12px; max-width: 720px; }
.gal-hero-kicker { font-size: 16px; line-height: 22px; color: var(--gal-text); }
.gal-hero-title { font-size: 40px; line-height: 52px; font-weight: 600; font-family: ""Segoe UI Variable Display"", ""Segoe UI Variable Text"", ""Segoe UI"", sans-serif; }
.gal-hero-intro { max-width: 56ch; color: var(--gal-text-2); }

/* Quick Start is a Gallery route, not an external page. */
.gal-hero-cta {
    align-self: flex-start; display: flex; align-items: center; gap: 10px;
    min-height: 32px; margin-top: 4px; padding: 4px 14px; border: 1px solid transparent;
    border-radius: 4px; color: var(--aw-accent-text); background-color: var(--aw-accent);
    font-size: 14px; font-weight: 600; cursor: pointer;
}
.gal-hero-cta:hover { background-color: var(--aw-accent-hover); }
.gal-hero-cta:active { background-color: var(--aw-accent-pressed); }
.gal-hero-cta:focus-visible { outline: 2px solid var(--gal-text); outline-offset: 2px; }
.gal-quick-stack { max-width: 1064px; width: 100%; margin: 0 auto; gap: 12px; }
.gal-quick-section { display: flex; flex-direction: column; gap: 10px; min-width: 0; padding: 16px;
    border: 1px solid var(--gal-line); border-radius: 6px; background-color: var(--aw-surface); }
.gal-quick-section-heading { display: flex; gap: 12px; align-items: center; }
.gal-quick-code { padding: 8px 12px; min-width: 0; white-space: pre-wrap; overflow-wrap: anywhere;
    border: 1px solid var(--gal-line); border-radius: 4px; background-color: var(--gal-code); }
.gal-quick-controls { align-self: flex-start; }
.gal-quick-routes { display: flex; flex-wrap: wrap; gap: 12px; }
.gal-quick-route { flex: 1 1 272px; min-width: 0; min-height: 86px; display: flex; align-items: center;
    gap: 12px; text-align: left; padding: 16px; border-radius: 8px; border: 1px solid var(--gal-line);
    color: var(--gal-text); background-color: var(--aw-surface); cursor: pointer; }
.gal-quick-route:hover { background-color: var(--gal-hover); }
.gal-quick-route-active { border-color: var(--aw-accent); }
.gal-quick-route-copy { flex: 1; min-width: 0; display: flex; flex-direction: column; gap: 4px; }
.gal-quick-route-copy .gal-heading, .gal-quick-route-copy .gal-muted { white-space: normal; overflow-wrap: anywhere; }
.gal-quick-route-icon { color: var(--aw-accent); width: 24px; font-size: 22px; line-height: 28px; }
.gal-quick-track { display: flex; flex-direction: column; gap: 12px; min-width: 0; }
.gal-quick-choice-hint { padding: 8px 0; }
.gal-code.gal-code-wrap { white-space: pre-wrap; overflow-wrap: anywhere; }

/* tile row floats over the hero and scrolls horizontally like WinUI Gallery */
.gal-tiles {
    position: relative; display: grid; grid-auto-flow: column; grid-auto-columns: 232px;
    gap: 12px; padding: 0 36px 8px;
    overflow-x: auto; overflow-y: hidden;
}
.gal-tile {
    position: relative; display: flex; flex-direction: column; align-items: flex-start; gap: 4px; min-height: 172px;
    padding: 24px; border: 1px solid var(--gal-line); border-radius: 8px;
    background-color: var(--aw-surface); color: var(--gal-text); text-align: left; cursor: pointer;
    transition: background-color 83ms cubic-bezier(0,0,0,1), transform 167ms cubic-bezier(0,0,0,1);
}
.gal-tile:hover { background-color: var(--aw-control-hover); transform: translateY(-2px); }
.gal-tile:active { transform: scale(.99); }
.gal-tile:focus-visible { outline: 2px solid var(--gal-text); outline-offset: 2px; }
.gal-tile-icon { font-size: 28px; line-height: 36px; margin-bottom: 12px; }
.gal-tile-title { font-weight: 600; }
.gal-tile-desc { font-size: 12px; line-height: 16px; color: var(--gal-text-2); }
.gal-tile-link { position: absolute; right: 12px; bottom: 12px; font-size: 14px; color: var(--gal-text-2); }

/* ---------------- filter pills ---------------- */
.gal-filters { display: flex; justify-content: center; gap: 8px; padding: 24px 0 16px 36px; }
.gal-pill {
    display: flex; align-items: center; gap: 8px; height: 32px; padding: 0 23px;
    border: 1px solid var(--gal-line); border-radius: 16px; background-color: var(--aw-surface);
    color: var(--gal-text); cursor: pointer; font-size: 14px;
    transition: background-color 83ms cubic-bezier(0,0,0,1);
}
.gal-pill:hover { background-color: var(--aw-control-hover); }
.gal-active, .gal-active:hover { background-color: var(--aw-accent); border-color: var(--aw-accent); color: var(--aw-accent-text); }

/* ---------------- control cards ---------------- */
.gal-sections { display: flex; flex-direction: column; gap: 12px; padding: 0 36px; }
.gal-grid { display: grid; grid-template-columns: repeat(auto-fill, minmax(300px, 1fr)); gap: 12px; }
.gal-grid-single { grid-auto-flow: column; grid-auto-columns: 300px; overflow-x: auto; padding-bottom: 10px; }
.gal-card {
    display: flex; align-items: flex-start; gap: 12px; min-height: 108px; padding: 12px;
    border: 1px solid var(--gal-line); border-radius: 8px; background-color: var(--aw-surface);
    color: var(--gal-text); text-align: left; cursor: pointer;
    transition: background-color 83ms cubic-bezier(0,0,0,1), transform 167ms cubic-bezier(0,0,0,1);
}
.gal-card:hover { background-color: var(--aw-control-hover); }
.gal-card:active { transform: scale(.995); }
.gal-card:focus-visible { outline: 2px solid var(--gal-text); outline-offset: 2px; }
.gal-card-art { width: 48px; height: 48px; flex-shrink: 0; display: flex; align-items: center; justify-content: center; }
.gal-card-art .gal-picture { width: 48px; height: 48px; object-fit: contain; }
.gal-card-art .gal-symbol { font-size: 28px; line-height: 28px; color: var(--aw-accent); }
.gal-card-text { display: flex; flex-direction: column; gap: 2px; min-width: 0; flex: 1; }
.gal-card-name { font-size: 14px; line-height: 20px; font-weight: 600; }
.gal-card-heading { display: flex; flex-wrap: wrap; align-items: center; gap: 4px 6px; }
.gal-verification-badge {
    flex: 0 0 auto; align-self: center; white-space: nowrap;
    font-size: 11px; line-height: 16px; font-weight: 600; color: var(--gal-text);
    padding: 1px 6px; border: 1px solid var(--gal-line); border-radius: 4px; background-color: var(--gal-layer);
}
.gal-verification-legend { font-size: 12px; line-height: 17px; }
.gal-card-desc { font-size: 12px; line-height: 16px; color: var(--gal-text-2); max-height: 48px; overflow: hidden; }


/* WinUI Gallery Settings: 36 DIP side insets, 1064 DIP maximum, and 4 DIP card spacing. */
.gal-settings-page { display: flex; flex-direction: column; padding: 24px 36px 36px; }
.gal-settings-title, .gal-settings-list { width: 100%; max-width: 1064px; align-self: center; }
.gal-settings-list { display: flex; flex-direction: column; gap: 4px; min-width: 0; }
.gal-settings-section { margin: 30px 0 4px 1px; font-weight: 600; line-height: 20px; }
.gal-settings-card .af-heading-icon .gal-symbol { width: 20px; font-size: 20px; }
.gal-setting-choice { width: 168px; }
.gal-theme-choice { width: 120px; }

/* Gallery settings cards deliberately retain the official 68-DIP expander header. */
.gal-settings-expander .af-expand-header { min-height: 68px; }
.gal-settings-expander .af-heading-icon .gal-symbol { width: 20px; font-size: 20px; }
.gal-navigation-choice { width: 120px; }
.gal-settings-actions .fw-input-button { min-width: 120px; }
.gal-settings-version { white-space: nowrap; }
.gal-settings-clone { font-family: ""Cascadia Mono"", ""Consolas"", monospace; font-size: 12px; white-space: normal; overflow-wrap: anywhere; }
.gal-settings-about-list .af-settings-content { flex-shrink: 1; min-width: 0; }
.gal-settings-reference-links { display: flex; flex-direction: column; align-items: flex-start; }
.gal-settings-about-link { align-self: flex-start; }
.gal-settings-feedback { padding: 4px 16px 12px; }

.gal-settings-actions { display: flex; gap: 8px; flex-wrap: wrap; justify-content: flex-end; }
.gal-settings-about-list .gal-settings-card { border: 0; border-radius: 0; }
/* The title row and docked rail are unpainted children of the same shell surface. */
.gal-root .fwshell { background-color: var(--gal-layer); }
.gal-root .gal-rail-overlay:not(.gal-rail-float) { background-color: transparent; }
.gal-root.gal-native-material, .gal-root.gal-native-material .fwshell { background-color: transparent; }
/* The WinUI NavigationView's content panel is a translucent layer above its system backdrop. */
.gal-root.gal-native-material .gal-surface {
    background-color: var(--NavigationViewContentBackground, var(--gal-card));
}

@media (max-width: 760px) {
    .gal-settings-page { padding-left: 20px; padding-right: 20px; }
    .gal-settings-card { flex-wrap: wrap; }
    .gal-settings-card .af-settings-content { max-width: 100%; margin-left: auto; }
}

.gal-catalog-viewport { display:flex; flex-direction:column; overflow:hidden; }
.gal-catalog-viewport > .gal-page-host { display:flex; flex-direction:column; flex:1; min-height:0; }
.gal-catalog-page { display:flex; flex-direction:column; flex:1; min-height:0; gap:14px; }
.gal-catalog-grid { flex:1; min-height:0; width:100%; padding:0; border:0; background:transparent; }
.gal-catalog-grid [part=""item""] { padding:0; border:0; background:transparent; }
.gal-catalog-grid .gal-card { width:100%; height:100%; min-height:0; box-sizing:border-box; }

.gal-pt-preview { display:flex; flex-wrap:wrap; align-items:stretch; gap:16px; min-width:0; }
.gal-pt-options { display:flex; flex-direction:column; gap:6px; flex:1 1 180px; min-width:0; }
.gal-pt-frame { flex:100 1 300px; min-width:0; min-height:360px; overflow:hidden;
    border:1px solid var(--gal-line); border-radius:6px; background-color:var(--gal-layer); }
.gal-pt-page { display:flex; flex:1; min-height:0; flex-direction:column; gap:14px; padding:12px;
    background-color:var(--gal-card); color:var(--gal-text); overflow:auto; }
.gal-pt-grid { display:grid; gap:8px; grid-template-columns:2fr 1fr 1fr; grid-template-rows:120px 120px; }
.gal-pt-large { grid-row:span 2; }
.gal-pt-accent { background-color:var(--AccentFillColorDefaultBrush,#0078d4); }
.gal-pt-tile { background-color:#a9a9a9; }
.gal-pt-tile-light { background-color:#d3d3d3; }
.gal-pt-detail { display:flex; gap:16px; align-items:flex-start; }
.gal-pt-small { width:30%; max-width:150px; flex:none; height:200px; }
.gal-pt-detail-copy { flex:1; min-width:0; display:flex; flex-direction:column; gap:10px; }

/* ---------------- detail ---------------- */
.gal-example, .gal-source { border: 1px solid var(--gal-line); border-radius: 8px; background-color: var(--aw-surface); }
.gal-example { padding: 24px; overflow-x: auto; }
.gal-crumb {
    align-self: flex-start; padding: 6px 12px; border: 1px solid var(--gal-line); border-radius: 4px;
    background-color: var(--aw-surface); color: var(--gal-text); cursor: pointer;
}
.gal-source-head { display: flex; flex-wrap: wrap; align-items: center; }
.gal-source-toggle { flex: 1 1 180px; min-width: 0; justify-content: flex-start; padding: 8px 12px; text-align: left; }
.gal-copy { padding: 8px 12px; margin-left: auto; flex: 0 0 auto; }
.gal-code-area { padding: 16px 20px; overflow-x: auto; background-color: var(--gal-code); border-top: 1px solid var(--gal-line); }
.gal-code { font-family: ""Cascadia Mono"", ""Consolas"", monospace; font-size: 13px; line-height: 20px; white-space: pre; }
.gal-action {
    display: flex; align-items: center; gap: 8px; padding: 6px 10px; border: 0; border-radius: 4px;
    background-color: transparent; color: var(--gal-text); cursor: pointer;
    transition: background-color 83ms cubic-bezier(0,0,0,1);
}
.gal-action:hover { background-color: var(--gal-hover); }
.gal-icon-button { width: 32px; height: 32px; justify-content: center; padding: 0; }
.gal-symbol { font-family: ""Segoe Fluent Icons"", ""Segoe MDL2 Assets""; font-size: 16px; line-height: 20px; text-align: center; flex-shrink: 0; }
.gal-picture { flex-shrink: 0; object-fit: contain; }
.gal-empty { display: flex; flex-direction: column; align-items: center; gap: 8px; padding: 36px 16px; }
.gal-empty .gal-symbol { font-size: 36px; line-height: 44px; color: var(--aw-accent); }

@media (max-width: 1000px) {
    .gal-page-padded { padding: 24px; }
    .gal-sections { padding-left: 24px; padding-right: 24px; }
}
@media (max-width: 720px) {
    .gal-hero { min-height: 244px; }
    .gal-hero-art { opacity: .55; }
    .gal-hero-copy { padding: 28px 16px 12px; }
    .gal-hero-title { font-size: 32px; line-height: 42px; }
    .gal-tiles { padding: 0 16px 8px; }
    .gal-sections { padding-left: 16px; padding-right: 16px; }
    .gal-filters { padding-left: 16px; padding-right: 16px; }
}
        /* API cheat sheet on the detail page. */
        .gal-api-grid { display: flex; flex-direction: row; flex-wrap: wrap; gap: 6px; margin-top: 4px; }
        .gal-api-row { display: flex; align-items: baseline; gap: 8px; padding: 4px 10px; border-radius: 4px; background-color: var(--gal-card); border: 1px solid var(--gal-line); }
        .gal-api-name { font-family: ""Cascadia Mono"", Consolas, monospace; font-size: 12px; color: var(--gal-text); }
        .gal-api-type { font-size: 11px; color: var(--gal-text-2); }
        .gal-code-inline { padding: 6px 10px; border-radius: 4px; background-color: var(--gal-card); border: 1px solid var(--gal-line); font-family: ""Cascadia Mono"", Consolas, monospace; font-size: 12px; }
        /* Native file browser (replaces the OS open dialog so the whole flow stays in the AwAUI tree). */
        .gal-fp { display: flex; flex-direction: column; gap: 8px; width: 100%; min-width: 0; }
        .gal-fp-path { display: flex; flex-direction: row; align-items: center; gap: 8px; }
        .gal-fp-path-text { flex: 1 1 auto; min-width: 0; font-size: 12px; color: var(--gal-text-2); white-space: nowrap; overflow: hidden; text-overflow: ellipsis; }
        .gal-fp-body { display: flex; flex-direction: row; gap: 8px; height: 300px; min-height: 0; }
        .gal-fp-places { display: flex; flex-direction: column; flex: 0 0 150px; gap: 2px; overflow-y: auto; }
        .gal-fp-place { display: flex; flex-direction: row; align-items: center; justify-content: flex-start; gap: 10px; height: 32px; padding: 0 8px; border: 0; border-radius: 4px; background: transparent; color: var(--gal-text); font-size: 13px; text-align: left; cursor: pointer; flex-shrink: 0; }
        .gal-fp-place:hover { background-color: var(--gal-hover); }
        .gal-fp-place-label { white-space: nowrap; overflow: hidden; text-overflow: ellipsis; }
        .gal-fp-items { display: flex; flex-direction: column; flex: 1 1 auto; min-width: 0; gap: 2px; overflow-y: auto; }
        .gal-fp-tiles { flex-direction: row; flex-wrap: wrap; align-content: flex-start; gap: 6px; }
        .gal-fp-item { display: flex; flex-direction: row; align-items: center; justify-content: flex-start; gap: 10px; height: 32px; padding: 0 10px; border: 1px solid transparent; border-radius: 4px; background: transparent; color: var(--gal-text); font-size: 13px; text-align: left; cursor: pointer; flex-shrink: 0; }
        .gal-fp-item:hover { background-color: var(--gal-hover); }
        .gal-fp-item-selected { background-color: var(--gal-selected); border-color: var(--aw-accent); }
        .gal-fp-tile { flex-direction: column; justify-content: center; flex: 0 0 92px; width: 92px; height: 84px; padding: 6px; gap: 6px; }
        .gal-fp-tile .gal-fp-name { text-align: center; white-space: normal; }
        .gal-fp-icon { font-family: ""Segoe Fluent Icons"", ""Segoe MDL2 Assets""; font-size: 16px; line-height: 18px; flex-shrink: 0; }
        .gal-fp-name { flex: 1 1 auto; min-width: 0; white-space: nowrap; overflow: hidden; text-overflow: ellipsis; }
        .gal-fp-footer { display: flex; flex-direction: row; align-items: center; gap: 10px; }
        .gal-fp-selected { flex: 1 1 auto; min-width: 0; font-size: 12px; color: var(--gal-text-2); white-space: nowrap; overflow: hidden; text-overflow: ellipsis; }
        .gal-fp-error { font-size: 12px; color: #c42b1c; }
        /* Expanding a category: nested rows fly down into place instead of appearing instantly. */
        .gal-nav-sub {
            animation: gal-nav-sub-in 220ms cubic-bezier(0.1, 0.9, 0.2, 1) both;
        }
        @keyframes gal-nav-sub-in {
            from { opacity: 0; transform: translateY(-14px); }
            to { opacity: 1; transform: translateY(0); }
        }
        /* The chevron follows the same motion so the row reads as one gesture. */
        .gal-chevron { transition: transform 220ms cubic-bezier(0.1, 0.9, 0.2, 1); }
        /* Keep the accessibility override after every normal-motion declaration. */
        @media (prefers-reduced-motion: reduce) {
            .gal-nav-sub, .gal-nav-pill-shape { animation: none; }
            .gal-nav, .gal-nav-pill, .gal-tile, .gal-card, .gal-pill,
            .gal-action, .gal-chevron, .gal-top-chevron, .gal-top-mark-move, .gal-rail, .gal-rail-overlay, .gal-rail-float { transition: none; }
        }
";
}