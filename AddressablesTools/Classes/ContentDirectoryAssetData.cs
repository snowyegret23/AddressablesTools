using AddressablesTools.Binary;
using System;
using System.Buffers.Binary;

namespace AddressablesTools.Classes
{
    /// <summary>Serialized native content-directory location metadata (not the content directory itself).</summary>
    public sealed class ContentDirectoryAssetData
    {
        public int AssetId { get; set; } = -1;
        public int SceneId { get; set; } = -1;
        public int[] SubAssetIds { get; set; }
        public string LoadPath { get; set; }

        internal static ContentDirectoryAssetData ReadBinary(CatalogBinaryReader reader, uint offset)
        {
            reader.ValidateRange(offset, 16);
            reader.BaseStream.Position = offset;
            var data = new ContentDirectoryAssetData { AssetId = reader.ReadInt32(), SceneId = reader.ReadInt32() };
            uint subAssetsOffset = reader.ReadUInt32();
            uint loadPathOffset = reader.ReadUInt32();
            if (subAssetsOffset != 0 && subAssetsOffset != uint.MaxValue)
            {
                uint[] ids = reader.ReadOffsetArray(subAssetsOffset);
                data.SubAssetIds = Array.ConvertAll(ids, static id => unchecked((int)id));
            }
            if (loadPathOffset != 0)
                data.LoadPath = reader.ReadEncodedString(loadPathOffset, '/');
            return data;
        }

        internal uint WriteBinary(CatalogBinaryWriter writer)
        {
            // Unlike general strings/arrays, Unity uses 0 for absence in this record.
            uint subAssetsOffset = SubAssetIds is { Length: > 0 }
                ? writer.WriteOffsetArray(Array.ConvertAll(SubAssetIds, static id => unchecked((uint)id))) : 0;
            uint loadPathOffset = string.IsNullOrEmpty(LoadPath) ? 0 : writer.WriteEncodedString(LoadPath, '/');
            Span<byte> record = stackalloc byte[16];
            BinaryPrimitives.WriteInt32LittleEndian(record, AssetId);
            BinaryPrimitives.WriteInt32LittleEndian(record[4..], SceneId);
            BinaryPrimitives.WriteUInt32LittleEndian(record[8..], subAssetsOffset);
            BinaryPrimitives.WriteUInt32LittleEndian(record[12..], loadPathOffset);
            return writer.WriteWithCache(record);
        }
    }
}
