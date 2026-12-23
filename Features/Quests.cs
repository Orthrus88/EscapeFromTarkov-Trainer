using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using Comfort.Common;
using EFT.Counters;
using EFT.Interactive;
using EFT.Quests;
using EFT.Trainer.Configuration;
using EFT.Trainer.Extensions;
using EFT.Trainer.Properties;
using JetBrains.Annotations;
using UnityEngine;
using UnityEngine.SceneManagement;
#if SPT5
using QuestDataClass = EFT.Quests.QuestStatusData;
#endif

#nullable enable

namespace EFT.Trainer.Features;

[UsedImplicitly]
internal class Quests : PointOfInterests
{
	public override string Name => Strings.FeatureQuestsName;
	public override string Description => Strings.FeatureQuestsDescription;

	[ConfigurationProperty]
	public Color Color { get; set; } = Color.magenta;

	public override float CacheTimeInSec { get; set; } = 5f;
	public override bool Enabled { get; set; } = false;
	public override Color GroupingColor => Color;

	private readonly ConcurrentDictionary<string, ExperienceTrigger[]> _experienceTriggerCache = [];
	private readonly ConcurrentDictionary<string, PlaceItemTrigger[]> _placeItemTriggerCache = [];
#if SPT5
	private GameWorld? _cachedWorld;
	private static readonly System.Lazy<Il2CppSystem.Object> TriggerVisitedTag = new(() =>
		Il2CppSystem.Enum.Parse(Il2CppInterop.Runtime.Il2CppType.Of<CounterTag>(), nameof(CounterTag.TriggerVisited)));
#else
	private static bool _refreshLookupTables = true;

#pragma warning disable IDE0060
	[UsedImplicitly]
	protected static void OnConditionChangedHandlerPostfix(Quest conditional)
	{
		_refreshLookupTables = true;
	}
#pragma warning restore IDE0060
#endif

	public override void RefreshData(List<PointOfInterest> data)
	{
		var world = Singleton<GameWorld>.Instance;
		if (world == null)
			return;

		var player = GameState.Current?.LocalPlayer;
		if (!player.IsValid())
			return;

		var camera = GameState.Current?.Camera;
		if (camera == null)
			return;

		var profile = player.Profile;
		if (profile == null)
			return;

		var scene = SceneManager.GetActiveScene();
		if (!scene.isLoaded)
			return;

		var startedQuests = profile.QuestsData
			.Where(q => q.Status is EQuestStatus.Started && q.Template != null)
			.ToArray();

		if (!startedQuests.Any())
			return;

#if SPT5
		if (_cachedWorld != world)
#else
		if (_refreshLookupTables)
#endif
		{
			_experienceTriggerCache.Clear();
			_placeItemTriggerCache.Clear();

#if SPT5
			_cachedWorld = world;
#else
			_refreshLookupTables = false;
#endif
		}

		RefreshPlaceOrRepairItemLocations(scene, startedQuests, profile, data);
		RefreshVisitPlaceLocations(scene, startedQuests, profile, data);
		RefreshFindItemLocations(startedQuests, world, data);
	}

	private void RefreshVisitPlaceLocations(Scene scene, QuestDataClass[] startedQuests, Profile profile, List<PointOfInterest> records)
	{
		if (!_experienceTriggerCache.TryGetValue(scene.name, out var triggers))
		{
			triggers = UnityEngine.Object.FindObjectsOfType<ExperienceTrigger>();
			if (triggers.Length > 0)
				_experienceTriggerCache[scene.name] = triggers;
		}

		foreach (var quest in startedQuests)
		{
			var conditions = quest.Template!.Conditions[EQuestStatus.AvailableForFinish].OfType<ConditionCounterCreator>().ToArray();
			foreach (var condition in conditions)
			{
				if (quest.CompletedConditions.Contains(condition.id))
					continue;

				foreach (var cvp in condition.Conditions.OfType<ConditionVisitPlace>())
				{
					var trigger = triggers.FirstOrDefault(t => t.Id == cvp.target);
					if (trigger == null)
						continue;

#if SPT5
					var visited = profile.Stats.Eft.OverallCounters.GetInt(TriggerVisitedTag.Value, trigger.Id) > 0;
#else
					var visited = profile.Stats.Eft.OverallCounters.GetInt(CounterTag.TriggerVisited, trigger.Id) > 0;
#endif
					if (visited)
						continue;

					var position = trigger.transform.position;
					AddQuestRecord(records, condition, quest, position);
					break;
				}
			}
		}
	}

	private void RefreshFindItemLocations(QuestDataClass[] startedQuests, GameWorld world, List<PointOfInterest> records)
	{
		var lootItems = world.LootItems;

		for (var i = 0; i < lootItems.Count; i++)
		{
			var lootItem = lootItems.GetByIndex(i);
			if (!lootItem.IsValid())
				continue;

			if (!lootItem.Item.QuestItem)
				continue;

			foreach (var quest in startedQuests)
			{
				foreach (var condition in quest.Template!.Conditions[EQuestStatus.AvailableForFinish].OfType<ConditionFindItem>())
				{
					if (!condition.target.Contains(lootItem.Item.TemplateId.ToString()) || quest.CompletedConditions.Contains(condition.id))
						continue;

					var position = lootItem.transform.position;
					AddQuestRecord(records, condition, quest, position);
				}
			}
		}
	}

	private void RefreshPlaceOrRepairItemLocations(Scene scene, QuestDataClass[] startedQuests, Profile profile, List<PointOfInterest> records)
	{
		var allPlayerItems = profile
			.Inventory
			.GetPlayerItems()
			.ToArray();

		if (!_placeItemTriggerCache.TryGetValue(scene.name, out var triggers))
		{
			triggers = UnityEngine.Object.FindObjectsOfType<PlaceItemTrigger>();
			if (triggers.Length > 0)
				_placeItemTriggerCache[scene.name] = triggers;
		}

		foreach (var quest in startedQuests)
		{
			var conditions = quest.Template!.Conditions[EQuestStatus.AvailableForFinish].OfType<ConditionZone>().ToArray();
			foreach (var condition in conditions)
			{
				if (quest.CompletedConditions.Contains(condition.id))
					continue;

				var result = allPlayerItems.FirstOrDefault(x => condition.target.Contains(x.TemplateId.ToString()));
				if (result == null)
					continue;

#if SPT5
				var trigger = System.Array.Find(triggers, t => t != null && condition.ContainsZone(t.Id));
#else
				var trigger = triggers.FirstOrDefault(t => t.Id == condition.zoneId);
#endif
				if (trigger == null)
					continue;

				var position = trigger.transform.position;
				AddQuestRecord(records, condition, quest, position);
				break;
			}
		}
	}

	private void AddQuestRecord(List<PointOfInterest> records, Condition condition, QuestDataClass quest, Vector3 position)
	{
		var poi = Pool.Get();
		poi.Name = string.Format(Strings.FeatureQuestsFormat, condition.FormattedDescription, quest.Template!.Name);
		poi.Position = position;
		poi.Color = Color;
		poi.Owner = null;

		records.Add(poi);
	}

#if !SPT5
	protected override void UpdateWhenEnabled()
	{
		HarmonyPatchOnce(harmony =>
		{
			HarmonyPostfix(harmony, typeof(QuestController), nameof(QuestController.OnConditionChangedHandler), nameof(OnConditionChangedHandlerPostfix));
		});
	}
#endif
}
