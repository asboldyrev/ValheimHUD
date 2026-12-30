from pathlib import Path
import json
import struct
import zlib
import zipfile

root = Path(__file__).parent
manifest = json.loads((root / "manifest.json").read_text())
assert manifest["name"] == "ValheimHUD"
version = manifest["version_number"]
dll = root / "src/bin/Release/net462/ValheimHUD.dll"
assert dll.read_bytes().startswith(b"MZ")

def chunk(kind, data):
    return struct.pack(">I", len(data)) + kind + data + struct.pack(">I", zlib.crc32(kind + data) & 0xffffffff)

# Original procedural package art; no copied game or other-mod assets.
rows = bytearray()
for y in range(256):
    rows.append(0)
    for x in range(256):
        c = (23, 22, 17)
        if 14 <= x < 242 and 14 <= y < 242:
            c = (42, 37, 30)
            if min(x-14, 241-x, y-14, 241-y) < 3:
                c = (153, 126, 84)
        for iy in range(2):
            for ix in range(3):
                dx, dy = x-(35+ix*63), y-(62+iy*74)
                if 0 <= dx < 57 and 0 <= dy < 58:
                    if dy < 6:
                        c = (100, 160, 83) if dx < 50-ix*7 else (56, 49, 39)
                    elif dy < 9:
                        c = (94, 162, 200) if dx < 37 else (56, 49, 39)
                    elif min(dx, 56-dx, dy-9, 57-dy) < 2:
                        c = (160, 132, 87)
                    else:
                        c = (60, 53, 42)
                        if (dx-28)**2 + (dy-29)**2 < 15**2 or (19<dx<37 and 35<dy<44):
                            c = (206, 186, 142)
                        if iy == 0 and ((dx-23)**2+(dy-29)**2<3**2 or (dx-33)**2+(dy-29)**2<3**2):
                            c = (60, 53, 42)
        rows.extend(c)
icon = b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB",256,256,8,2,0,0,0)) + chunk(b"IDAT",zlib.compress(rows,9)) + chunk(b"IEND",b"")
dist = root / "dist"
dist.mkdir(exist_ok=True)
out = dist / ("asboldyrev-ValheimHUD-" + version + ".zip")
names = ("manifest.json","README.md","LICENSE","CHANGELOG.md","THIRD_PARTY_NOTICES.md")
with zipfile.ZipFile(out,"w",zipfile.ZIP_DEFLATED) as z:
    for name in names:
        z.write(root/name,name)
    z.writestr("icon.png",icon)
    z.write(dll,"plugins/ValheimHUD.dll")
with zipfile.ZipFile(out) as z:
    assert z.testzip() is None
    assert set(z.namelist()) == set(names) | {"icon.png","plugins/ValheimHUD.dll"}
    assert z.read("plugins/ValheimHUD.dll") == dll.read_bytes()
print(out)
