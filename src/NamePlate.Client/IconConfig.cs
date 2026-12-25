using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace NamePlate.Client;

/// <summary>
/// icons.json, next to the plugin DLL.
/// </summary>
public class IconConfig
{
    /// <summary>
    /// Writes every member icon the game ships to originals\ as a PNG, to use as a template. Off
    /// unless asked for: the editor reads the game's icons itself.
    /// </summary>
    [JsonPropertyName("dumpOriginalIcons")]
    public bool DumpOriginalIcons;

    [JsonPropertyName("icons")]
    public List<IconEntry> Icons = new();

    [JsonPropertyName("bots")]
    public BotConfig Bots;

    /// <summary>Your scav's name gets your Name Plate too (the game counts it as someone else).</summary>
    [JsonPropertyName("scavLook")]
    public bool ScavLook;

    /// <summary>
    /// Name Plate sharing: other players on your server who run the mod (Fika) see your Name Plate;
    /// off, they see the game's. Theirs show for you either way.
    /// </summary>
    [JsonPropertyName("shareNamePlate")]
    public bool ShareNamePlate = true;

    // The first 1.1.0 build called it "shareLook"
    [JsonPropertyName("shareLook"), JsonInclude]
    private bool? LegacyShareLook
    {
        get => null;
        set
        {
            if (value is { } share)
            {
                ShareNamePlate = share;
            }
        }
    }

    [JsonPropertyName("nemesis")]
    public NemesisConfig Nemesis;

    /// <summary>
    /// SPT 5: System.Text.Json, set up to read the file as leniently as Newtonsoft did (the game's
    /// Newtonsoft is an IL2CPP copy there): fields, any case, comments and trailing commas.
    /// </summary>
    private static readonly JsonSerializerOptions ReadOptions = new JsonSerializerOptions
    {
        IncludeFields = true,
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        NumberHandling = JsonNumberHandling.AllowReadingFromString,
    };

    public static IconConfig Load(string path) =>
        JsonSerializer.Deserialize<IconConfig>(File.ReadAllText(path), ReadOptions) ?? new IconConfig();
}

public class IconEntry
{
    /// <summary>
    /// A game category name (Unheard, UniqueId, Sherpa, Emissary, Developer) to change an
    /// existing icon, or a number to add a new one. New ones must be a single free flag:
    /// 2048, 4096, 8192, ...
    /// </summary>
    [JsonPropertyName("category")]
    public string Category;

    /// <summary>
    /// Shown in the settings dropdown. Required for new icons; replaces the game's label on
    /// existing ones.
    /// </summary>
    [JsonPropertyName("name")]
    public string Name;

    /// <summary>
    /// Nickname color, "#RRGGBB" or "#RRGGBBAA".
    /// </summary>
    [JsonPropertyName("color")]
    public string Color;

    /// <summary>
    /// Several nickname colors. With two or more they replace "color": a gradient across the
    /// name, or one color per letter.
    /// </summary>
    [JsonPropertyName("colors")]
    public List<string> Colors;

    /// <summary>"gradient" (default) or "letters".</summary>
    [JsonPropertyName("colorMode")]
    public string ColorMode;

    /// <summary>
    /// Moves the colors along the name: gradient cycles per second, or letter steps per second
    /// divided by 4. 0 keeps them still.
    /// </summary>
    [JsonPropertyName("animate")]
    public float Animate;

    /// <summary>"scroll" (default), "pulse", "wave", "sparkle", "rainbow", "glitch" or "bounce" (Shared.Motions).</summary>
    [JsonPropertyName("motion")]
    public string Motion;

    /// <summary>Run the motion the other way.</summary>
    [JsonPropertyName("reverse")]
    public bool Reverse;

    /// <summary>
    /// PNG path relative to the plugin folder.
    /// </summary>
    [JsonPropertyName("icon")]
    public string Icon;

    /// <summary>
    /// Borrow the picture of a game icon instead of a PNG, e.g. "Unheard".
    /// </summary>
    [JsonPropertyName("iconFrom")]
    public string IconFrom;

    /// <summary>Outline around the name's letters, "#RRGGBB".</summary>
    [JsonPropertyName("outline")]
    public string Outline;

    /// <summary>A soft glow behind the name, "#RRGGBB". Glow and shadow share one layer: glow wins.</summary>
    [JsonPropertyName("glow")]
    public string Glow;

    /// <summary>A drop shadow under the name.</summary>
    [JsonPropertyName("shadow")]
    public bool Shadow;

    [JsonPropertyName("bold")]
    public bool Bold;

    [JsonPropertyName("italic")]
    public bool Italic;

    [JsonPropertyName("smallCaps")]
    public bool SmallCaps;

    /// <summary>A clan tag shown before your name, "[TAG] Name". Without brackets.</summary>
    [JsonPropertyName("tag")]
    public string Tag;

    /// <summary>The tag's color: "#RRGGBB", or "name" to paint it with the name's colors. Missing: a quiet gray.</summary>
    [JsonPropertyName("tagColor")]
    public string TagColor;

    /// <summary>Frames per second when the icon PNG is a strip of square frames side by side.</summary>
    [JsonPropertyName("fps")]
    public float Fps;

    /// <summary>"pulse", "glow", "flip" or "float": a movement or halo on the icon itself.</summary>
    [JsonPropertyName("iconEffect")]
    public string IconEffect;

    /// <summary>The prestige badge beside the icon: "hide", or a PNG path to show instead.</summary>
    [JsonPropertyName("prestige")]
    public string Prestige;
}

/// <summary>
/// "bots" in icons.json: looks for PMC bots, worked out from each bot's name so the same name
/// always looks the same.
/// </summary>
public class BotConfig
{
    /// <summary>On unless set to false, the same as the editor reads it.</summary>
    [JsonPropertyName("enabled")]
    public bool Enabled = true;

    /// <summary>Percent of PMC bots that get a look.</summary>
    [JsonPropertyName("share")]
    public int Share = 100;

    /// <summary>Icon pool: paths under the plugin folder, or "member:Unheard".</summary>
    [JsonPropertyName("icons")]
    public List<string> Icons = new();

    /// <summary>
    /// Any of "solid", "gradient", "letters"; missing means all three. (No default list here:
    /// Newtonsoft adds to an existing list instead of replacing it.)
    /// </summary>
    [JsonPropertyName("modes")]
    public List<string> Modes;

    [JsonPropertyName("palettes")]
    public List<List<string>> Palettes = new();

    [JsonPropertyName("randomColors")]
    public bool RandomColors = true;

    [JsonPropertyName("animateChance")]
    public int AnimateChance = Shared.BotDefaults.AnimateChance;

    [JsonPropertyName("maxSpeed")]
    public double MaxSpeed = 1.0;

    /// <summary>
    /// Which of Shared.Motions bots may use; missing means all. No
    /// default list here: Newtonsoft adds to an existing list instead of replacing it.
    /// </summary>
    [JsonPropertyName("motions")]
    public List<string> Motions;

    /// <summary>Percent of bots with a look that also wear a clan tag.</summary>
    [JsonPropertyName("tagChance")]
    public int TagChance = Shared.BotDefaults.TagChance;

    /// <summary>Percent of tagged bots whose tag is colored (one of the name's colors, or all of them) rather than gray.</summary>
    [JsonPropertyName("tagColorChance")]
    public int TagColorChance = Shared.BotDefaults.TagColorChance;

    /// <summary>Tags to pick from; missing means the built-in list (Shared.BotTags).</summary>
    [JsonPropertyName("tags")]
    public List<string> Tags;

    /// <summary>BEAR bots draw warm colors, USEC bots cool ones.</summary>
    [JsonPropertyName("factionColors")]
    public bool FactionColors;

    /// <summary>Percent of bots whose name gets an effect (outline, glow, shadow, bold, italic, small caps).</summary>
    [JsonPropertyName("effectChance")]
    public int EffectChance = Shared.BotDefaults.EffectChance;

    /// <summary>Which name effects they may get; missing means all.</summary>
    [JsonPropertyName("effects")]
    public List<string> Effects;

    /// <summary>Percent of bots whose icon pulses, glows, flips or floats.</summary>
    [JsonPropertyName("iconEffectChance")]
    public int IconEffectChance = Shared.BotDefaults.IconEffectChance;

    /// <summary>Which icon effects they may get; missing means all.</summary>
    [JsonPropertyName("iconEffects")]
    public List<string> IconEffects;

    /// <summary>
    /// The library and member icons there were when "icons" was saved. Any icon not in it is new
    /// since, and joins the pool: everything starts on. Missing (an older file) means all are on.
    /// </summary>
    [JsonPropertyName("knownIcons")]
    public List<string> KnownIcons;

    /// <summary>The same for "motions": a motion added since starts on.</summary>
    [JsonPropertyName("knownMotions")]
    public List<string> KnownMotions;

    /// <summary>The same for "palettes", by preset name. Missing: the 24 presets up to 2.0.0.</summary>
    [JsonPropertyName("knownPresets")]
    public List<string> KnownPresets;
}
