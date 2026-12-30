using System;
using System.Collections.Generic;
using FFG.Core;
using FFG.D3;
using FFG.D3.UI;
using UnityEngine;

namespace DescentForge;

public static class Fichas
{
	private static float _proxima;

	public static void Latido()
	{
		if (Time.unscaledTime < _proxima)
		{
			return;
		}
		_proxima = Time.unscaledTime + 1f;
		try
		{
			if (!Guion.EnMarcha || !SingletonBehaviour<GameData>.IsInitialized || !SingletonBehaviour<UIGame>.IsInitialized)
			{
				return;
			}
			PersistentGameObject instance = SingletonBehaviour<PersistentGameObject>.Instance;
			if (((instance != null) ? instance.ProcessStack : null) == null || instance.ProcessStack.IsProcessing)
			{
				return;
			}
			List<SerializedEnemy> list = SingletonBehaviour<GameData>.Instance.Data?.Enemies;
			UIEnemyMenu enemyMenu = SingletonBehaviour<UIGame>.Instance.EnemyMenu;
			if (list != null && enemyMenu?.MiniTabs != null && list.Count != enemyMenu.MiniTabs.Count)
			{
				Bootstrap.Log($"fichas de enemigo desalineadas: {list.Count} en la lista y {enemyMenu.MiniTabs.Count} " + "fichas; se realinean como tras un deshacer del juego");
				enemyMenu.SyncTo(list);
				if (SingletonBehaviour<EnemyView>.IsInitialized)
				{
					SingletonBehaviour<EnemyView>.Instance.SyncTo(list);
				}
			}
		}
		catch (Exception ex)
		{
			Bootstrap.Log("realineando fichas de enemigo: " + ex.Message);
		}
	}
}
