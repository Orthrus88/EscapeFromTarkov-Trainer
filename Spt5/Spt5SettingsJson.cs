using System;
using System.Text.Json;
using System.Text.Json.Serialization;
using EFT.Trainer.Features;
using JsonType;
using UnityEngine;

namespace EFT.Trainer.Configuration;

internal static class Spt5SettingsJson
{
	private static readonly JsonSerializerOptions Compact = CreateOptions(false);
	private static readonly JsonSerializerOptions Indented = CreateOptions(true);

	public static object? Read(string value, Type type) => JsonSerializer.Deserialize(value, type, Compact);
	public static string Write(object? value, bool indented) => JsonSerializer.Serialize(value, indented ? Indented : Compact);

	private static JsonSerializerOptions CreateOptions(bool indented) => new()
	{
		WriteIndented = indented,
		PropertyNameCaseInsensitive = true,
		NumberHandling = JsonNumberHandling.AllowReadingFromString | JsonNumberHandling.AllowNamedFloatingPointLiterals,
		Converters = { new JsonStringEnumConverter<KeyCode>(), new RgbaConverter(), new TrackedItemJsonConverter() }
	};

	private sealed class RgbaConverter : JsonConverter<Color>
	{
		public override Color Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
		{
			var rgba = JsonSerializer.Deserialize<float[]>(ref reader, options);
			if (rgba is not { Length: 4 })
				throw new JsonException("A trainer color must contain four RGBA values.");

			return new Color(rgba[0], rgba[1], rgba[2], rgba[3]);
		}

		public override void Write(Utf8JsonWriter writer, Color value, JsonSerializerOptions options) =>
			JsonSerializer.Serialize(writer, new[] { value.r, value.g, value.b, value.a }, options);
	}

	private sealed class TrackedItemJsonConverter : JsonConverter<TrackedItem>
	{
		private readonly record struct TrackedItemEntry(string Name, Color? Color, ELootRarity? Rarity);

		public override TrackedItem Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
		{
			if (reader.TokenType == JsonTokenType.String)
				return new TrackedItem(reader.GetString()!);

			var item = JsonSerializer.Deserialize<TrackedItemEntry>(ref reader, options);
			if (item.Name == null)
				throw new JsonException("A tracked item requires a name.");

			var color = item.Color is { r: 0f, g: 0f, b: 0f, a: 0f } ? null : item.Color;
			return new TrackedItem(item.Name, color, item.Rarity);
		}

		public override void Write(Utf8JsonWriter writer, TrackedItem value, JsonSerializerOptions options)
		{
			if (value.Color == null && value.Rarity == null)
			{
				writer.WriteStringValue(value.Name);
				return;
			}

			JsonSerializer.Serialize(writer, new TrackedItemEntry(value.Name, value.Color, value.Rarity), options);
		}
	}
}
