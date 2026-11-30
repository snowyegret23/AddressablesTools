"""Exercise targeted metadata edits on an independently encoded legacy catalog."""
import base64
import json
from pathlib import Path
import struct
import subprocess
import sys
import tempfile

EXTRA_TYPE = b"UnityEngine.ResourceManagement.ResourceProviders.AssetBundleRequestOptions"
ASSEMBLY = b"Unity.ResourceManager, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null"


def ints(*values):
    return struct.pack("<" + "i" * len(values), *values)


def encode(obj):
    body = json.dumps(obj, separators=(",", ":")).encode("utf-16-le")
    return bytes((7, len(ASSEMBLY))) + ASSEMBLY + bytes((len(EXTRA_TYPE),)) + EXTRA_TYPE + ints(len(body)) + body


def decode_at(data, start):
    p = start + 1
    p += 1 + data[p]
    p += 1 + data[p]
    size = struct.unpack_from("<i", data, p)[0]
    end = p + 4 + size
    return json.loads(data[p + 4:end].decode("utf-16-le")), end


def base(value):
    return base64.b64encode(value).decode("ascii")


def align(data, boundary=4):
    return data + bytes(-len(data) % boundary)


def unityfs(json_payload, compressed=False):
    """One UnityFS block with a sidecar and a two-TextAsset file."""
    def text_asset(name, body):
        return align(align(ints(len(name)) + name) + ints(len(body)) + body)

    other = text_asset(b"readme", b"{\"irrelevant\":true}")
    catalog = text_asset(b"catalog", json_payload)
    types = struct.pack("<i?H", 49, False, 0xffff) + bytes(16)
    metadata = b"2020.3.0f1\0" + struct.pack("<i?i", 19, False, 1) + types + ints(2)
    metadata = align(metadata) + struct.pack("<qIIi", 1, 0, len(other), 0)
    metadata += struct.pack("<qIIi", 2, len(other), len(catalog), 0) + ints(0, 0) + b"\0"
    offset = len(align(bytes(20) + metadata, 16))
    assets = align(struct.pack(">IIII", len(metadata), offset + len(other) + len(catalog), 17, offset)
                   + bytes(4) + metadata, 16) + other + catalog
    sidecar = b"keep this bundle member unchanged"
    data = sidecar + assets
    if compressed:
        # A valid LZ4 terminal sequence containing only literals.
        extra = len(data) - 15
        block = b"\xf0" + b"\xff" * (extra // 255) + bytes((extra % 255,)) + data
    else:
        block = data
    info = bytes(16) + struct.pack(">IIIHI", 1, len(data), len(block), 2 if compressed else 0, 2)
    info += struct.pack(">QQI", 0, len(sidecar), 0) + b"sidecar.resource\0"
    info += struct.pack(">QQI", len(sidecar), len(assets), 4) + b"catalog.assets\0"
    prefix = b"UnityFS\0" + struct.pack(">I", 6) + b"5.x.x\x002020.3.0f1\0"
    header = prefix + struct.pack(">QIII", len(prefix) + 20 + len(info) + len(block), len(info), len(info), 0x40)
    return header + info + block, (sidecar, other)


def main(cli):
    first = {"m_BundleName": "a.bundle", "m_Crc": 123456789, "m_BundleSize": 8,
             "m_RedirectLimit": -1, "future": {"arbitrary": [1, 2, 3]}}
    second = {"m_BundleName": "b.bundle", "m_Crc": 200, "m_BundleSize": 10,
              "m_RedirectLimit": -1, "future": False}
    a, b = encode(first), encode(second)
    name_a, name_b = b"a.bundle", b"b.bundle"
    key_a = b"\0" + ints(len(name_a)) + name_a
    key_b = b"\0" + ints(len(name_b)) + name_b
    table = ints(2, 0, 0, -1, 0, 0, 0, 0, 1, 0, -1, 0, len(a), 1, 0)
    source = {
        "m_LocatorId": "test",
        "m_ProviderIds": ["UnityEngine.ResourceManagement.ResourceProviders.AssetBundleProvider"],
        "m_InternalIds": ["test/a.bundle", "test/b.bundle"],
        "m_KeyDataString": base(ints(2) + key_a + key_b),
        "m_BucketDataString": base(ints(2, 4, 1, 0, 4 + len(key_a), 1, 1)),
        "m_EntryDataString": base(table),
        "m_ExtraDataString": base(a + b),
        "m_Keys": ["a.bundle", "b.bundle", "legacy-unused", "legacy-unused"],
        "m_resourceTypes": [{"m_AssemblyName": "Unity.ResourceManager", "m_ClassName": "Test.Type"}],
        "unknownTopLevel": {"data": "preserve"}
    }
    with tempfile.TemporaryDirectory() as temp:
        path = Path(temp) / "catalog.source.json"
        output = Path(temp) / "catalog.edited.json"
        path.write_text(json.dumps(source), encoding="utf-8")
        before = path.read_bytes()
        cmd = [*cli, "patchbundle", str(path), "test/a.bundle", "--output", str(output),
               "--crc", "0x01", "--hash", "AB" * 16, "--size", "1111111111"]
        subprocess.run(cmd, check=True)
        assert path.read_bytes() == before
        saved = json.loads(output.read_text(encoding="utf-8"))
        assert {x for x in source if source[x] != saved[x]} == {"m_ExtraDataString", "m_EntryDataString"}
        entry = bytearray(base64.b64decode(saved["m_EntryDataString"]))
        b_offset = struct.unpack_from("<i", entry, 4 + (7 + 4) * 4)[0]
        obj, end = decode_at(base64.b64decode(saved["m_ExtraDataString"]), 0)
        assert obj == dict(first, m_Crc=1, m_Hash="ab" * 16, m_BundleSize=1111111111)
        assert end == b_offset and b_offset != len(a)
        assert base64.b64decode(saved["m_ExtraDataString"])[end:] == b
        struct.pack_into("<i", entry, 4 + (7 + 4) * 4, len(a))
        assert entry == table
        assert subprocess.run(cmd, capture_output=True).returncode != 0
        bad_out = Path(temp) / "missing.json"
        assert subprocess.run([*cli, "patchbundle", str(path), "missing", "--output",
                               str(bad_out), "--crc", "0"], capture_output=True).returncode != 0
        assert not bad_out.exists()
        print("Targeted legacy JSON metadata regression passed.")

        for compression in ("none", "lz4"):
            bundle = Path(temp) / f"catalog.{compression}.bundle"
            patched_bundle = Path(temp) / f"catalog.{compression}.modified.bundle"
            fixture, untouched = unityfs(before, compressed=compression == "lz4")
            bundle.write_bytes(fixture)
            subprocess.run([*cli, "patchbundle", str(bundle), "test/a.bundle", "--output", str(patched_bundle),
                            "--crc", "0x01", "--hash", "AB" * 16, "--size", "1111111111"], check=True)
            assert bundle.read_bytes() == fixture
            patched = patched_bundle.read_bytes()
            assert all(member in patched for member in untouched)
            # Inspect the actual payload, including the unused keys and untouched second record.
            name = ints(7) + b"catalog\0"
            payload_offset = patched.index(name) + len(name)
            length = struct.unpack_from("<i", patched, payload_offset)[0]
            assert json.loads(patched[payload_offset + 4:payload_offset + 4 + length]) == saved
        print("Targeted UnityFS-wrapped JSON metadata regression passed.")


if __name__ == "__main__":
    main(sys.argv[1:])
