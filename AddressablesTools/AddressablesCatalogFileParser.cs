using AddressablesTools.Binary;
using AddressablesTools.Catalog;
using AddressablesTools.Classes;
using AddressablesTools.JSON;
using AssetsTools.NET;
using AssetsTools.NET.Extra;
using System;
using System.Buffers.Binary;
using System.IO;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Linq;

namespace AddressablesTools
{
    public static class AddressablesCatalogFileParser
    {
        internal static ContentCatalogDataJson CCDJsonFromString(string data)
        {
            return JsonSerializer.Deserialize<ContentCatalogDataJson>(data.TrimStart('\uFEFF'), new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        }

        public static ContentCatalogData FromBinaryData(byte[] data)
        {
            return FromBinaryData(data, null);
        }

        public static ContentCatalogData FromBinaryData(byte[] data, bool? reverseDynamicStrings)
        {
            using MemoryStream ms = new MemoryStream(data);
            using CatalogBinaryReader reader = new CatalogBinaryReader(ms);

            ContentCatalogData catalogData = new ContentCatalogData { BinaryReverseDynamicStrings = reverseDynamicStrings };
            catalogData.Read(reader);

            return catalogData;
        }

        public static ContentCatalogData FromJsonString(string data)
        {
            JsonObject source = JsonNode.Parse(data.TrimStart('\uFEFF')).AsObject();
            if (source["locations"] is JsonArray)
            {
                ContentCatalogData legacyCatalog = new ContentCatalogData();
                legacyCatalog.ReadLegacyJson(source);
                return legacyCatalog;
            }
            ContentCatalogDataJson ccdJson = CCDJsonFromString(data);

            ContentCatalogData catalogData = new ContentCatalogData();
            catalogData.Read(ccdJson);
            catalogData.JsonTemplate = source;

            return catalogData;
        }

        public static CatalogFileType GetCatalogFileType(Stream stream)
        {
            if (!stream.CanSeek)
                throw new ArgumentException("Catalog detection requires a seekable stream.", nameof(stream));
            long start = stream.Position;
            try
            {
                Span<byte> data = stackalloc byte[4];
                int count = stream.ReadAtLeast(data, 4, false);
                if (count == 4)
                {
                    int magic = BinaryPrimitives.ReadInt32LittleEndian(data);
                    if (magic == 0x0de38942 || magic == 0x4289e30d)
                        return CatalogFileType.Binary;
                }
                stream.Position = start;
                if (count >= 3 && data[0] == 0xEF && data[1] == 0xBB && data[2] == 0xBF)
                    stream.Position += 3;
                while (true)
                {
                    int v = stream.ReadByte();
                    if (v == '\t' || v == ' ' || v == '\r' || v == '\n')
                        continue;
                    return v == '{' ? CatalogFileType.Json : CatalogFileType.None;
                }
            }
            finally
            {
                stream.Position = start;
            }
        }

        internal static byte[] GetBundleTextAssetData(AssetsManager manager, BundleFileInstance bundleInst)
        {
            return FindBundleCatalog(manager, bundleInst).Data;
        }

        private static (AssetsFile File, AssetFileInfo Info, int FileIndex, string Name, byte[] Data) FindBundleCatalog(AssetsManager manager, BundleFileInstance bundleInst)
        {
            (AssetsFile File, AssetFileInfo Info, int FileIndex, string Name, byte[] Data) result = default;
            var directories = bundleInst.file.BlockAndDirInfo.DirectoryInfos;
            for (int i = 0; i < directories.Count; i++)
            {
                if (!directories[i].IsSerialized)
                    continue;
                AssetsFile file = manager.LoadAssetsFileFromBundle(bundleInst, i).file;
                foreach (AssetFileInfo info in file.GetAssetsOfType(AssetClassID.TextAsset))
                {
                    AssetsFileReader reader = file.Reader;
                    reader.Position = info.GetAbsoluteByteOffset(file);
                    string name = reader.ReadCountStringInt32();
                    reader.Align();
                    int size = reader.ReadInt32();
                    long end = info.GetAbsoluteByteOffset(file) + info.ByteSize;
                    if (size < 0 || size > end - reader.Position)
                        throw new InvalidDataException("Invalid TextAsset data length.");
                    byte[] bytes = reader.ReadBytes(size);
                    using MemoryStream data = new MemoryStream(bytes);
                    CatalogFileType type = GetCatalogFileType(data);
                    if (type == CatalogFileType.None)
                        continue;
                    if (type == CatalogFileType.Json)
                    {
                        try
                        {
                            using JsonDocument json = JsonDocument.Parse(Encoding.UTF8.GetString(bytes).TrimStart('\uFEFF'));
                            if (!json.RootElement.EnumerateObject().Any(property => string.Equals(property.Name, "m_BucketDataString", StringComparison.OrdinalIgnoreCase) || property.Name == "locations"))
                                continue;
                        }
                        catch (JsonException) { continue; }
                    }
                    if (result.Info != null)
                        throw new InvalidDataException("Bundle contains multiple catalogs; select a catalog before writing.");
                    result = (file, info, i, name, bytes);
                }
            }
            if (result.Info == null)
                throw new InvalidDataException("Bundle does not contain an Addressables catalog TextAsset.");
            return result;
        }

        internal static ContentCatalogData FromBundle(AssetsManager manager, BundleFileInstance bundleInst)
        {
            byte[] data = GetBundleTextAssetData(manager, bundleInst);
            if (data.Length < 4)
            {
                throw new InvalidDataException("Catalog data too small");
            }

            int possibleMagic;
            possibleMagic = BinaryPrimitives.ReadInt32LittleEndian(data);
            if (possibleMagic == 0x0de38942)
            {
                return FromBinaryData(data);
            }
            else if (possibleMagic == 0x4289e30d)
            {
                // different hash code on big endian maybe?
                throw new NotSupportedException("Big endian catalogs are not supported");
            }
            else
            {
                return FromJsonString(Encoding.UTF8.GetString(data));
            }
        }

        public static ContentCatalogData FromBundle(Stream stream)
        {
            AssetsManager manager = new AssetsManager();
            // name doesn't matter since we don't have dependencies
            try
            {
                BundleFileInstance bundleInst = manager.LoadBundleFile(stream, "catalog.bundle");
                return FromBundle(manager, bundleInst);
            }
            finally { manager.UnloadAll(); }
        }

        public static ContentCatalogData FromBundle(string path)
        {
            AssetsManager manager = new AssetsManager();
            try
            {
                BundleFileInstance bundleInst = manager.LoadBundleFile(path);
                return FromBundle(manager, bundleInst);
            }
            finally { manager.UnloadAll(); }
        }

        public static byte[] ToBinaryData(ContentCatalogData ccd)
        {
            if (ccd.JsonEntrySize == 0)
                throw new NotSupportedException("Legacy ResourceLocationList must be saved as JSON.");
            using MemoryStream ms = new MemoryStream();
            using CatalogBinaryWriter writer = new CatalogBinaryWriter(ms);

            var assemblies = SerializedTypeAsmContainer.ForNet40();
            if (ccd.Version >= 3)
            {
                assemblies.StandardLibAsm = null;
                assemblies.Hash128Asm = "UnityEngine.CoreModule";
                assemblies.AbroAsm = "Unity.ResourceManager";
            }
            ccd.Write(writer, assemblies);

            return ms.ToArray();
        }

        public static string ToJsonString(ContentCatalogData ccd)
        {
            if (ccd.JsonEntrySize == 0)
                return ccd.WriteLegacyJson().ToJsonString(new JsonSerializerOptions { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping });
            ContentCatalogDataJson ccdJson = new ContentCatalogDataJson();

            ccd.Write(ccdJson);

            JsonSerializerOptions options = new JsonSerializerOptions()
            {
                Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
            };
            if (ccd.JsonTemplate == null)
                return JsonSerializer.Serialize(ccdJson, options);

            JsonObject result = ccd.JsonTemplate.DeepClone().AsObject();
            JsonObject updated = JsonSerializer.SerializeToNode(ccdJson, options).AsObject();
            string[] knownNames = typeof(ContentCatalogDataJson).GetProperties().Select(property => property.Name).ToArray();
            foreach (string name in result.Select(pair => pair.Key).ToArray())
            {
                string match = knownNames.FirstOrDefault(key => string.Equals(key, name, StringComparison.OrdinalIgnoreCase));
                if (match != null)
                    result[name] = updated[match]?.DeepClone();
            }
            return result.ToJsonString(options);
        }

        /// <summary>Writes a single changed bundle's metadata without rebuilding the compact JSON catalog tables.</summary>
        public static string ToJsonStringWithBundleOptions(ContentCatalogData catalog, ResourceLocation location)
        {
            if (catalog.JsonTemplate == null || catalog.JsonEntrySize < 4 ||
                location.JsonExtraDataOffset < 0 ||
                location.Data is not WrappedSerializedObject { Object: AssetBundleRequestOptions options })
                throw new NotSupportedException("This location does not have editable metadata in a compact JSON catalog.");

            if (!catalog.Resources.Values.Any(locations => locations.Any(candidate => ReferenceEquals(candidate, location))))
                throw new ArgumentException("The location is not indexed by this catalog.", nameof(location));

            JsonObject result = catalog.JsonTemplate.DeepClone().AsObject();
            string entriesName = result.Select(pair => pair.Key).Single(name =>
                string.Equals(name, "m_EntryDataString", StringComparison.OrdinalIgnoreCase));
            string extraName = result.Select(pair => pair.Key).Single(name =>
                string.Equals(name, "m_ExtraDataString", StringComparison.OrdinalIgnoreCase));
            byte[] entries = Convert.FromBase64String((string)result[entriesName]);
            byte[] extra = Convert.FromBase64String((string)result[extraName]);
            int start = location.JsonExtraDataOffset;
            using MemoryStream original = new MemoryStream(extra);
            using BinaryReader reader = new BinaryReader(original);
            original.Position = start;
            if (SerializedObjectDecoder.DecodeV1(reader) is not WrappedSerializedObject { Object: AssetBundleRequestOptions } wrapper)
                throw new InvalidDataException("Selected extra-data offset does not reference bundle options.");
            int end = checked((int)original.Position);

            wrapper.Object = options;
            using MemoryStream encoded = new MemoryStream();
            using (BinaryWriter writer = new BinaryWriter(encoded, Encoding.UTF8, leaveOpen: true))
                SerializedObjectDecoder.EncodeV1(writer, wrapper);
            int delta = checked((int)encoded.Length - (end - start));

            int rowSize = checked(catalog.JsonEntrySize * sizeof(int));
            if (entries.Length < 4)
                throw new InvalidDataException("Invalid compact catalog entry table.");
            int count = BinaryPrimitives.ReadInt32LittleEndian(entries);
            if (count < 0 || entries.Length != 4 + (long)count * rowSize)
                throw new InvalidDataException("Invalid compact catalog entry count.");
            int dataColumn = (catalog.JsonEntrySize >= 5 ? 4 : 3) * sizeof(int);
            int references = 0;
            for (int i = 0; i < count; i++)
            {
                Span<byte> field = entries.AsSpan(4 + i * rowSize + dataColumn, sizeof(int));
                int offset = BinaryPrimitives.ReadInt32LittleEndian(field);
                if (offset == start)
                    references++;
                else if (offset > start && offset < end)
                    throw new InvalidDataException("Another entry points inside the selected metadata record.");
                else if (delta != 0 && offset >= end)
                    BinaryPrimitives.WriteInt32LittleEndian(field, checked(offset + delta));
            }
            if (references != 1)
                throw new InvalidDataException("Expected exactly one catalog entry for the selected metadata record.");

            using MemoryStream patched = new MemoryStream(checked(extra.Length + delta));
            patched.Write(extra.AsSpan(0, start));
            encoded.WriteTo(patched);
            patched.Write(extra.AsSpan(end));
            result[extraName] = Convert.ToBase64String(patched.ToArray());
            if (delta != 0)
                result[entriesName] = Convert.ToBase64String(entries);
            return result.ToJsonString(new JsonSerializerOptions { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping });
        }

        internal static void ToBundle(ContentCatalogData ccd, AssetsManager manager, BundleFileInstance bundleInst, Stream stream,
            ResourceLocation updatedBundleLocation = null)
        {
            var catalog = FindBundleCatalog(manager, bundleInst);
            using MemoryStream originalStream = new MemoryStream(catalog.Data);
            CatalogFileType type = GetCatalogFileType(originalStream);
            byte[] catalogBytes = type switch
            {
                CatalogFileType.Binary => ToBinaryData(ccd),
                CatalogFileType.Json => Encoding.UTF8.GetBytes(updatedBundleLocation is null
                    ? ToJsonString(ccd)
                    : ToJsonStringWithBundleOptions(ccd, updatedBundleLocation)),
                _ => throw new InvalidDataException("Bundle TextAsset is not an Addressables catalog.")
            };

            using MemoryStream newTextAssetMem = new MemoryStream();
            using AssetsFileWriter newTextAssetWriter = new AssetsFileWriter(newTextAssetMem);
            newTextAssetWriter.BigEndian = catalog.File.Header.Endianness;
            newTextAssetWriter.WriteCountStringInt32(catalog.Name);
            newTextAssetWriter.Align();
            newTextAssetWriter.Write(catalogBytes.Length);
            newTextAssetWriter.Write(catalogBytes);
            newTextAssetWriter.Align();

            catalog.Info.SetNewData(newTextAssetMem.ToArray());

            bundleInst.file.BlockAndDirInfo.DirectoryInfos[catalog.FileIndex].SetNewData(catalog.File);

            stream.Position = 0;
            stream.SetLength(0);
            AssetsFileWriter bundleWriter = new AssetsFileWriter(stream);
            bundleInst.file.Write(bundleWriter);

        }

        public static void ToBundle(ContentCatalogData ccd, Stream inStream, Stream outStream)
        {
            if (ReferenceEquals(inStream, outStream))
                throw new ArgumentException("Input and output streams must be different.");
            AssetsManager manager = new AssetsManager();
            try
            {
                BundleFileInstance bundleInst = manager.LoadBundleFile(inStream, "catalog.bundle");
                ToBundle(ccd, manager, bundleInst, outStream);
            }
            finally { manager.UnloadAll(); }
        }

        public static void ToBundle(ContentCatalogData ccd, string inPath, string outPath)
            => WriteBundle(ccd, inPath, outPath, null);

        /// <summary>Writes a targeted bundle metadata edit back into its original catalog bundle.</summary>
        /// <remarks>Use the same input bundle that supplied the catalog. Compact JSON tables are preserved.</remarks>
        public static void ToBundleWithBundleOptions(ContentCatalogData ccd, ResourceLocation location, string inPath, string outPath)
        {
            ArgumentNullException.ThrowIfNull(location);
            WriteBundle(ccd, inPath, outPath, location);
        }

        private static void WriteBundle(ContentCatalogData ccd, string inPath, string outPath, ResourceLocation updatedBundleLocation)
        {
            if (string.Equals(Path.GetFullPath(inPath), Path.GetFullPath(outPath), StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("Input and output bundle paths must be different.");
            AssetsManager manager = new AssetsManager();
            try
            {
                BundleFileInstance bundleInst = manager.LoadBundleFile(inPath);
                using FileStream fs = File.Create(outPath);
                ToBundle(ccd, manager, bundleInst, fs, updatedBundleLocation);
            }
            finally { manager.UnloadAll(); }
        }
    }
}
