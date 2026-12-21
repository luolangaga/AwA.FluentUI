// Keep native devicePixelRatio by default. AwAUI uses the device-pixel content box and
// handles zoom, monitor moves and framebuffer limits itself; an unconditional cap
// discards those exact pixels. An explicit ?dpr=1 is still useful on a slow device.
const query = new URLSearchParams(location.search);
const cap = Number(query.get('dpr'));
if (Number.isFinite(cap) && cap >= 0.5 && cap <= 8) {
    const getNativeDpr = Object.getOwnPropertyDescriptor(window, 'devicePixelRatio')?.get;
    if (getNativeDpr) {
        Object.defineProperty(window, 'devicePixelRatio', {
            configurable: true,
            get: () => Math.min(getNativeDpr.call(window), cap)
        });
    }
}
window.__awauiDpr = window.devicePixelRatio;

const notice = document.querySelector('#boot-status');
const message = document.querySelector('#boot-message');
const retry = document.querySelector('#boot-retry');
window.__awaResetCanvas = () => {
    // A canvas that already acquired WebGL cannot acquire a 2D context.
    const old = document.getElementById('app');
    const fresh = old.cloneNode(false);
    fresh.removeAttribute('width');
    fresh.removeAttribute('height');
    old.replaceWith(fresh);
};

// Keep selected files on the browser side. The player consumes its Blob URL,
// so a large movie doesn't have to be copied into the WebAssembly heap.
window.__awaPickMedia = () => new Promise(resolve => {
    const input = document.createElement('input');
    input.type = 'file';
    input.accept = 'video/mp4,video/webm,video/ogg,audio/mpeg,audio/mp4,audio/ogg,audio/wav,.m4v,.m4a';
    input.hidden = true;
    document.body.append(input);
    input.addEventListener('cancel', () => { input.remove(); resolve(''); }, { once: true });
    input.addEventListener('change', () => {
        const file = input.files?.[0];
        input.remove();
        resolve(file ? JSON.stringify([file.name, URL.createObjectURL(file)]) : '');
    }, { once: true });
    try { input.click(); }
    catch { input.remove(); resolve(''); }
});
window.__awaReleaseMedia = url => URL.revokeObjectURL(url);

try {
    const { dotnet } = await import('./_framework/dotnet.js');
    const runtime = await dotnet.create();
    const config = runtime.getConfig();
    const code = await runtime.runMain(config.mainAssemblyName, []);
    if (code !== 0) throw new Error('Gallery runtime exited with code ' + code);
    notice.hidden = true;
    document.getElementById('app').removeAttribute('aria-busy');
} catch (error) {
    console.error('AwA browser boot failed', error);
    message.textContent = '页面没有加载成功。请重试；如果仍失败，请检查是否上传了完整的发布目录。';
    retry.hidden = false;
    retry.addEventListener('click', () => location.reload(), { once: true });
    document.getElementById('app').removeAttribute('aria-busy');
}
