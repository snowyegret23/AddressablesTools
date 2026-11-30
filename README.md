[한국어](README_ko.md) | **English**

# AddressablesTools

Read and edit Unity Addressables catalogs without Unity. Supports standalone JSON, binary catalogs (v1–v3), and UnityFS bundles containing a catalog TextAsset.

## Download

Get a [release](https://github.com/snowyegret23/AddressablesTools/releases) for Windows x64 or Linux x64. Self-contained builds do not require .NET; framework-dependent builds require the .NET 8 runtime.

## Usage

Use `Example.exe` on Windows or `./Example` on Linux. The input may be a JSON, binary, or bundled catalog.

```powershell
.\Example.exe searchasset catalog.json
.\Example.exe patchbundle catalog.json example.bundle --output catalog.patched.json --crc 123456789
```

- `searchasset`: find entries by asset key and show their bundle dependencies.
- `patchbundle`: update a single bundle entry in a new catalog. Use the exact bundle name or internal ID. Specify one or more of `--crc` (Unity AssetBundle CRC), `--hash` (32 hex digits), and `--size` (bytes).
- `patchcrc`: set all bundle CRCs to zero. Replaces the input and saves the original as `.old`.

`--hash` updates a bundle entry, not the catalog's companion `.hash` file. The tool does not update companion hashes or caches.

See [catalog compatibility](docs/catalog-compatibility.md) for supported layouts, limits, and the library API.
