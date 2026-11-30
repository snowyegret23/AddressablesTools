**English** | [한국어](README_ko.md)

# AddressablesTools

Read and edit Unity Addressables catalogs without Unity. Supports standalone JSON, binary catalogs (v1–v3), and UnityFS bundles containing a catalog TextAsset.

## Download

Get a [release](https://github.com/snowyegret23/AddressablesTools/releases) for Windows x64 or Linux x64. Self-contained builds do not require .NET; framework-dependent builds require the .NET 8 runtime.

## Usage

The examples use PowerShell. On Linux, replace `.\Example.exe` with `./Example`.

### Find the bundles an asset needs

```powershell
.\Example.exe searchasset catalog.json
```

Enter part of an asset key at the prompt. The tool lists matching entries and their bundle dependencies.

### Update one bundle's entry after editing the bundle

```powershell
.\Example.exe patchbundle catalog.json my-fonts.bundle --output catalog.patched.json --crc 123456789
```

This reads `catalog.json`, finds the entry named `my-fonts.bundle`, and writes the updated catalog to `catalog.patched.json`. It does not change the source catalog or open `my-fonts.bundle`.

Replace the example CRC with your bundle's Unity AssetBundle CRC. Use `--crc 0` to disable the CRC check for that entry. You can also set `--hash` (32 hex digits) or `--size` (bytes).

### Disable CRC checks for all bundles

```text
.\Example.exe patchcrc <catalog.json|catalog.bin|catalog.bundle>
```

Pass one catalog path, without the angle brackets or pipes. For `.bundle`, use a UnityFS bundle containing a catalog. The command replaces the input and saves the original as `<input>.old`, overwriting any existing backup at that path.

### Binary and bundled catalogs

Use your actual catalog as the first argument. For binary or bundled input, keep the same format in the output:

```powershell
.\Example.exe patchbundle catalog.bin my-fonts.bundle --output catalog.patched.bin --crc 0
.\Example.exe patchbundle catalog.bundle my-fonts.bundle --output catalog.patched.bundle --crc 0
```

`catalog.bundle` contains the catalog. `my-fonts.bundle` is only the name of the entry to update. The tool does not update a catalog's companion `.hash` file or cache.

See [catalog compatibility](docs/catalog-compatibility.md) for supported layouts, limits, and the library API.

## Disclaimer

This project is not sponsored by or affiliated with Unity Technologies or its affiliates. Unity is a trademark or registered trademark of Unity Technologies or its affiliates in the U.S. and elsewhere.

The software is provided as is, without warranty. To the extent permitted by applicable law, you use it at your own risk and are responsible for how you use it and the resulting outcomes.
