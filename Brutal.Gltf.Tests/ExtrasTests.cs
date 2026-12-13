using System.Text.Json;
using System.Text.Json.Serialization;
using Brutal.GltfApi;

namespace Brutal.Gltf.Tests;

public class ExtrasTests
{
    private static string ModelWithNodeExtras(string extras) =>
        $$"""
            {
              "asset": { "version": "2.0" },
              "nodes": [{ "name": "door", "extras": {{extras}} }]
            }
            """;

    private static JsonElement NodeExtrasOf(string modelJson)
    {
        using var doc = JsonDocument.Parse(modelJson);
        return doc.RootElement.GetProperty("nodes")[0].GetProperty("extras").Clone();
    }

    [Fact]
    public void ObjectExtras_SurviveLoadAndSave()
    {
        var model = GltfUtility.DeserializeModelJson(ModelWithNodeExtras("""{ "health": 42, "tag": "door" }"""));

        var extras = NodeExtrasOf(model.SerializeModelJson());

        Assert.Equal(42, extras.GetProperty("health").GetInt32());
        Assert.Equal("door", extras.GetProperty("tag").GetString());
    }

    // The glTF schema allows extras to be any JSON value, although an object is recommended.
    [Theory]
    [InlineData("\"a string\"")]
    [InlineData("5")]
    [InlineData("[1, 2]")]
    [InlineData("true")]
    public void NonObjectExtras_SurviveLoadAndSave(string extras)
    {
        var model = GltfUtility.DeserializeModelJson(ModelWithNodeExtras(extras));

        var saved = NodeExtrasOf(model.SerializeModelJson());

        Assert.True(JsonElement.DeepEquals(NodeExtrasOf(ModelWithNodeExtras(extras)), saved), saved.GetRawText());
    }

    // Same round trip using only the source-generated metadata, which is all that trimmed and
    // Native AOT builds have.
    [Fact]
    public void ObjectExtras_SurviveLoadAndSave_WithSourceGeneratedMetadataOnly()
    {
        var context = (JsonSerializerContext)
            typeof(GltfApi.Gltf).Assembly.GetType("Brutal.GltfApi.GltfJsonContext", throwOnError: true)!
                .GetProperty("Default")!
                .GetValue(null)!;

        var model = JsonSerializer.Deserialize(
            ModelWithNodeExtras("""{ "health": 42, "nested": { "list": [1, 2, 3] } }"""),
            typeof(GltfApi.Gltf),
            context
        );
        var extras = NodeExtrasOf(JsonSerializer.Serialize(model, typeof(GltfApi.Gltf), context));

        Assert.Equal(42, extras.GetProperty("health").GetInt32());
        Assert.Equal(3, extras.GetProperty("nested").GetProperty("list").GetArrayLength());
    }

    [Fact]
    public void Extras_Value_ExposesTheLoadedJson()
    {
        var model = GltfUtility.DeserializeModelJson(ModelWithNodeExtras("""{ "health": 42 }"""));

        Assert.Equal(42, model.Nodes[0].Extras.Value.GetProperty("health").GetInt32());
    }

    [Fact]
    public void Extras_CreatedInCodeWithoutValue_IsWrittenAsEmptyObject()
    {
        var model = GltfUtility.DeserializeModelJson(ModelWithNodeExtras("1"));
        model.Nodes[0].Extras = new Extras();

        Assert.Equal("{}", NodeExtrasOf(model.SerializeModelJson()).GetRawText());
    }
}
