import pathlib,plistlib,stat,struct,sys,tarfile,zipfile
rid,src,dst=sys.argv[1:]
src=pathlib.Path(src)
dst=pathlib.Path(dst)
dst.mkdir(exist_ok=True)
app="AwA.FluentUI.Gallery.Desktop"
exe=app+(".exe" if rid=="win-x64" else "")
b=(src/exe).read_bytes()
if rid=="win-x64":
 p=int.from_bytes(b[60:64],"little")
 assert b[:2]==b"MZ" and b[p:p+6]==b"PE\0\0\x64\x86"
 assert struct.unpack_from("<H",b,p+24)[0]==0x20b
 assert struct.unpack_from("<II",b,p+24+112+14*8)==(0,0)
elif rid.startswith("linux-"):
 assert b[:6]==b"\x7fELF\x02\x01"
 assert struct.unpack_from("<H",b,18)[0]==(62 if rid.endswith("x64") else 183)
else:
 assert struct.unpack_from("<II",b)==(0xfeedfacf,0x1000007 if rid.endswith("x64") else 0x100000c)
for f in src.iterdir():
 assert f.name not in {app+".dll","coreclr.dll","libcoreclr.so","libcoreclr.dylib","clrjit.dll","libclrjit.so","libclrjit.dylib"},f.name
assert (src/"Shell/Assets/AppIcon-192.png").is_file()
files=[p for p in sorted(src.rglob("*")) if p.is_file() and p.suffix not in {".pdb",".dbg"} and not any(f.endswith(".dSYM") for f in p.parts)]
base="AwA.FluentUI.Gallery-AwAUI-0.3.0-NativeAOT-"+rid
if rid.startswith("linux-"):
 out=dst/(base+".tar.gz")
 with tarfile.open(out,"w:gz",compresslevel=5) as t:
  for f in files:
   rel=f.relative_to(src).as_posix()
   e=t.gettarinfo(str(f),"AwA.FluentUI.Gallery/"+rel); e.uid=e.gid=0; e.uname=e.gname=""; e.mode=0o755 if rel==exe else 0o644
   with f.open("rb") as s:t.addfile(e,s)
 with tarfile.open(out,"r:gz") as t: assert t.getmember("AwA.FluentUI.Gallery/"+exe).mode & stat.S_IXUSR
else:
 out=dst/(base+".zip")
 prefix="AwA.FluentUI Gallery.app/Contents/" if rid.startswith("osx") else ""
 sub=prefix+"MacOS/" if prefix else ""
 with zipfile.ZipFile(out,"x",zipfile.ZIP_DEFLATED,compresslevel=5) as z:
  for f in files:
   rel=f.relative_to(src).as_posix()
   e=zipfile.ZipInfo(sub+rel); e.create_system=3; e.external_attr=(stat.S_IFREG | (0o755 if rel==exe else 0o644))<<16
   z.writestr(e,f.read_bytes(),compress_type=zipfile.ZIP_DEFLATED)
  if prefix:
   z.writestr(prefix+"Info.plist",plistlib.dumps(dict(CFBundleExecutable=exe,CFBundleIdentifier="com.luolan.awafluentui.gallery",CFBundleName="AwA.FluentUI Gallery",CFBundlePackageType="APPL",CFBundleVersion="1",CFBundleShortVersionString="0.1.0",NSHighResolutionCapable=True,NSCameraUsageDescription="Camera preview demo.")))
 with zipfile.ZipFile(out) as z:
  assert z.testzip() is None
  assert z.getinfo(sub+exe).external_attr>>16 & stat.S_IXUSR
print(f"Verified {rid} NativeAOT: {out.name} ({out.stat().st_size:,} bytes)")
