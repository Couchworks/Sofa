using System.Text.Json;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Sofa.Execution.Data;

public static class KeptAsJson
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public static ValueConverter<T?, string?> Converter<T>() where T : class =>
        new(value => value == null ? null : JsonSerializer.Serialize(value, Json),
            json => json == null ? null : JsonSerializer.Deserialize<T>(json, Json));

    public static ValueComparer<T?> Comparer<T>() where T : class =>
        new((left, right) => JsonSerializer.Serialize(left, Json) == JsonSerializer.Serialize(right, Json),
            value => JsonSerializer.Serialize(value, Json).GetHashCode(StringComparison.Ordinal),
            value => value == null ? null : JsonSerializer.Deserialize<T>(JsonSerializer.Serialize(value, Json), Json));
}
