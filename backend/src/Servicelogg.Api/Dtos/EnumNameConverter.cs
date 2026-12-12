using System.Text.Json;
using System.Text.Json.Serialization;

namespace Servicelogg.Api.Dtos;

// Reads an enum only from exactly one of its names and writes it as its name. JsonStringEnumConverter also reads a
// list like "Cabin, Other" as flags. Cabin is 0, so the list becomes Other, a value that exists, and EnumDataType
// cannot see that the client sent two categories (#37, #74).
public sealed class EnumNameConverter : JsonConverterFactory
{
    public override bool CanConvert(Type typeToConvert) => typeToConvert.IsEnum;

    public override JsonConverter CreateConverter(Type typeToConvert, JsonSerializerOptions options) =>
        (JsonConverter)Activator.CreateInstance(typeof(NameConverter<>).MakeGenericType(typeToConvert))!;

    private sealed class NameConverter<T> : JsonConverter<T>
        where T : struct, Enum
    {
        // A number, an unknown name and a list all throw, and MVC answers 400 with the field.
        public override T Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
            reader.TokenType == JsonTokenType.String
            && reader.GetString() is { } name
            && Enum.GetNames<T>().Contains(name, StringComparer.Ordinal)
                ? Enum.Parse<T>(name)
                : throw new JsonException();

        public override void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options) =>
            writer.WriteStringValue(value.ToString());
    }
}
