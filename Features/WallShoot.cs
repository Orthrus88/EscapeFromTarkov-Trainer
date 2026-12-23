using System.Diagnostics.CodeAnalysis;
using EFT.Ballistics;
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
internal class WallShoot : ToggleFeature
{
#if SPT5
	private sealed class PenetrationPatch : ModulePatch
	{
		protected override System.Reflection.MethodBase GetTargetMethod() =>
			AccessTools.Method(typeof(BallisticCollider), nameof(BallisticCollider.IsPenetrated), [typeof(Shot), typeof(Vector3)]);

		[PatchPrefix]
		private static bool Prefix(Shot shot, Vector3 hitPoint, BallisticCollider __instance, ref bool __result) =>
			IsPenetratedPrefix(shot, hitPoint, __instance, ref __result);
	}
#endif

	public override string Name => Strings.FeatureWallShootName;
	public override string Description => Strings.FeatureFeatureWallShootDescription;

#pragma warning disable IDE0060
	[UsedImplicitly]
	[SuppressMessage("ReSharper", "InconsistentNaming")]
	protected static bool IsPenetratedPrefix(Shot shot, Vector3 hitPoint, BallisticCollider __instance, ref bool __result)
	{
		var feature = FeatureFactory.GetFeature<WallShoot>();
		if (feature == null || !feature.Enabled)
			return true; // keep using original code, we are not enabled

		var player = shot.Player.iPlayer;
		if (player is not { IsYourPlayer: true })
			return true; // keep using original code for other players

		__result = true;
		__instance.PenetrationChance = 1.0f;
		__instance.PenetrationLevel = 0.0f;
		__instance.RicochetChance = 0.0f;
		__instance.FragmentationChance = 0.0f;
		__instance.TrajectoryDeviationChance = 0.0f;
		__instance.TrajectoryDeviation = 0.0f;

		return false; // don't call the original code
	}
#pragma warning restore IDE0060

	protected override void UpdateWhenEnabled()
	{
		var player = GameState.Current?.LocalPlayer;
		if (!player.IsValid())
			return;

#if SPT5
		EnablePatchesOnce(() => [new PenetrationPatch()]);
#else
		HarmonyPatchOnce(harmony =>
		{
			HarmonyPrefix(harmony, typeof(BallisticCollider), nameof(BallisticCollider.IsPenetrated), nameof(IsPenetratedPrefix));
		});
#endif
	}
}
