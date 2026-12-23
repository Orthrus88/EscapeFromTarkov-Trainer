using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BepInEx.Unity.IL2CPP.Utils.Collections;
using EFT.InputSystem;
using EFT.Trainer.Features;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine.SceneManagement;

namespace EFT.Trainer;

public sealed class TrainerBehaviour(IntPtr pointer) : InputNode(pointer)
{
	internal static TrainerBehaviour? Instance { get; private set; }

	private Action[] _update = [];
	private Action[] _lateUpdate = [];
	private Action[] _gui = [];
	private bool _initialised;

	private void Update()
	{
		if (!_initialised)
		{
			if (!SceneManager.GetActiveScene().isLoaded)
				return;

			_initialised = true;
			Instance = this;
			var features = FeatureFactory.RegisterAllFeatures();
			var awake = BindCallbacks(features, "Awake");
			var start = BindCallbacks(features, "Start");
			_update = BindCallbacks(features, "Update");
			_lateUpdate = BindCallbacks(features, "LateUpdate");
			_gui = BindCallbacks(features, "OnGUI");

			Run(awake);
			Run(start);
			Spt5TrainerPlugin.TrainerLog?.LogInfo($"Initialised {features.Length} trainer features");
		}

		Run(_update);
	}

	private void LateUpdate() => Run(_lateUpdate);
	private void OnGUI() => Run(_gui);

	internal void StartFeatureCoroutine(IEnumerator routine) => StartCoroutine(routine.WrapToIl2Cpp());

	public override ETranslateResult TranslateCommand(ECommand command) =>
		FeatureFactory.GetFeature<Commands>()?.TranslateCommand(command) ?? ETranslateResult.Ignore;

	public override void TranslateAxes(ref Il2CppStructArray<float> axes)
	{
		if (FeatureFactory.GetFeature<Commands>() is { } commands)
			commands.TranslateAxes(ref axes);
	}

	public override ECursorResult ShouldLockCursor() =>
		FeatureFactory.GetFeature<Commands>()?.ShouldLockCursor() ?? ECursorResult.Ignore;

	private static Action[] BindCallbacks(IEnumerable<Feature> features, string callback)
	{
		const BindingFlags declaredMethods = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.DeclaredOnly;
		return features.Select(feature =>
		{
			for (var type = feature.GetType(); type != null; type = type.BaseType)
			{
				var method = type.GetMethod(callback, declaredMethods, binder: null, Type.EmptyTypes, modifiers: null);
				if (method == null)
					continue;
				if (method.ReturnType == typeof(void))
					return method.CreateDelegate<Action>(feature);
			}

			return null;
		}).OfType<Action>().ToArray();
	}

	private static void Run(Action[] callbacks)
	{
		for (var index = 0; index < callbacks.Length; index++)
		{
			var callback = callbacks[index];
			try
			{
				callback();
			}
			catch (Exception exception)
			{
				Spt5TrainerPlugin.TrainerLog?.LogError($"{callback.Target?.GetType().Name}.{callback.Method.Name}: {exception}");
				callbacks[index] = DoNothing;
			}
		}
	}

	private static void DoNothing() { }
}
