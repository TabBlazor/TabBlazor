using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace IconGenerator.Converters
{
    /// <summary>
    /// Reads a JSON value as a string even when it is written as a number.
    /// Upstream icon metadata does this for numeric tags such as 911 and 3d.
    /// </summary>
    public class FlexibleStringConverter : JsonConverter<string>
    {
        public override string Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            return reader.TokenType switch
            {
                JsonTokenType.String => reader.GetString(),
                JsonTokenType.Number => ReadNumber(ref reader),
                JsonTokenType.True => "true",
                JsonTokenType.False => "false",
                JsonTokenType.Null => null,
                _ => throw new JsonException($"Cannot read {reader.TokenType} as a string.")
            };
        }

        private static string ReadNumber(ref Utf8JsonReader reader)
        {
            if (reader.TryGetInt64(out var integer))
            {
                return integer.ToString(System.Globalization.CultureInfo.InvariantCulture);
            }

            return reader.GetDouble().ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        public override void Write(Utf8JsonWriter writer, string value, JsonSerializerOptions options)
            => writer.WriteStringValue(value);
    }

    /// <summary>A list of strings whose elements may be written as numbers.</summary>
    public class FlexibleStringListConverter : JsonConverter<List<string>>
    {
        private static readonly FlexibleStringConverter ElementConverter = new();

        public override List<string> Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType == JsonTokenType.Null) { return new List<string>(); }

            if (reader.TokenType != JsonTokenType.StartArray)
            {
                throw new JsonException($"Expected an array, got {reader.TokenType}.");
            }

            var result = new List<string>();

            while (reader.Read() && reader.TokenType != JsonTokenType.EndArray)
            {
                var value = ElementConverter.Read(ref reader, typeof(string), options);
                if (!string.IsNullOrEmpty(value)) { result.Add(value); }
            }

            return result;
        }

        public override void Write(Utf8JsonWriter writer, List<string> value, JsonSerializerOptions options)
        {
            writer.WriteStartArray();
            foreach (var item in value) { writer.WriteStringValue(item); }
            writer.WriteEndArray();
        }
    }
}
