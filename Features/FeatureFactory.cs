using System;
using System.Linq;
using UnityEngine;

#nullable enable

namespace EFT.Trainer.Features;

internal static class FeatureFactory
{
#if SPT5
	private static Feature[] _features = [];
#else
	private static GameObject? _gameObject = null;
#endif
	private static readonly Lazy<Type[]> _types = new(() => [.. typeof(FeatureFactory)
		.Assembly
		.GetTypes()
		.Where(t => t.IsSubclassOf(typeof(Feature)) && !t.IsAbstract)]);

#if SPT5
	public static Feature[] RegisterAllFeatures()
	{
		_features = [.. GetAllFeatureTypes().Select(type => (Feature)Activator.CreateInstance(type, nonPublic: true)!)];
		return _features;
	}
#else
	public static Feature[] RegisterAllFeatures(GameObject gameObject)
	{
		_gameObject = gameObject;

		return [.. GetAllFeatureTypes()
			.Select(gameObject.GetOrAddComponent)
			.OfType<Feature>()];
	}
#endif

	public static Type[] GetAllFeatureTypes()
	{
		return _types.Value;
	}

	public static T? GetFeature<T>() where T : Feature
	{
		return GetAllFeatures()
			.OfType<T>()
			.FirstOrDefault();
	}

	public static Feature[] GetAllFeatures()
	{
#if SPT5
		return _features;
#else
		if (_gameObject == null)
			return [];

		return [.. GetAllFeatureTypes()
			.Select(_gameObject.GetComponent)
			.OfType<Feature>()];
#endif
	}

	public static ToggleFeature[] GetAllToggleableFeatures()
	{
		return [.. GetAllFeatures().OfType<ToggleFeature>()];
	}
}
