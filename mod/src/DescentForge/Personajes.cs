using System;
using System.Collections.Generic;
using FFG.Core;
using FFG.D3;
using UnityEngine;

namespace DescentForge;

public static class Personajes
{
	private static readonly Dictionary<string, Sprite> _cache = new Dictionary<string, Sprite>();

	public static Sprite Retrato(string id)
	{
		if (string.IsNullOrEmpty(id))
		{
			return null;
		}
		if (_cache.TryGetValue(id, out var value))
		{
			return value;
		}
		Sprite val = null;
		try
		{
			StoryCharacterModel storyCharacter = UserCollectionManager.GetStoryCharacter(id, true);
			if ((UnityEngine.Object)(object)storyCharacter == (UnityEngine.Object)null)
			{
				Bootstrap.Log("personaje «" + id + "»: no lo tiene el jugador, va sin retrato");
			}
			else if (storyCharacter.IsVariableCharacter())
			{
				Bootstrap.Log("personaje «" + id + "» es variable; se ignora su retrato");
			}
			else
			{
				val = Cargar(storyCharacter);
			}
		}
		catch (Exception ex)
		{
			Bootstrap.Log("no puedo cargar el retrato de «" + id + "»: " + ex.Message);
		}
		_cache[id] = val;
		return val;
	}

	private static Sprite Cargar(StoryCharacterModel modelo)
	{
		//IL_0059: Unknown result type (might be due to invalid IL or missing references)
		//IL_0068: Unknown result type (might be due to invalid IL or missing references)
		AssetBundleLoader aBLoader = SingletonBehaviour<PersistentGameObject>.Instance.ABLoader;
		Sprite val = aBLoader.LoadAsset<Sprite>(modelo.TextureAssetPath);
		if ((UnityEngine.Object)(object)val != (UnityEngine.Object)null)
		{
			return val;
		}
		Texture val2 = aBLoader.LoadAsset<Texture>(modelo.TextureAssetPath);
		Texture2D val3 = (Texture2D)(object)((val2 is Texture2D) ? val2 : null);
		if ((UnityEngine.Object)(object)val3 == (UnityEngine.Object)null)
		{
			return null;
		}
		return Sprite.Create(val3, new Rect(0f, 0f, (float)((Texture)val3).width, (float)((Texture)val3).height), new Vector2(0.5f, 0.5f));
	}
}
