using System.Diagnostics.CodeAnalysis;
using EFT.Trainer.Extensions;
using EFT.Trainer.Properties;
using JetBrains.Annotations;
using UnityEngine;

#nullable enable

#if SPT5
using HarmonyLib;
using SPTushonka.Reflection.Patching;
#endif

namespace EFT.Trainer.Features;

[UsedImplicitly]
internal class Ghost : ToggleFeature
{
#if SPT5
	private sealed class LookEnemyPatch : ModulePatch
	{
		protected override System.Reflection.MethodBase GetTargetMethod() =>
			AccessTools.Method(typeof(EnemyInfo), nameof(EnemyInfo.CheckLookEnemy));

		[PatchPrefix]
		private static bool Prefix(EnemyInfo __instance) =>
			CheckLookEnemy(__instance);
	}
#endif

	public override string Name => Strings.FeatureGhostName;
	public override string Description => Strings.FeatureGhostDescription;

	public override bool Enabled { get; set; } = false;

	[UsedImplicitly]
	[SuppressMessage("ReSharper", "InconsistentNaming")]
	private static bool CheckLookEnemy(EnemyInfo __instance)
	{
		var feature = FeatureFactory.GetFeature<Ghost>();
		if (feature == null || !feature.Enabled)
			return true; // keep using original code, we are not enabled

		if (__instance.Person is not { IsYourPlayer: true })
			return true; // use original code

		var groupInfo = __instance.GroupInfo;
		groupInfo.Clear();
		groupInfo.IsHaveSeen = false;
		groupInfo.EnemyLastPosition = Vector3.zero;
		groupInfo.EnemyLastVisiblePosition = Vector3.zero;
#if !SPT5
		groupInfo.EnemyWeaponRootLastPos = Vector3.zero;
#endif
		groupInfo.EnemyLastSeenTimeSense = 0f;
		groupInfo.EnemyLastSeenTimeReal = 0f;

		var memory = __instance.Owner.Memory;
		memory.GoalTarget.Clear();
		memory.GoalEnemy = null;
		memory.LastEnemy = null;

		__instance.SetVisible(false);
		__instance.SetCanShoot(false);
		__instance.SetIgnoreState();

		return false; // skip the original code
	}

	protected override void UpdateWhenEnabled()
	{
		var player = GameState.Current?.LocalPlayer;
		if (!player.IsValid())
			return;

#if SPT5
		EnablePatchesOnce(() => [new LookEnemyPatch()]);
#else
		HarmonyPatchOnce(harmony =>
		{
			HarmonyPrefix(harmony, typeof(EnemyInfo), nameof(EnemyInfo.CheckLookEnemy), nameof(CheckLookEnemy));
		});
#endif
	}
}
