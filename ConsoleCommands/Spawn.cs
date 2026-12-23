using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Comfort.Common;
using Diz.Utils;
using EFT.CameraControl;
using EFT.InventoryLogic;
using EFT.Trainer.Extensions;
using EFT.Trainer.Features;
using EFT.Trainer.Properties;
using JetBrains.Annotations;
using Random = UnityEngine.Random;

#nullable enable

namespace EFT.Trainer.ConsoleCommands;

[UsedImplicitly]
internal class Spawn : BaseTemplateCommand
{
	public override string Name => Strings.CommandSpawn;

	public override void Execute(Match match)
	{
		var matchGroup = match.Groups[ValueGroup];
		if (matchGroup is not { Success: true })
			return;

		var player = GameState.Current?.LocalPlayer;
		if (player == null)
			return;

		var search = matchGroup.Value;
		var templates = TemplateHelper.FindTemplates(search);

		switch (templates.Length)
		{
			case 0:
				AddConsoleLog(Strings.ErrorNoTemplateFound.Red());
				return;
			case > 1:
				foreach (var template in templates)
					AddConsoleLog(string.Format(Strings.CommandTemplateEnumerateFormat, template._id, template.ShortNameLocalizationKey.Localized().Green(), template.NameLocalizationKey.Localized()));

				AddConsoleLog(string.Format(Strings.ErrorTooManyTemplatesFormat, templates.Length.ToString().Cyan()));
				return;
		}

		var tpl = templates[0];
		SpawnTemplate(tpl, player, this);
	}

	internal static void SpawnTemplate(string template, Player player, ConsoleCommand command, Func<ItemTemplate, bool> filter)
	{
		var result = TemplateHelper.FindTemplates(template)
			.FirstOrDefault(filter);

		if (result == null)
			return;

		SpawnTemplate(result, player, command);
	}

	private static void SpawnTemplate(ItemTemplate template, Player player, ConsoleCommand command)
	{
		var poolManager = Singleton<ObjectsFactory>.Instance;

#if SPT5
		var resources = new Il2CppSystem.Collections.Generic.List<ResourceKey>();
		foreach (var resource in template.AllResources)
			resources.Add(resource);
		var load = poolManager.LoadBundlesAndCreatePools(ObjectsFactory.PoolsCategory.Raid,
			ObjectsFactory.AssemblyType.Online, resources, Diz.Jobs.JobYieldPriority.Immediate, null, Il2CppSystem.Threading.CancellationToken.None);
		TrainerBehaviour.Instance?.StartFeatureCoroutine(SpawnWhenLoaded(load, template, player, command, poolManager));
#else
		poolManager
			.LoadBundlesAndCreatePools(ObjectsFactory.PoolsCategory.Raid, ObjectsFactory.AssemblyType.Online, [.. template.AllResources], Diz.Jobs.JobYieldPriority.Immediate, null, CancellationToken.None)
			.ContinueWith(task =>
			{
				AsyncWorker.RunInMainTread(delegate
				{
					if (task.IsFaulted)
					{
						command.AddConsoleLog(Strings.ErrorFailedToLoadItemBundle.Red());
					}
					else
					{
						var itemFactory = Singleton<ItemFactory>.Instance;
						var item = itemFactory.CreateItem(MongoID.Generate(), template._id, null);
						if (item == null)
						{
							command.AddConsoleLog(Strings.ErrorFailedToCreateItem.Red());
						}
						else
						{
							_ = new ItemController(item, item.Id, item.ShortName, false, EOwnerType.Trader);
							var go = poolManager.CreateLootPrefab(item, ECameraType.Default, player);

							go.SetActive(value: true);
							var lootItem = Singleton<GameWorld>.Instance.CreateLootWithRigidbody(go, item, item.ShortName, randomRotation: false, null, out _, true);

							var transform = player.Transform;
							var position = transform.position
										   + transform.right * Random.Range(-1f, 1f)
										   + transform.forward * 2f
										   + transform.up * 0.5f;

							lootItem.transform.SetPositionAndRotation(position, transform.rotation);
							lootItem.LastOwner = player;

							// setup after loot item is created, else we are hitting issues with weapon
							SetupItem(itemFactory, item);
						}
					}
				});

				return Task.CompletedTask;
			});
#endif
	}

#if SPT5
	private static System.Collections.IEnumerator SpawnWhenLoaded(Il2CppSystem.Threading.Tasks.Task load, ItemTemplate template, Player player, ConsoleCommand command, ObjectsFactory poolManager)
	{
		while (!load.IsCompleted)
			yield return null;
		if (load.IsFaulted || load.IsCanceled)
		{
			command.AddConsoleLog(Strings.ErrorFailedToLoadItemBundle.Red());
			yield break;
		}

		var world = Singleton<GameWorld>.Instance;
		if (world == null || !player.IsValid() || world.MainPlayer != player)
			yield break;

		var itemFactory = Singleton<ItemFactory>.Instance;
		var item = itemFactory.CreateItem(MongoID.Generate(), template._id, null);
		if (item == null)
		{
			command.AddConsoleLog(Strings.ErrorFailedToCreateItem.Red());
			yield break;
		}

		_ = new ItemController(item, item.Id, item.ShortName, false, EOwnerType.Trader);
		var prefab = poolManager.CreateLootPrefab(item, ECameraType.Default, player);
		prefab.SetActive(true);
		var loot = world.CreateLootWithRigidbody(prefab, item, item.ShortName, randomRotation: false, null, out _, true);
		var playerTransform = player.Transform;
		var position = playerTransform.position + playerTransform.right * Random.Range(-1f, 1f)
			+ playerTransform.forward * 2f + playerTransform.up * 0.5f;
		loot.transform.SetPositionAndRotation(position, playerTransform.rotation);
		loot.LastOwner = player;
		SetupItem(itemFactory, item);
	}
#endif

	private static void SetupItem(ItemFactory itemFactory, Item item)
	{
		item.SpawnedInSession = true; // found in raid

		if (item.TryGetItemComponent<DogtagComponent>(out var dogtag))
		{
			dogtag.AccountId = Random.Range(0, int.MaxValue).ToString();
			dogtag.ProfileId = Random.Range(0, int.MaxValue).ToString();
			dogtag.Nickname = $"Rambo{Random.Range(1, 256)}";
#if SPT5
			var sides = Enum.GetValues<EPlayerSide>();
			dogtag.Side = sides[Random.Range(0, sides.Length)];
#else
			dogtag.Side = Enum.GetValues(typeof(EPlayerSide)).Cast<EPlayerSide>().Random();
#endif
			dogtag.Level = Random.Range(1, 69);
#if SPT5
			dogtag.Time = Il2CppSystem.DateTime.Now;
#else
			dogtag.Time = DateTime.Now;
#endif
			dogtag.Status = "died";
			dogtag.KillerAccountId = Random.Range(0, int.MaxValue).ToString();
			dogtag.KillerProfileId = Random.Range(0, int.MaxValue).ToString();
			dogtag.KillerName = "";
			dogtag.WeaponName = "";
		}

		if (item.TryGetItemComponent<ArmorHolderComponent>(out var armorHolder))
			FillSlots(itemFactory, armorHolder.ArmorSlots);

		if (item.TryGetItemComponent<RepairableComponent>(out var repairable))
		{
			repairable.MaxDurability = repairable.TemplateDurability;
			repairable.Durability = repairable.MaxDurability;
		}

		if (item is CompoundItem compound)
			FillSlots(itemFactory, compound.AllSlots);

		if (item is IAmmoContainer container) // AmmoBox or Magazine
			FillStackSlot(itemFactory, container.Cartridges);
	}

	private static void FillSlots(ItemFactory itemFactory, IEnumerable<Slot> slots)
	{
		foreach (var slot in slots)
		{
			if (slot.Items.Any())
				continue;

			var filter = slot
				.Filters.FirstOrDefault()?
#if SPT5
				.Filter;
			if (filter == null || filter.Length == 0)
				continue;
			var item = itemFactory.CreateItem(MongoID.Generate(), filter[Random.Range(0, filter.Length)], null);
#else
				.Filter.Random();

			if (filter == null)
				continue;

			var item = itemFactory.CreateItem(MongoID.Generate(), filter, null);
#endif
			SetupItem(itemFactory, item);

			slot.AddWithoutRestrictions(item);
		}
	}

	private static void FillStackSlot(ItemFactory itemFactory, StackSlot slot)
	{
		var filter = slot
			.Filters.FirstOrDefault()?
#if SPT5
			.Filter;
		if (filter == null || filter.Length == 0)
			return;
		var template = filter[Random.Range(0, filter.Length)];
#else
			.Filter.Random();

		if (filter == null)
			return;
		var template = filter;
#endif

		while (slot.Count < slot.MaxCount)
		{
			var item = itemFactory.CreateItem(MongoID.Generate(), template, null);
			slot.Add(item, false);
		}
	}
}
