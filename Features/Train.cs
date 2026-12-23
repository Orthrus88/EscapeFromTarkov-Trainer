using System;
using EFT.MovingPlatforms;
using EFT.Trainer.Properties;
using JetBrains.Annotations;
using UnityEngine;

#nullable enable

namespace EFT.Trainer.Features;

[UsedImplicitly]
internal class Train : TriggerFeature
{
	public override string Name => Strings.FeatureTrainName;
	public override string Description => Strings.FeatureTrainDescription;

	public override KeyCode Key { get; set; } = KeyCode.None;

	protected override void UpdateOnceWhenTriggered()
	{
		var locomotive = UnityEngine.Object.FindObjectOfType<Locomotive>();
		if (locomotive == null)
			return;

#if SPT5
		locomotive.Init(Il2CppSystem.DateTime.UtcNow);
#else
		locomotive.Init(DateTime.UtcNow);
#endif
	}
}
