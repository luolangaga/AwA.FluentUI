"""Package an already published, self-contained Gallery for Linux or macOS."""
import argparse
import plistlib
import stat
import struct
import tarfile
import zipfile
from pathlib import Path

APP = 'AwA.FluentUI.Gallery.Desktop'
RIDS = {'linux-x64': 62, 'linux-arm64': 183, 'osx-x64': 0x01000007, 'osx-arm64': 0x0100000c}


def check_apphost(path, rid):
    data = path.read_bytes()
    if rid.startswith('linux'):
        ok = data[:6] == b'\x7fELF\x02\x01' and struct.unpack_from('<H', data, 18)[0] == RIDS[rid]
    else:
        ok = struct.unpack_from('<II', data) == (0xfeedfacf, RIDS[rid])
    if not ok:
        raise ValueError(f'Not a native {rid} apphost: {path}')


def zip_entry(name, data, mode):
    entry = zipfile.ZipInfo(name)
    entry.create_system = 3
    entry.external_attr = (stat.S_IFREG | mode) << 16
    return entry, data


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('rid', choices=RIDS)
    parser.add_argument('publish_dir', type=Path)
    parser.add_argument('destination', type=Path)
    args = parser.parse_args()
    source = args.publish_dir.resolve(strict=True)
    rid = args.rid
    mac = rid.startswith('osx')
    backend = 'AwAUI.MacOS.dll' if mac else 'AwAUI.X11.dll'
    runtime = 'libcoreclr.dylib' if mac else 'libcoreclr.so'
    for name in (backend, runtime, f'{APP}.deps.json', 'Shell/Assets/AppIcon-192.png'):
        if not (source / name).is_file():
            raise FileNotFoundError(f'Self-contained {rid} publish missing: {name}')
    check_apphost(source / APP, rid)
    files = [p for p in sorted(source.rglob('*')) if p.is_file() and p.suffix != '.pdb']
    args.destination.mkdir(parents=True, exist_ok=True)
    out = args.destination / f'AwA.FluentUI.Gallery-AwAUI-0.3.0-{rid}{".zip" if mac else ".tar.gz"}'
    if out.exists():
        raise FileExistsError(out)
    if mac:
        bundle = 'AwA.FluentUI Gallery.app/Contents'
        info = plistlib.dumps(dict(CFBundleExecutable=APP, CFBundleIdentifier='com.luolan.awafluentui.gallery',
                                   CFBundleInfoDictionaryVersion='6.0', CFBundleName='AwA.FluentUI Gallery',
                                   CFBundleDisplayName='AwA.FluentUI Gallery', CFBundlePackageType='APPL',
                                   CFBundleVersion='1', CFBundleShortVersionString='0.1.0',
                                   NSHighResolutionCapable=True,
                                   NSCameraUsageDescription='用于 Gallery 的摄像头预览示例。'))
        with zipfile.ZipFile(out, 'x', compression=zipfile.ZIP_DEFLATED, compresslevel=5) as z:
            z.writestr(*zip_entry(bundle + '/Info.plist', info, 0o644), compress_type=zipfile.ZIP_DEFLATED)
            for p in files:
                rel = p.relative_to(source).as_posix()
                mode = 0o755 if rel == APP else 0o644
                z.writestr(*zip_entry(bundle + '/MacOS/' + rel, p.read_bytes(), mode),
                           compress_type=zipfile.ZIP_DEFLATED)
        with zipfile.ZipFile(out) as z:
            assert z.testzip() is None
            assert z.getinfo(bundle + '/MacOS/' + APP).external_attr >> 16 & stat.S_IXUSR
            assert plistlib.loads(z.read(bundle + '/Info.plist'))['CFBundleExecutable'] == APP
    else:
        prefix = 'AwA.FluentUI.Gallery'
        with tarfile.open(out, 'w:gz', compresslevel=5) as tar:
            for p in files:
                rel = p.relative_to(source).as_posix()
                entry = tar.gettarinfo(str(p), arcname=f'{prefix}/{rel}')
                entry.uid = entry.gid = 0
                entry.uname = entry.gname = ''
                entry.mode = 0o755 if rel == APP else 0o644
                with p.open('rb') as f:
                    tar.addfile(entry, f)
        with tarfile.open(out, 'r:gz') as tar:
            assert tar.getmember(f'{prefix}/{APP}').mode == 0o755
            assert len(tar.getmembers()) == len(files)
    print(f'{out.resolve()} | {out.stat().st_size:,} bytes | {len(files)} publish files')


if __name__ == '__main__':
    main()

