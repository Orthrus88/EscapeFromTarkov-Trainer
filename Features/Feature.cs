using System;
using System.Reflection;
using EFT.InputSystem;
using EFT.UI;
#if SPT5
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using System.Text.Json.Serialization;
#else
using Newtonsoft.Json;
#endif

#nullable enable

namespace EFT.Trainer.Features;

internal interface IFeature
{
	[JsonIgnore]
	public string Name { get; }
}

#if SPT5
internal abstract class Feature : IFeature
#else
internal abstract class Feature : InputNode, IFeature
#endif
{
	public abstract string Name { get; }
	public abstract string Description { get; }

#if SPT5
	private bool _patchesAttempted;

	protected void EnablePatchesOnce(Func<SPTushonka.Reflection.Patching.ModulePatch[]> createPatches)
	{
		if (_patchesAttempted)
			return;
		_patchesAttempted = true;
		foreach (var patch in createPatches())
		{
			try
			{
				patch.Enable();
			}
			catch (Exception exception)
			{
				Spt5TrainerPlugin.TrainerLog?.LogError($"{patch.GetType().Name}: {exception}");
			}
		}
	}
#else
	private string? _harmonyId = null;

	public void HarmonyPatchOnce(Action<HarmonyLib.Harmony> action)
	{
		if (_harmonyId != null) // this is faster than calling HarmonyLib.Harmony.HasAnyPatches(_harmonyId) for every Update
			return;

		_harmonyId = GetType().FullName;
		var harmony = new HarmonyLib.Harmony(_harmonyId);
		action(harmony);
	}

	public void HarmonyDispatch(HarmonyLib.Harmony harmony, Type originalType, string? originalMethod, string? newPrefixMethod, string? newPostfixMethod, Type[]? parameters = null)
	{
		MethodBase original = originalMethod == null
			? HarmonyLib.AccessTools.Constructor(originalType, parameters)
			: HarmonyLib.AccessTools.Method(originalType, originalMethod, parameters);

		if (original == null)
		{
			AddConsoleLog(string.Format(Properties.Strings.ErrorCannotFindOriginalMethodFormat, $"{originalType}.{originalMethod ?? "ctor"}").Red());
			return;
		}

		var prefix = GetTargetMethod(newPrefixMethod, Properties.Strings.ErrorCannotFindPrefixMethodFormat);
		var postfix = GetTargetMethod(newPostfixMethod, Properties.Strings.ErrorCannotFindPostfixMethodFormat);

		if (prefix != null && postfix != null)
			return;

		if (prefix == null && postfix == null)
			return;

		harmony.Patch(original, prefix: prefix, postfix: postfix);
#if DEBUG
		AddConsoleLog(string.Format(Properties.Strings.DebugPatchedMethodFormat, $"{originalType}.{originalMethod}", $"{GetType()}.{newPrefixMethod ?? newPostfixMethod}"));
#endif
	}

	private HarmonyLib.HarmonyMethod? GetTargetMethod(string? methodName, string errorFormat)
	{
		if (methodName == null)
			return null;

		var method = HarmonyLib.AccessTools.Method(GetType(), methodName);
		if (method == null)
			AddConsoleLog(string.Format(errorFormat, methodName).Red());

		return new HarmonyLib.HarmonyMethod(method);
	}

	public void HarmonyPrefix(HarmonyLib.Harmony harmony, Type originalType, string originalMethod, string newMethod, Type[]? parameters = null)
	{
		HarmonyDispatch(harmony, originalType, originalMethod, newPrefixMethod: newMethod, newPostfixMethod: null, parameters);
	}

	public void HarmonyConstructorPrefix(HarmonyLib.Harmony harmony, Type originalType, string newMethod, Type[]? parameters)
	{
		HarmonyDispatch(harmony, originalType, null, newPrefixMethod: newMethod, newPostfixMethod: null, parameters);
	}

	public void HarmonyPostfix(HarmonyLib.Harmony harmony, Type originalType, string originalMethod, string newMethod, Type[]? parameters = null)
	{
		HarmonyDispatch(harmony, originalType, originalMethod, newPrefixMethod: null, newPostfixMethod: newMethod, parameters);
	}
#endif

	protected void AddConsoleLog(string log)
	{
		if (PreloaderUI.Instantiated)
			ConsoleScreen.Log(log);
	}

#if EFT_LIVE 
	protected
#else
	public
#endif
#if SPT5
	virtual
#else
	override
#endif
	ETranslateResult TranslateCommand(ECommand command)
	{
		return ETranslateResult.Ignore;
	}

#if EFT_LIVE 
	protected
#else
	public
#endif
#if SPT5
	virtual void TranslateAxes(ref Il2CppStructArray<float> axes)
#else
	override void TranslateAxes(ref float[] axes)
#endif
	{
	}

#if EFT_LIVE 
	protected
#else
	public
#endif
#if SPT5
	virtual
#else
	override
#endif
	ECursorResult ShouldLockCursor()
	{
		return ECursorResult.Ignore;
	}
}
