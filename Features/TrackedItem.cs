using EFT.Trainer.Configuration;
using JsonType;
#if SPT5
using System.Text.Json.Serialization;
#else
using Newtonsoft.Json;
#endif
using UnityEngine;

#nullable enable

namespace EFT.Trainer.Features;

internal class TrackedItem(string name, Color? color = null, ELootRarity? rarity = null)
{
	public const string MatchAll = "*";
	public string Name { get; set; } = name;

#if !SPT5
	[JsonConverter(typeof(ColorConverter))]
#endif
	public Color? Color { get; set; } = color;

	public ELootRarity? Rarity { get; set; } = rarity;

	[JsonIgnore]
	public bool IsMatchAll => Name == MatchAll;
}
