using System.Text.Json;
using AssetsTools.NET;
using AssetsTools.NET.Extra;

namespace NamePlate.Editor;

/// <summary>
/// Unity 6000.5 (EFT 1.3.5, SPT 5) changed the Sprite layout, and the bundled classdata.tpk is
/// older than that, so most sprites fail to read through it ("unable to read beyond the end of the
/// stream"). For 6000.5 and later, Sprite and SpriteAtlas are read with templates built from
/// AssetRipper's type tree dump of 6000.5.5f1 (Assets\sprite-6000.5.json), using the same rules
/// AssetsTools uses to build templates from its own class database.
///
/// 1.3.5 also packs most icons, the member icons among them, into SpriteAtlas assets: such a
/// sprite's own m_RD.texture is empty, and its texture and rectangle are in the atlas's render
/// data under the sprite's m_RenderDataKey. <see cref="AtlasLookup"/> finds them.
/// </summary>
internal static class SpriteLayout
{
    private static Dictionary<string, AssetTypeTemplateField>? _templates;

    /// <summary>Whether this file's Sprites need the embedded layouts.</summary>
    public static bool Needed(string unityVersion)
    {
        var parts = unityVersion.Split('.');
        return parts.Length >= 2 && int.TryParse(parts[0], out var major) && int.TryParse(parts[1], out var minor)
               && (major > 6000 || major == 6000 && minor >= 5);
    }

    /// <summary>A Sprite's fields, read with the 6000.5 layout.</summary>
    public static AssetTypeValueField Read(AssetsFileInstance file, AssetFileInfo info) => Read("Sprite", file, info);

    /// <summary>An asset of one of the embedded classes, read with the 6000.5 layout.</summary>
    public static AssetTypeValueField Read(string className, AssetsFileInstance file, AssetFileInfo info)
    {
        var templates = _templates ??= Load();
        var reader = file.file.Reader;
        reader.Position = info.GetAbsoluteByteOffset(file.file);
        return templates[className].MakeValue(reader);
    }

    private static Dictionary<string, AssetTypeTemplateField> Load()
    {
        using var stream = typeof(SpriteLayout).Assembly.GetManifestResourceStream("sprite-6000.5.json")!;
        using var doc = JsonDocument.Parse(stream);
        var result = new Dictionary<string, AssetTypeTemplateField>();
        foreach (var cls in doc.RootElement.GetProperty("classes").EnumerateObject())
        {
            result[cls.Name] = Build(cls.Value);
        }
        return result;
    }

    private static AssetTypeTemplateField Build(JsonElement node)
    {
        var type = node.GetProperty("t").GetString()!;
        if (type == "SInt32")
        {
            type = "int";
        }
        else if (type == "UInt32")
        {
            type = "unsigned int";
        }

        var field = new AssetTypeTemplateField
        {
            Name = node.GetProperty("n").GetString()!,
            Type = type,
            ValueType = AssetTypeValueField.GetValueTypeByTypeName(type),
            IsArray = node.GetProperty("f").GetInt32() == 1,
            IsAligned = (node.GetProperty("m").GetInt32() & 0x4000) != 0,
            Version = (ushort)node.GetProperty("v").GetInt32(),
            Children = new List<AssetTypeTemplateField>(),
        };
        field.HasValue = field.ValueType != AssetValueType.None;
        foreach (var child in node.GetProperty("c").EnumerateArray())
        {
            field.Children.Add(Build(child));
        }

        if (field.ValueType == AssetValueType.String && !field.Children[0].IsArray && field.Children[0].ValueType != AssetValueType.None)
        {
            field.Type = "_string";
            field.ValueType = AssetValueType.None;
        }
        if (field.IsArray)
        {
            field.ValueType = field.Children[1].ValueType == AssetValueType.UInt8 ? AssetValueType.ByteArray : AssetValueType.Array;
        }
        return field;
    }

    /// <summary>
    /// Where an atlas-packed sprite's pixels are: the atlas texture's path id, its rectangle in that
    /// texture, and whether the packer rotated it. Atlases in this file are read once and cached.
    /// </summary>
    internal sealed class AtlasLookup
    {
        public readonly record struct Placement(long TexturePathId, float X, float Y, float Width, float Height, int Rotation);

        private readonly AssetsFileInstance _file;
        private readonly Dictionary<long, Dictionary<string, Placement>?> _atlases = new();

        public AtlasLookup(AssetsFileInstance file)
        {
            _file = file;
        }

        /// <summary>The sprite's placement in its atlas, or null when it has none in this file.</summary>
        public Placement? Find(AssetTypeValueField sprite)
        {
            var atlasRef = sprite["m_SpriteAtlas"];
            if (atlasRef["m_FileID"].AsInt != 0 || atlasRef["m_PathID"].AsLong == 0)
            {
                return null;
            }
            var atlas = AtlasAt(atlasRef["m_PathID"].AsLong);
            return atlas != null && atlas.TryGetValue(KeyOf(sprite["m_RenderDataKey"]), out var placement) ? placement : null;
        }

        private Dictionary<string, Placement>? AtlasAt(long pathId)
        {
            if (_atlases.TryGetValue(pathId, out var cached))
            {
                return cached;
            }

            Dictionary<string, Placement>? map = null;
            var info = _file.file.GetAssetInfo(pathId);
            if (info != null)
            {
                try
                {
                    var atlas = Read("SpriteAtlas", _file, info);
                    map = new Dictionary<string, Placement>();
                    foreach (var pair in atlas["m_RenderDataMap"]["Array"].Children)
                    {
                        var data = pair["second"];
                        var texture = data["texture"];
                        if (texture["m_FileID"].AsInt != 0)
                        {
                            continue;
                        }
                        var rect = data["textureRect"];
                        // settingsRaw: bit 0 packed, bit 1 packing mode, bits 2-5 rotation.
                        var rotation = (int)((data["settingsRaw"].AsUInt >> 2) & 0xF);
                        map[KeyOf(pair["first"])] = new Placement(texture["m_PathID"].AsLong,
                            rect["x"].AsFloat, rect["y"].AsFloat, rect["width"].AsFloat, rect["height"].AsFloat, rotation);
                    }
                }
                catch (Exception)
                {
                    map = null;
                }
            }
            _atlases[pathId] = map;
            return map;
        }

        /// <summary>pair&lt;GUID, SInt64&gt; as a string key.</summary>
        private static string KeyOf(AssetTypeValueField pair)
        {
            var guid = pair["first"];
            return string.Join("-", guid.Children.Select(c => c.AsUInt.ToString("X8"))) + ":" + pair["second"].AsLong;
        }
    }
}
