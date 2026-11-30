# Catalog compatibility

The following layouts were checked against all 152 package versions available
from Unity's package registry on 2026-09-06 (0.0.8-preview through 4.0.1).
Package versions and binary catalog header versions are different numbers.

```
Format / package family                         Read       Write
ResourceLocationList, 0.0.8-0.0.22 previews       Yes        Existing locations
JSON, 3 integers per entry, 0.0.26-0.0.27         Yes        Yes
JSON, 4 integers per entry, 0.1-0.6 previews      Yes        Yes
JSON, 5 integers per entry, 0.7-0.8 previews      Yes        Yes
JSON, 7 integers with m_Keys, 1.1.3-1.16.7        Yes        Yes
JSON, 7 integers without m_Keys, 1.16.8-4.0.1     Yes        Yes
Binary v1, 28-byte header, 1.21.3-1.21.19         Yes        Yes
Binary v1, 32-byte header, 1.21.20-1.29.0         Yes        Yes
Binary v2, 28-byte header, 2.0.3-2.0.6            Yes        Yes
Binary v2, 32-byte header, 2.0.8-3.1.0            Yes        Yes
Binary v3, 32-byte header, 4.0.0-4.0.1            Yes        Yes
UnityFS bundle containing one catalog TextAsset  Yes        Yes
```

JSON field casing, entry layout, legacy object tags, old primary-key tables,
compact internal-ID prefixes and unknown top-level fields are preserved.
AssetBundleRequestOptions retains unknown JSON fields, field presence and
integer settings such as RedirectLimit=-1. Timeout, RedirectLimit and RetryCount
are now int properties, matching Unity's JSON representation.

Binary output preserves the header version and early/late header layout.
Addressables 1.28+ reverses dynamic-string parts without changing the v1 header
version. The reader detects the order from serialized type identities. If the
order is ambiguous, use FromBinaryData(bytes, reverseDynamicStrings: false)
for the original order or true for the later order. Newly constructed v1 catalogs
with no specified order use basic strings, which both implementations can read.
BinaryHasBuildResultHash and BinaryReverseDynamicStrings expose these settings.
Binary v3 supports simple assembly names and omitted core-library assembly names.
The ContentDirectoryAssetData and ProviderLoadRequestOptions binary layouts were
cross-checked against Addressables 4.2.0 and 5.0.0 and tested with synthetic
roundtrips. This does not imply full validation on Unity-generated player catalogs.
Existing binary key/data type identities are retained when saving.

ToBundle preserves JSON/binary payload format, TextAsset name and other assets.
The catalog need not be the first TextAsset or the first serialized file.
Input and output bundle paths/streams must be different. GetCatalogFileType
accepts UTF-8 BOM/JSON whitespace and leaves the seekable stream position intact.

Limits:
- ResourceLocationList supports editing existing locations and dependencies;
  its Resources view indexes stored address strings, GUIDs and labels. Replacing
  that index, adding new locations or converting it to binary is not supported.
- Unknown binary serialization adapters need their own schema/implementation.
  Unknown JSON objects retain their type identity and JSON payload.
- Future layouts, encrypted/custom catalogs and big-endian binary catalogs are
  not claimed to be supported. Unrecognized layout versions are rejected.
- Format conversion is not a migration between arbitrary package versions.
  Prefer saving back to the input format. Catalog .hash files, remote caches,
  signatures and deployed game files are not updated automatically.

Validation includes standalone official BinaryStorageBuffer reader/writer
cross-checks for all 60 packages containing binary catalogs (engine-native
facilities stubbed), JSON key-codec checks against 140 packages, synthetic JSON
layouts and UnityFS bundles, and full
semantic roundtrips/CRC edits of three real game catalogs. This is not a claim
that every package version was tested inside a Unity Editor or game player.

Official source packages: https://packages.unity.com/com.unity.addressables

## Library API

- `AddressablesCatalogFileParser.FromBundle(path)`
- `AddressablesCatalogFileParser.FromJsonString(json)`
- `AddressablesCatalogFileParser.FromBinaryData(bytes)`

Save with ToJsonString, ToBinaryData or ToBundle, respectively. Prefer writing
to a new file and validating it before replacing a deployed catalog.

The catalog's companion .hash file is a version marker used to choose between
the built-in, cached and remote catalogs. It is separate from a bundle entry's
hash (--hash) and CRC (--crc). When publishing a remote catalog update, deploy
the matching catalog and hash together. Changing a local catalog does not
replace a remote catalog that the application selects instead.

From there, you can access the `Resources` dictionary which contains a mapping from an object (usually a string or number) to a list of resource locations.
Dependencies are populated for both JSON and binary catalogs; JSON locations
also retain DependencyKey. Shared locations remain shared after binary loading.

In the `searchasset` example below, we can look up an asset string and find all of the bundles that are needed to load it. To do so, we find all keys that contain the substring we're searching for and that have resource locations with a `ProviderId` of `BundledAssetProvider`. After that, we can look up the `Dependency` id back into the `Resources` dictionary to find all of the necessary bundles. In this list, the first item is always the bundle that contains the asset, and all other bundles are dependencies needed by the first bundle.

This can be useful if you want to know what bundles you need to load in order to load an asset in a tool without having to load every bundle in the game.

This software is not sponsored by or affiliated with Unity Technologies or its affiliates. "Unity" is a registered trademark of Unity Technologies or its affiliates in the U.S. and elsewhere.
