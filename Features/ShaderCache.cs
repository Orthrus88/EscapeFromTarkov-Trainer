using System.Collections.Generic;
using JetBrains.Annotations;
using UnityEngine;

#nullable enable

namespace EFT.Trainer.Features;

internal class ShaderCache : MonoBehaviour
{
#if SPT5
	public ShaderCache(System.IntPtr pointer) : base(pointer) { }
#endif

	public Dictionary<Renderer, Shader?> Cache { get; } = [];

	[UsedImplicitly]
	public void OnDestroy()
	{
		Cache.Clear();
	}
}
