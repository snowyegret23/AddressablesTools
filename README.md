**English** | [한국어](README_ko.md)

# AddressablesTools

Read and edit Unity Addressables catalogs without Unity. Supports standalone JSON, binary catalogs (v1–v3), and UnityFS bundles containing a catalog TextAsset.

## Download

Get a [release](https://github.com/snowyegret23/AddressablesTools/releases) for Windows x64 or Linux x64. Self-contained builds do not require .NET; framework-dependent builds require the .NET 8 runtime.

## Usage

Use `Example.exe` on Windows or `./Example` on Linux. The input may be a JSON, binary, or bundled catalog.

```powershell
.\Example.exe searchasset catalog.json
.\Example.exe patchbundle catalog.json example.bundle --output catalog.patched.json --crc 123456789
.\Example.exe patchcrc catalog.json
```

- `searchasset`: find entries by asset key and show their bundle dependencies.
- `patchbundle <catalog> <bundle-name-or-internal-id>`: write a new catalog with one bundle entry updated. The second argument selects an entry; the bundle itself is not opened or changed. If the catalog is inside `catalog.bundle`, pass that as the first argument and use a `.bundle` output. Specify one or more of `--crc` (Unity AssetBundle CRC), `--hash` (32 hex digits), and `--size` (bytes).
- `patchcrc`: set all bundle CRCs to zero. Replaces the input and saves the original as `catalog.json.old`. An existing `.old` backup is overwritten.

`--hash` updates a bundle entry, not the catalog's companion `.hash` file. The tool does not update companion hashes or caches.

See [catalog compatibility](docs/catalog-compatibility.md) for supported layouts, limits, and the library API.

## Disclaimer

This project is not sponsored by or affiliated with Unity Technologies or its affiliates. Unity is a trademark or registered trademark of Unity Technologies or its affiliates in the U.S. and elsewhere.

The software is provided as is, without warranty. To the extent permitted by applicable law, you use it at your own risk and are responsible for how you use it and the resulting outcomes.
