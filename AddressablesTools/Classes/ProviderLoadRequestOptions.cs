using AddressablesTools.Binary;
using System;
using System.Buffers.Binary;

namespace AddressablesTools.Classes
{
    /// <summary>Serialized resource-provider load options, including the optional local cache path.</summary>
    public sealed class ProviderLoadRequestOptions
    {
        public bool IgnoreFailures { get; set; }
        public int WebRequestTimeout { get; set; }
        public string LocalCachePath { get; set; }

        internal static ProviderLoadRequestOptions ReadBinary(CatalogBinaryReader reader, uint offset)
        {
            reader.ValidateRange(offset, 12);
            reader.BaseStream.Position = offset;
            bool ignoreFailures = reader.ReadBoolean();
            reader.BaseStream.Position = (long)offset + 4;
            int timeout = reader.ReadInt32();
            uint pathOffset = reader.ReadUInt32();
            return new ProviderLoadRequestOptions
            {
                IgnoreFailures = ignoreFailures,
                WebRequestTimeout = timeout,
                LocalCachePath = reader.ReadEncodedString(pathOffset, '/')
            };
        }

        internal uint WriteBinary(CatalogBinaryWriter writer)
        {
            uint pathOffset = writer.WriteEncodedString(LocalCachePath, '/');
            Span<byte> record = stackalloc byte[12];
            record.Clear();
            record[0] = IgnoreFailures ? (byte)1 : (byte)0;
            BinaryPrimitives.WriteInt32LittleEndian(record[4..], WebRequestTimeout);
            BinaryPrimitives.WriteUInt32LittleEndian(record[8..], pathOffset);
            return writer.WriteWithCache(record);
        }
    }
}
