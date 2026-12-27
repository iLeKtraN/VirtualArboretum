using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using VirtualArboretum.Plant.Core.Life;

namespace VirtualArboretum.Plant.Core.State;

/// <summary>
/// Writes numbers as plain decimals. The default writes 0.000001 as 1E-06, and only plain decimals were shown to
/// come back unchanged from SQL Server's json type (ADR 0015, Decision 3).
/// </summary>
internal sealed class PlainDecimalConverter : JsonConverter<double>
{
    public override double Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        reader.TokenType == JsonTokenType.Number ? reader.GetDouble() : throw new JsonException("Expected a number.");

    public override void Write(Utf8JsonWriter writer, double value, JsonSerializerOptions options) =>
        writer.WriteNumberValue((decimal)value);
}

/// <summary>World time as UTC with milliseconds and Z, in that one spelling.</summary>
internal sealed class WorldTimeConverter : JsonConverter<DateTimeOffset>
{
    private const string Format = "yyyy-MM-dd'T'HH:mm:ss.fff'Z'";

    public override DateTimeOffset Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        reader.TokenType == JsonTokenType.String
        && DateTimeOffset.TryParseExact(reader.GetString(), Format, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var time)
            ? time
            : throw new JsonException("Expected a UTC time such as 2026-12-20T14:00:00.000Z.");

    public override void Write(Utf8JsonWriter writer, DateTimeOffset value, JsonSerializerOptions options) =>
        writer.WriteStringValue(value.ToString(Format, CultureInfo.InvariantCulture));
}

/// <summary>An enum stored as a fixed code. Unlike the built-in converter, it refuses other cases and numbers.</summary>
internal abstract class CodeConverter<T>(params (T Value, string Code)[] codes) : JsonConverter<T>
    where T : struct, Enum
{
    public override T Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        TryFromCode(reader.TokenType == JsonTokenType.String ? reader.GetString() : null, out var value)
            ? value
            : throw new JsonException($"Unknown {typeof(T).Name} code.");

    public override void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options) =>
        writer.WriteStringValue(ToCode(value));

    public bool TryFromCode(string? text, out T value)
    {
        foreach (var entry in codes)
        {
            if (entry.Code == text)
            {
                value = entry.Value;
                return true;
            }
        }

        value = default;
        return false;
    }

    public string ToCode(T value) => codes.First(entry => EqualityComparer<T>.Default.Equals(entry.Value, value)).Code;
}

internal sealed class ConditionBandConverter() : CodeConverter<ConditionBand>(
    (ConditionBand.Healthy, "healthy"),
    (ConditionBand.Stressed, "stressed"),
    (ConditionBand.Wilting, "wilting"),
    (ConditionBand.Dying, "dying"));

internal sealed class DormancyReasonConverter() : CodeConverter<DormancyReason>(
    (DormancyReason.Drought, "drought"),
    (DormancyReason.Winter, "winter"));

internal sealed class LifeStageConverter() : CodeConverter<LifeStage>(
    (LifeStage.Seed, "seed"),
    (LifeStage.Seedling, "seedling"),
    (LifeStage.Vegetative, "vegetative"),
    (LifeStage.Flowering, "flowering"),
    (LifeStage.Seeding, "seeding"),
    (LifeStage.Senescent, "senescent"));
