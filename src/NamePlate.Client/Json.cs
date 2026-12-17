using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace NamePlate.Client;

/// <summary>
/// The mod's own JSON files. SPT 5 runs on IL2CPP, where the game's Newtonsoft.Json is an IL2CPP
/// copy that cannot read into these managed types, so System.Text.Json is used, set up to read as
/// leniently as Newtonsoft did and to write the same indented files.
/// </summary>
internal static class Json
{
    private static readonly JsonSerializerOptions Options = new JsonSerializerOptions
    {
        IncludeFields = true,
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        NumberHandling = JsonNumberHandling.AllowReadingFromString,
        WriteIndented = true,
    };

    public static T Read<T>(string text) => JsonSerializer.Deserialize<T>(text, Options);

    public static string Write<T>(T value) => JsonSerializer.Serialize(value, Options);

    private static readonly JsonSerializerOptions SkipDefaults = new JsonSerializerOptions(Options)
    {
        WriteIndented = false,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingDefault,
    };

    /// <summary>Newtonsoft's NullValueHandling.Ignore + DefaultValueHandling.Ignore, as a node.</summary>
    public static JsonObject ToNodeSkippingDefaults<T>(T value) => JsonSerializer.SerializeToNode(value, SkipDefaults) as JsonObject;

    /// <summary>JToken.ToObject&lt;T&gt;().</summary>
    public static T ToObject<T>(JsonNode node) => node == null ? default : node.Deserialize<T>(Options);

    /// <summary>JObject.Parse, or null when the text is not a JSON object.</summary>
    public static JsonObject ParseObject(string text) => JsonNode.Parse(text, documentOptions: new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true }) as JsonObject;
}
