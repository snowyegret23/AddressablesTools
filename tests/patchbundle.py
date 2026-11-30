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


if __name__ == "__main__":
    main(sys.argv[1:])
