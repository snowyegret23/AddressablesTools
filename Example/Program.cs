using AddressablesTools;
using AddressablesTools.Catalog;
using AddressablesTools.Classes;
using AssetsTools.NET;
using System.Globalization;

static void SearchExample(string[] args)
{
    if (args.Length < 2)
    {
        Console.WriteLine("need path to catalog.json");
        return;
    }

    bool fromBundle = IsUnityFS(args[1]);

    ContentCatalogData ccd;
    if (fromBundle)
    {
        ccd = AddressablesCatalogFileParser.FromBundle(args[1]);
    }
    else
    {
        CatalogFileType fileType;
        using (FileStream fs = File.OpenRead(args[1]))
        {
            fileType = AddressablesCatalogFileParser.GetCatalogFileType(fs);
        }

        if (fileType == CatalogFileType.Json)
        {
            ccd = AddressablesCatalogFileParser.FromJsonString(File.ReadAllText(args[1]));
        }
        else if (fileType == CatalogFileType.Binary)
        {
            ccd = AddressablesCatalogFileParser.FromBinaryData(File.ReadAllBytes(args[1]));
        }
        else
        {
            Console.WriteLine("not a valid catalog file");
            return;
        }
    }

    Console.Write("search key to find bundles of: ");
    string? search = Console.ReadLine();

    if (search == null)
    {
        return;
    }

    search = search.ToLower();
    foreach (object k in ccd.Resources.Keys)
    {
        if (k is string s && s.ToLower().Contains(search))
        {
            Console.Write(s);
            var rsrcs = ccd.Resources[s];
            foreach (var rsrc in rsrcs)
            {
                Console.WriteLine($" (id: {rsrc.InternalId}, prov: {rsrc.ProviderId})");
                if (rsrc.ProviderId == "UnityEngine.ResourceManagement.ResourceProviders.AssetBundleProvider")
                {
                    var data = rsrc.Data;
                    if (data is WrappedSerializedObject { Object: AssetBundleRequestOptions abro })
                    {
                        uint crc = abro.Crc;
                        Console.WriteLine($"  crc = {crc:x8}");
                    }
                }
                else if (rsrc.ProviderId == "UnityEngine.ResourceManagement.ResourceProviders.BundledAssetProvider")
                {
                    List<ResourceLocation> locs;
                    if (rsrc.Dependencies != null)
                    {
                        // new version
                        locs = rsrc.Dependencies;
                    }
                    else if (rsrc.DependencyKey != null)
                    {
                        // old version
                        locs = ccd.Resources[rsrc.DependencyKey];
                    }
                    else
                    {
                        continue;
                    }

                    if (locs.Count == 0)
                    {
                        continue;
                    }
                    Console.WriteLine($"  {locs[0].InternalId}");
                    if (locs.Count > 1)
                    {
                        for (int i = 1; i < locs.Count; i++)
                        {
                            Console.WriteLine($"    {locs[i].InternalId}");
                        }
                    }
                }
            }
        }
    }
}

static bool IsUnityFS(string path)
{
    const string unityFs = "UnityFS";
    using AssetsFileReader reader = new AssetsFileReader(path);
    if (reader.BaseStream.Length < unityFs.Length)
    {
        return false;
    }

    return reader.ReadStringLength(unityFs.Length) == unityFs;
}

static void PatchCrcRecursive(ResourceLocation thisRsrc, HashSet<ResourceLocation> seenRsrcs)
{
    // I think this can't happen right now, resources are duplicated every time
    if (seenRsrcs.Contains(thisRsrc))
        return;

    var data = thisRsrc.Data;
    if (data is WrappedSerializedObject { Object: AssetBundleRequestOptions abro })
    {
        abro.Crc = 0;
    }

    seenRsrcs.Add(thisRsrc);
    foreach (var childRsrc in thisRsrc.Dependencies)
    {
        PatchCrcRecursive(childRsrc, seenRsrcs);
    }
}

static void PatchCrcExample(string[] args)
{
    if (args.Length < 2)
    {
        Console.WriteLine("need path to catalog.json");
        return;
    }

    bool fromBundle = IsUnityFS(args[1]);

    ContentCatalogData ccd;
    CatalogFileType fileType = CatalogFileType.None;
    if (fromBundle)
    {
        ccd = AddressablesCatalogFileParser.FromBundle(args[1]);
    }
    else
    {
        using (FileStream fs = File.OpenRead(args[1]))
        {
            fileType = AddressablesCatalogFileParser.GetCatalogFileType(fs);
        }

        switch (fileType)
        {
            case CatalogFileType.Json:
                ccd = AddressablesCatalogFileParser.FromJsonString(File.ReadAllText(args[1]));
                break;
            case CatalogFileType.Binary:
                ccd = AddressablesCatalogFileParser.FromBinaryData(File.ReadAllBytes(args[1]));
                break;
            default:
                Console.WriteLine("not a valid catalog file");
                return;
        }
    }

    Console.WriteLine("patching...");

    var seenRsrcs = new HashSet<ResourceLocation>();
    foreach (var resourceList in ccd.Resources.Values)
    {
        foreach (var rsrc in resourceList)
        {
            if (rsrc.Dependencies != null)
            {
                // we just spotted a new version entry, switch to new entry parsing
                PatchCrcRecursive(rsrc, seenRsrcs);
                continue;
            }

            if (rsrc.ProviderId == "UnityEngine.ResourceManagement.ResourceProviders.AssetBundleProvider")
            {
                // old version
                var data = rsrc.Data;
                if (data is WrappedSerializedObject { Object: AssetBundleRequestOptions abro })
                {
                    abro.Crc = 0;
                }
            }
        }
    }

    if (fromBundle)
    {
        AddressablesCatalogFileParser.ToBundle(ccd, args[1], args[1] + ".patched");
    }
    else
    {
        switch (fileType)
        {
            case CatalogFileType.Json:
                File.WriteAllText(args[1] + ".patched", AddressablesCatalogFileParser.ToJsonString(ccd));
                break;
            case CatalogFileType.Binary:
                File.WriteAllBytes(args[1] + ".patched", AddressablesCatalogFileParser.ToBinaryData(ccd));
                break;
            default:
                return;
        }
    }

    File.Move(args[1], args[1] + ".old", true);
    File.Move(args[1] + ".patched", args[1], true);
}

static (ContentCatalogData Catalog, CatalogFileType Type, bool FromBundle) ReadCatalog(string path)
{
    if (IsUnityFS(path))
        return (AddressablesCatalogFileParser.FromBundle(path), CatalogFileType.None, true);

    using FileStream input = File.OpenRead(path);
    return AddressablesCatalogFileParser.GetCatalogFileType(input) switch
    {
        CatalogFileType.Json => (AddressablesCatalogFileParser.FromJsonString(File.ReadAllText(path)), CatalogFileType.Json, false),
        CatalogFileType.Binary => (AddressablesCatalogFileParser.FromBinaryData(File.ReadAllBytes(path)), CatalogFileType.Binary, false),
        _ => throw new InvalidDataException("Not an Addressables catalog.")
    };
}

static IEnumerable<(ResourceLocation Location, AssetBundleRequestOptions Options)> BundleOptions(ContentCatalogData catalog)
{
    var pending = new Stack<ResourceLocation>(catalog.Resources.Values.SelectMany(locations => locations));
    var seen = new HashSet<ResourceLocation>(ReferenceEqualityComparer.Instance);
    while (pending.TryPop(out var location))
    {
        if (!seen.Add(location))
            continue;
        if (location.Data is WrappedSerializedObject { Object: AssetBundleRequestOptions options })
            yield return (location, options);
        if (location.Dependencies is not null)
            foreach (var child in location.Dependencies)
                pending.Push(child);
    }
}

static int PatchBundle(string[] args)
{
    const string usage = "Usage: patchbundle <catalog> <bundle name or internal ID> --output <new catalog> [--crc <decimal or 0xhex>] [--hash <32 hex digits>] [--size <bytes>]";
    if (args.Length < 5 || (args.Length - 3) % 2 != 0)
    {
        Console.Error.WriteLine(usage);
        return 2;
    }

    try
    {
        var flags = new Dictionary<string, string>(StringComparer.Ordinal);
        for (int i = 3; i < args.Length; i += 2)
        {
            if (args[i] is not ("--output" or "--crc" or "--hash" or "--size") ||
                string.IsNullOrWhiteSpace(args[i + 1]) || args[i + 1].StartsWith("--", StringComparison.Ordinal) ||
                !flags.TryAdd(args[i], args[i + 1]))
                throw new ArgumentException($"Invalid or repeated option: {args[i]}.");
        }

        if (!flags.TryGetValue("--output", out var outputArg) || flags.Count == 1)
            throw new ArgumentException("--output and at least one metadata field are required.");
        string input = Path.GetFullPath(args[1]);
        string output = Path.GetFullPath(outputArg);
        if (string.Equals(input, output, OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal))
            throw new ArgumentException("The output must be different from the input catalog.");
        if (File.Exists(output))
            throw new IOException("The output already exists; choose a new path.");

        uint? crc = null;
        if (flags.TryGetValue("--crc", out var crcArg))
        {
            bool hex = crcArg.StartsWith("0x", StringComparison.OrdinalIgnoreCase);
            if (!uint.TryParse(hex ? crcArg[2..] : crcArg,
                    hex ? NumberStyles.AllowHexSpecifier : NumberStyles.None, CultureInfo.InvariantCulture, out var value))
                throw new ArgumentException("--crc must be an unsigned 32-bit number.");
            crc = value;
        }

        flags.TryGetValue("--hash", out var hash);
        if (hash is not null && (hash.Length != 32 || !hash.All(Uri.IsHexDigit)))
            throw new ArgumentException("--hash must contain exactly 32 hexadecimal digits.");

        long? size = null;
        if (flags.TryGetValue("--size", out var sizeArg))
        {
            if (!long.TryParse(sizeArg, NumberStyles.None, CultureInfo.InvariantCulture, out var value))
                throw new ArgumentException("--size must be a nonnegative byte count.");
            size = value;
        }

        var inputCatalog = ReadCatalog(input);
        var entries = BundleOptions(inputCatalog.Catalog).ToArray();
        var matches = entries.Where(entry => entry.Location.InternalId == args[2] || entry.Options.BundleName == args[2]).ToArray();
        if (matches.Length != 1)
            throw new InvalidDataException(matches.Length == 0 ? "No bundle matches that name or internal ID." :
                "Multiple bundles match. Use an exact internal ID.");
        var (location, options) = matches[0];
        if (entries.Count(entry => ReferenceEquals(entry.Options, options)) != 1)
            throw new InvalidDataException("The metadata is shared by multiple bundle locations; refusing a single-bundle edit.");

        if (crc is uint newCrc)
            options.Crc = newCrc;
        if (hash is not null)
            options.Hash = hash.ToLowerInvariant();
        if (size is long newSize)
            options.BundleSize = newSize;

        string temporary = Path.Combine(Path.GetDirectoryName(output)!, "." + Guid.NewGuid().ToString("N") + ".tmp");
        try
        {
            if (inputCatalog.FromBundle)
                AddressablesCatalogFileParser.ToBundleWithBundleOptions(inputCatalog.Catalog, location, input, temporary);
            else if (inputCatalog.Type == CatalogFileType.Json)
                File.WriteAllText(temporary, AddressablesCatalogFileParser.ToJsonStringWithBundleOptions(inputCatalog.Catalog, location));
            else
                File.WriteAllBytes(temporary, AddressablesCatalogFileParser.ToBinaryData(inputCatalog.Catalog));
            File.Move(temporary, output, overwrite: false);
        }
        finally
        {
            if (File.Exists(temporary))
                File.Delete(temporary);
        }

        Console.WriteLine($"Updated {location.InternalId}: CRC=0x{options.Crc:x8}, Hash={options.Hash}, Size={options.BundleSize}");
        Console.WriteLine($"Saved {output}");
        return 0;
    }
    catch (Exception ex)
    {
        Console.Error.WriteLine($"patchbundle: {ex.Message}");
        return 1;
    }
}

if (args.Length < 1)
{
    Console.WriteLine("need args: <mode> <file>");
    Console.WriteLine("modes: searchasset, patchcrc, patchbundle");
}
else if (args[0] == "patchbundle")
{
    return PatchBundle(args);
}
else if (args[0] == "searchasset")
{
    SearchExample(args);
}
else if (args[0] == "patchcrc")
{
    PatchCrcExample(args);
}
else
{
    Console.WriteLine("mode not supported");
}

return 0;
