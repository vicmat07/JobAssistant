using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace JobAssistant.Infrastructure.Persistence;

/// <summary>
/// Stores an immutable value as a JSON column. Changes are only detected when the whole value is replaced.
/// </summary>
internal class JsonValueConverter<T>() : ValueConverter<T, string>(
    value => JsonSerializer.Serialize(value, JsonColumn.Options),
    json => JsonSerializer.Deserialize<T>(json, JsonColumn.Options)!);

internal static class JsonColumn
{
    public static readonly JsonSerializerOptions Options = new()
    {
        Converters = { new JsonStringEnumConverter() }
    };
}
