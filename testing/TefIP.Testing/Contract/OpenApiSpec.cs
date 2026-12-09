using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json.Nodes;
using Json.Schema;

namespace TefIP.Testing.Contract;

public sealed class OpenApiSpec
{
    private static readonly string[] Methods = ["get", "post", "put", "patch", "delete"];
    private readonly JsonObject _document;
    private readonly JsonObject _definitions;
    private int _schemaCount;

    private OpenApiSpec(JsonObject document)
    {
        _document = document;
        InlinePathReferences(document);
        _definitions = new JsonObject();
        foreach (var schema in (JsonObject)document["components"]!["schemas"]!)
        {
            _definitions[schema.Key] = ToJsonSchema(schema.Value!.DeepClone());
        }

        Operations = ReadOperations().ToList();
    }

    public IReadOnlyList<SpecOperation> Operations { get; }

    public static OpenApiSpec Load()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Contract", "openapi.bundle.yaml");
        return new OpenApiSpec((JsonObject)YamlJson.Parse(File.ReadAllText(path))!);
    }

    public SpecOperation? Find(string method, string path) =>
        Operations.Where(operation => operation.Matches(method, path)).OrderByDescending(operation => operation.LiteralSegments).FirstOrDefault();

    private IEnumerable<SpecOperation> ReadOperations()
    {
        foreach (var path in (JsonObject)_document["paths"]!)
        {
            var item = (JsonObject)path.Value!;
            foreach (var method in Methods.Where(item.ContainsKey))
            {
                var operation = (JsonObject)item[method]!;
                var parameters = Parameters(item).Concat(Parameters(operation)).ToList();
                yield return new SpecOperation(
                    method.ToUpperInvariant(),
                    path.Key,
                    RequestContent(operation),
                    operation["requestBody"] is JsonObject body && Resolve(body)["required"] is JsonValue required && (bool)required!,
                    parameters.Where(parameter => (string?)parameter["in"] == "query").Select(parameter => (string)parameter["name"]!).ToList(),
                    parameters.Where(parameter => (string?)parameter["in"] == "header").Select(parameter => (string)parameter["name"]!).ToList());
            }
        }
    }

    private IEnumerable<JsonObject> Parameters(JsonObject owner) =>
        owner["parameters"] is JsonArray parameters ? parameters.Select(parameter => Resolve((JsonObject)parameter!)) : [];

    private Dictionary<string, JsonSchema?> RequestContent(JsonObject operation)
    {
        var content = new Dictionary<string, JsonSchema?>(StringComparer.OrdinalIgnoreCase);
        if (operation["requestBody"] is not JsonObject body)
        {
            return content;
        }

        foreach (var media in (JsonObject)Resolve(body)["content"]!)
        {
            content[media.Key] = media.Value?["schema"] is JsonNode schema && media.Key.EndsWith("json", StringComparison.Ordinal) ? Build(schema) : null;
        }

        return content;
    }

    private JsonObject Resolve(JsonObject node)
    {
        if (node["$ref"] is not JsonValue reference)
        {
            return node;
        }

        return (JsonObject)Pointer((string)reference!);
    }

    private void InlinePathReferences(JsonNode? node)
    {
        if (node is JsonArray array)
        {
            foreach (var item in array)
            {
                InlinePathReferences(item);
            }

            return;
        }

        if (node is not JsonObject owner)
        {
            return;
        }

        foreach (var key in owner.Select(entry => entry.Key).ToList())
        {
            if (owner[key] is JsonObject { Count: 1 } child && child["$ref"] is JsonValue reference && ((string)reference!).StartsWith("#/paths/", StringComparison.Ordinal))
            {
                owner[key] = Pointer((string)reference!).DeepClone();
            }

            InlinePathReferences(owner[key]);
        }
    }

    private JsonNode Pointer(string reference)
    {
        var target = (JsonNode)_document;
        foreach (var segment in reference.TrimStart('#', '/').Split('/'))
        {
            var name = Uri.UnescapeDataString(segment).Replace("~1", "/").Replace("~0", "~");
            target = target is JsonArray items ? items[int.Parse(name, System.Globalization.CultureInfo.InvariantCulture)]! : target[name]!;
        }

        return target;
    }

    private JsonSchema Build(JsonNode schema)
    {
        var root = (JsonObject)ToJsonSchema(schema.DeepClone())!;
        if (root.ContainsKey("$ref"))
        {
            root = new JsonObject { ["allOf"] = new JsonArray(root) };
        }

        root["$schema"] = "https://json-schema.org/draft/2020-12/schema";
        root["$defs"] = _definitions.DeepClone();
        _schemaCount++;
        return JsonSchema.FromText(root.ToJsonString(), baseUri: new Uri("https://contract.tefip.test/schema/" + _schemaCount));
    }

    private static JsonNode? ToJsonSchema(JsonNode? node)
    {
        if (node is JsonArray array)
        {
            for (var index = 0; index < array.Count; index++)
            {
                array[index] = ToJsonSchema(array[index]?.DeepClone());
            }

            return array;
        }

        if (node is not JsonObject schema)
        {
            return node;
        }

        foreach (var key in schema.Select(entry => entry.Key).ToList())
        {
            if (key is "example" or "examples" or "discriminator" or "xml")
            {
                schema.Remove(key);
                continue;
            }

            schema[key] = key switch
            {
                "$ref" => Reference(schema[key]),
                "properties" => Map((JsonObject)schema[key]!.DeepClone()),
                _ => ToJsonSchema(schema[key]?.DeepClone()),
            };
        }

        if (schema.ContainsKey("properties") && !schema.ContainsKey("additionalProperties"))
        {
            schema["unevaluatedProperties"] = false;
        }

        return Nullable(schema);
    }

    private static JsonObject Map(JsonObject properties)
    {
        foreach (var name in properties.Select(entry => entry.Key).ToList())
        {
            properties[name] = ToJsonSchema(properties[name]?.DeepClone());
        }

        return properties;
    }

    private static JsonValue Reference(JsonNode? reference) =>
        JsonValue.Create(((string)reference!).Replace("#/components/schemas/", "#/$defs/"))!;

    private static JsonObject Nullable(JsonObject schema)
    {
        if (schema["nullable"] is not JsonValue nullable || !(bool)nullable!)
        {
            schema.Remove("nullable");
            return schema;
        }

        schema.Remove("nullable");
        if (schema["enum"] is JsonArray values)
        {
            values.Add(null);
        }

        if (schema["type"] is JsonValue type)
        {
            schema["type"] = new JsonArray((string)type!, "null");
            return schema;
        }

        return new JsonObject { ["anyOf"] = new JsonArray(schema, new JsonObject { ["type"] = "null" }) };
    }
}
