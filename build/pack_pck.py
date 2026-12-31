"""Pack localization/settings assets into a Godot PCK (format v2, as used by StS2 v0.115.0)."""
import hashlib
import struct
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
MOD_ID = "SynchronizeRevert"
OUT = ROOT / "release" / f"{MOD_ID}.pck"


def aligned_path(raw: bytes) -> bytes:
    n = len(raw)
    pad = (4 - (n % 4)) % 4
    if pad == 0:
        pad = 4
    return raw + b"\x00" * pad


def main():
    files = {}
    for lang in ("eng", "zhs"):
        src = ROOT / "build" / "localization" / lang / "settings_ui.json"
        files[f"{MOD_ID}/localization/{lang}/settings_ui.json"] = src.read_bytes()
    mod_image = ROOT / "release" / "mod_image.png"
    if mod_image.exists():
        files[f"{MOD_ID}/mod_image.png"] = mod_image.read_bytes()

    entries = []
    dir_size = 4
    for path, data in sorted(files.items()):
        p = aligned_path(path.encode("utf-8"))
        dir_size += 4 + len(p) + 8 + 8 + 16 + 4
        entries.append((p, data, hashlib.md5(data).digest()))

    header_size = 96
    file_base = (header_size + dir_size + 31) // 32 * 32

    out = bytearray()
    # Godot 4.5.1 PCK v2 header (matches game's existing mod PCKs)
    out += struct.pack("<IIIIIIQ", 0x43504447, 2, 4, 5, 1, 0, file_base)
    out += b"\x00" * 64  # reserved
    assert len(out) == header_size
    out += struct.pack("<I", len(entries))

    offset = 0
    for p, data, md5 in entries:
        out += struct.pack("<I", len(p)) + p
        out += struct.pack("<QQ", offset, len(data)) + md5 + struct.pack("<I", 0)
        offset += (len(data) + 31) // 32 * 32

    assert len(out) <= file_base
    out += b"\x00" * (file_base - len(out))
    offset = 0
    for _, data, _ in entries:
        out += data
        pad = (len(data) + 31) // 32 * 32 - len(data)
        out += b"\x00" * pad
        offset += len(data) + pad

    OUT.parent.mkdir(parents=True, exist_ok=True)
    OUT.write_bytes(out)
    print(f"Wrote {OUT} ({len(out)} bytes, {len(entries)} files, file_base={file_base})")


if __name__ == "__main__":
    main()
