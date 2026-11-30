using System.Buffers.Binary;
using AddressablesTools;
using AddressablesTools.Catalog;
using AddressablesTools.Classes;

const string Providers = "UnityEngine.ResourceManagement.ResourceProviders.";
const string Assembly = "Unity.ResourceManager";
const string LoadPath = "{UnityEngine.AddressableAssets.Addressables.RuntimePath}/StandaloneWindows64/예제/archive";
var content = Entry("font", "UnityEngine.AddressableAssets.ResourceProviders.NativeContentAssetEntryProvider",
    new ContentDirectoryAssetData { AssetId = 27, SceneId = -1, SubAssetIds = [4, int.MaxValue, -1], LoadPath = LoadPath });
var scene = Entry("scene", Providers + "SceneProvider", new ContentDirectoryAssetData
    { SceneId = 18, LoadPath = "", SubAssetIds = [] });
var cache = Entry("cache", Providers + "CachedFileProvider", new ProviderLoadRequestOptions
    { IgnoreFailures = true, WebRequestTimeout = 500, LocalCachePath = "ab/cache/shared" });
var noCache = Entry("no-cache", Providers + "CachedFileProvider", new ProviderLoadRequestOptions());
var emptyCache = Entry("empty-cache", Providers + "CachedFileProvider", new ProviderLoadRequestOptions { LocalCachePath = "" });
content.Dependencies = [cache];
var source = new ContentCatalogData
{
    Version = 3,
    Resources = new()
    {
        ["font"] = [content], ["font-alias"] = [content], ["scene"] = [scene], ["cache"] = [cache],
        ["no-cache"] = [noCache], ["empty-cache"] = [emptyCache]
    }
};

var bytes = AddressablesCatalogFileParser.ToBinaryData(source);
// Verify the raw, Unity-defined field offsets/sentinels without using the parser for these assertions.
Assert(I32(4) == 3, "binary header");
int contentData = Record(0);
Assert(I32(contentData) == 27 && I32(contentData + 4) == -1, "content directory IDs at +0 and +4");
int ids = I32(contentData + 8);
Assert(I32(ids - 4) == 12 && I32(ids) == 4 && I32(ids + 4) == int.MaxValue && I32(ids + 8) == -1,
    "sub-asset array uses a byte-length prefix and signed integer entries");
Assert(U32(contentData + 12) is not (0 or uint.MaxValue), "nonempty load path has an offset");
int sceneData = Record(2);
Assert(I32(sceneData) == -1 && I32(sceneData + 4) == 18 && I32(sceneData + 8) == 0 && I32(sceneData + 12) == 0,
    "native adapter uses zero for absent path and sub-assets");
int cacheData = Record(3);
Assert(bytes[cacheData] == 1 && I32(cacheData + 4) == 500, "provider option bool and aligned timeout");
Assert(U32(Record(4) + 8) == uint.MaxValue, "normal string null sentinel for provider options");
Assert(U32(Record(5) + 8) != uint.MaxValue, "provider path null and empty are distinct");

var catalog = AddressablesCatalogFileParser.FromBinaryData(bytes);
var output = AddressablesCatalogFileParser.FromBinaryData(AddressablesCatalogFileParser.ToBinaryData(catalog));
var found = output.Resources["font"][0];
Assert(found == output.Resources["font-alias"][0], "shared key reference");
Assert(found.Dependencies.Single() == output.Resources["cache"][0], "shared dependency reference");
var parsed = Metadata<ContentDirectoryAssetData>(found);
Assert(parsed.AssetId == 27 && parsed.SceneId == -1 && parsed.SubAssetIds.SequenceEqual(new[] { 4, int.MaxValue, -1 })
    && parsed.LoadPath == LoadPath, "native asset metadata round trip");
parsed = Metadata<ContentDirectoryAssetData>(output.Resources["scene"][0]);
Assert(parsed.AssetId == -1 && parsed.SceneId == 18 && parsed.SubAssetIds == null && parsed.LoadPath == null,
    "native scene metadata round trip");
var parsedCache = Metadata<ProviderLoadRequestOptions>(output.Resources["cache"][0]);
Assert(parsedCache.IgnoreFailures && parsedCache.WebRequestTimeout == 500 && parsedCache.LocalCachePath == "ab/cache/shared",
    "provider metadata round trip");
Assert(Metadata<ProviderLoadRequestOptions>(output.Resources["no-cache"][0]).LocalCachePath == null, "null survives");
Assert(Metadata<ProviderLoadRequestOptions>(output.Resources["empty-cache"][0]).LocalCachePath == "", "empty survives");
Console.WriteLine("Binary provider metadata checks passed.");

ResourceLocation Entry(string key, string provider, object data) => new()
{
    InternalId = key, PrimaryKey = key, ProviderId = provider,
    Type = new SerializedType { AssemblyName = null, ClassName = "System.String" },
    Data = new WrappedSerializedObject(new SerializedType { AssemblyName = Assembly, ClassName = Providers + data.GetType().Name }, data)
};
T Metadata<T>(ResourceLocation location)
{
    var wrapped = (WrappedSerializedObject)location.Data;
    Assert(wrapped.Type.AssemblyName == Assembly && wrapped.Type.ClassName == Providers + typeof(T).Name, "type identity");
    return (T)wrapped.Object;
}
int Record(int keyIndex)
{
    int keyArray = I32(8);
    int locationSet = I32(keyArray + keyIndex * 8 + 4);
    int location = I32(locationSet);
    int objectWrapper = I32(location + 20);
    return I32(objectWrapper + 4);
}
int I32(int offset) => BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(offset));
uint U32(int offset) => BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(offset));
void Assert(bool condition, string message)
{
    if (!condition)
        throw new InvalidOperationException(message);
}
