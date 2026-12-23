global using ETranslateResult = EFT.InputSystem.InputNode.ETranslateResult;

using BepInEx;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;

namespace EFT.Trainer;

[BepInPlugin("com.SPT.efttrainer", "SPT.EftTrainer", "2.0.0")]
[BepInDependency("com.sptushonka.core")]
public sealed class Spt5TrainerPlugin : BasePlugin
{
	internal static ManualLogSource? TrainerLog { get; private set; }

	public override void Load()
	{
		TrainerLog = Log;
		AddComponent<TrainerBehaviour>();
	}
}

