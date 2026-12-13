using System.Text.Json;
using System.Text.Json.Serialization;

namespace Brutal.GltfApi;

/// <summary>
/// Reads and writes <see cref="Extras"/> as the raw JSON value it holds. Uses no reflection, so it
/// works with the source-generated <see cref="GltfJsonContext"/> under trimming and Native AOT.
/// </summary>
internal sealed class ExtrasJsonConverter : JsonConverter<Extras>
{
    public override Extras Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        new() { Value = JsonElement.ParseValue(ref reader) };

    public override void Write(Utf8JsonWriter writer, Extras value, JsonSerializerOptions options)
    {
        if (value.Value.ValueKind == JsonValueKind.Undefined)
        {
            writer.WriteStartObject();
            writer.WriteEndObject();
        }
        else
        {
            value.Value.WriteTo(writer);
        }
    }
}
