// Boots the .NET WebAssembly runtime without dotnet.run(): Main only initializes the host,
// then the browser's requestAnimationFrame and input events drive the AwAUI UI.
//
// Rendering cost scales with device pixels. The docs canvas is full-window, so on a HiDPI display a
// 1.5x ratio means 2.25x the raster work per frame and scrolling becomes unusable in the interpreter.
// Cap the ratio (override with ?dpr=1.5) before the runtime reads window.devicePixelRatio.
const requested = Number(new URLSearchParams(location.search).get('dpr') ?? '1');
const cap = Number.isFinite(requested) && requested > 0 ? Math.min(requested, 2) : 1;
const native = window.devicePixelRatio || 1;
if (native > cap) {
    Object.defineProperty(window, 'devicePixelRatio', { configurable: true, get: () => cap });
}
window.__awauiDpr = Math.min(native, cap);

import('./_framework/dotnet.js').then(async ({ dotnet }) => {
    const runtime = await dotnet.create();
    const config = runtime.getConfig();
    await runtime.runMain(config.mainAssemblyName, []);
});
