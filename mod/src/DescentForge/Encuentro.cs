using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using FFG.Core;
using FFG.D3;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DescentForge;

public static class Encuentro
{
	private static readonly string[] BASES = new string[4] { "OBSTACLE_COURSE", "DEVELOPER_ENEMY_TOOL", "SIDE_QUEST_1", "SIDE_QUEST_2" };

	private const int RANURA_PRUEBAS = 0;

	private const int MIN_HEROES = 2;

	private const int MAX_HEROES = 4;

	private static string _escenaVolcada;

	public static string Lanzar(Dmap m, MonoBehaviour anfitrion)
	{
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_002b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0031: Expected Obj, but got Unknown
		//IL_00cb: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d0: Unknown result type (might be due to invalid IL or missing references)
		//IL_017b: Unknown result type (might be due to invalid IL or missing references)
		QuestModel val = EscenaBase(m);
		if ((UnityEngine.Object)(object)val == (UnityEngine.Object)null)
		{
			return Textos.T("sin_escena_base");
		}
		SerializedGame val2 = new SerializedGame(ActExtensions.AsCampaignId(((ModelBase)val).Act));
		val2.Initialize();
		val2.UnavailableHeroes.Clear();
		List<SerializedPlayer> list = Heroes(m, val2);
		if (list.Count < 2)
		{
			return Textos.T("faltan_heroes", list.Count);
		}
		foreach (SerializedPlayer item in list)
		{
			val2.ActivePlayers.Add(item);
		}
		val2.QuestId = ((ModelBase)val).Id;
		val2.EncounterIndex = 0;
		val2.PartyName = "DescentForge";
		val2.GameDifficulty = Dificultad(m);
		SaveLoadController instance = SingletonBehaviour<SaveLoadController>.Instance;
		SingletonBehaviour<GameData>.Instance.CurrentSaveIndex = 0;
		if (instance.GetExistingIndexes(false).Contains(0))
		{
			instance.DeleteSaveSlot(0);
		}
		Bootstrap.Log("lanzando «" + m.NombreVisible + "» sobre la escena de " + ((ModelBase)val).Id + " " + string.Format("con {0} héroes ({1}), ", list.Count, string.Join(", ", list.Select((SerializedPlayer h) => ((ModelBase)h.Model).Id))) + $"dificultad {val2.GameDifficulty}");
		SingletonBehaviour<LevelLoader>.Instance.LoadLevel(val, val2, true, false);
		Musica.Parar();
		anfitrion.StartCoroutine(Preparar(m, anfitrion));
		return null;
	}

	public static IEnumerator Preparar(Dmap m, MonoBehaviour anfitrion)
	{
		Partida.VaAMontarse(m);
		GuionBase.Callar();
		yield return anfitrion.StartCoroutine(Seguro("tablero", Tablero.Montar(m)));
		if (!Tablero.Montado)
		{
			Bootstrap.Log("AVISO: el tablero del mapa no se ha puesto, así que no se monta nada más encima. Suele ser que el juego se quedó esperando un clic y el encuentro no llegó a empezar; vuelve a lanzar el mapa.");
			Conversacion.Aviso(Textos.T("sin_tablero"), null);
			yield break;
		}
		// v0.1.14C.013: In standalone mode, select heroes then show tiles before placing objects
		if (!Campana.JugandoUnDestino && !AutoPrueba.Activa)
		{
			yield return anfitrion.StartCoroutine(Seguro("reparto", Reparto.Elegir(m)));
		}
		yield return anfitrion.StartCoroutine(Tablero.SoltarUnaAUna());
		Partida.VaAPoblarse();
		Bootstrap.Log("[029] encuentro: suelto el tablero; voy con objetos");
		Enemigos.RellenarNombresDelCatalogo();
		yield return anfitrion.StartCoroutine(Seguro("objetos", Objetos.Poner(m)));
		Bootstrap.Log("[029] encuentro: objetos terminados; sigo con salidas");
		yield return anfitrion.StartCoroutine(Seguro("salidas", Salidas.Señalar(m)));
		Bootstrap.Log("[029] encuentro: salidas listas; voy con enemigos");
		yield return anfitrion.StartCoroutine(Seguro("enemigos", Enemigos.Poblar(m)));
		Paso("callar el guion base", () =>
		{
			GuionBase.Callar();
		});
		Paso("apartar sus enemigos", () =>
		{
			GuionBase.ApartarEnemigosSuyos();
		});
		Paso("arrancar el guion", () =>
		{
			Partida.ArrancaElGuion(m);
		});
		Paso("poner la fase de héroe", GuionBase.Empezar);
		if (Campana.JugandoUnDestino)
		{
			yield return anfitrion.StartCoroutine(Seguro("llegada", Campana.Llegada()));
		}
		yield return anfitrion.StartCoroutine(Musica.Sonar(m, anfitrion));
	}

	private static void Paso(string nombre, Action accion)
	{
		try
		{
			accion();
		}
		catch (Exception arg)
		{
			Bootstrap.Log($"la fase «{nombre}» se ha roto y se salta: {arg}");
		}
	}

	public static IEnumerator Seguro(string paso, IEnumerator rutina)
	{
		if (rutina == null)
		{
			yield break;
		}
		while (true)
		{
			object current;
			try
			{
				if (!rutina.MoveNext())
				{
					break;
				}
				current = rutina.Current;
			}
			catch (Exception arg)
			{
				Bootstrap.Log($"la fase «{paso}» se ha roto y se salta: {arg}");
				break;
			}
			yield return current;
		}
	}

	public static QuestModel EscenaBase(Dmap m = null)
	{
		List<QuestModel> source = UserCollectionManager.GetQuests(true).ToList();
		Bootstrap.Log("misiones disponibles: " + string.Join(", ", source.Select((QuestModel q) => ((ModelBase)q).Id)));
		string pedida = m?.Tablero?.EscenaBase;
		if (!string.IsNullOrEmpty(pedida))
		{
			QuestModel val = source.FirstOrDefault((QuestModel x) => ((ModelBase)x).Id == pedida);
			if ((UnityEngine.Object)(object)val != (UnityEngine.Object)null)
			{
				Bootstrap.Log("escena base pedida por el mapa: " + pedida);
				return val;
			}
			Bootstrap.Log("el mapa pide la escena «" + pedida + "», que este jugador no tiene; se usa la que haya");
		}
		string[] bASES = BASES;
		foreach (string id in bASES)
		{
			QuestModel val2 = source.FirstOrDefault((QuestModel x) => ((ModelBase)x).Id == id);
			if ((UnityEngine.Object)(object)val2 != (UnityEngine.Object)null)
			{
				return val2;
			}
		}
		return source.FirstOrDefault((QuestModel q) => ((ModelBase)q).Id != "STORY_QUEST_1" && ((ModelBase)q).Id != "ACT2_QUEST_1") ?? source.FirstOrDefault();
	}

	private static List<SerializedPlayer> Heroes(Dmap m, SerializedGame partida)
	{
		int num = (m.Contenido?.InicioHeroes?.Count).GetValueOrDefault();
		if (num <= 0 && m.Metadatos?.Heroes != null && m.Metadatos.Heroes.Length != 0)
		{
			num = m.Metadatos.Heroes[0];
		}
		num = Mathf.Clamp(num, 2, 4);
		return (from h in UserCollectionManager.GetHeroes(true)
			select partida.GetPlayer(h, false) into p
			where p != null
			select p).Take(num).ToList();
	}

	private static DifficultySetting Dificultad(Dmap m)
	{
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		return DificultadDe(m.Metadatos?.Dificultad);
	}

	internal static DifficultySetting DificultadDe(string palabra)
	{
		switch ((palabra ?? "").ToLowerInvariant())
		{
		case "journey":
		case "facil":
		case "fácil":
		case "easy":
			return (DifficultySetting)0;
		case "dificil":
		case "difícil":
		case "hard":
		case "heroic":
			return (DifficultySetting)2;
		case "warfare":
		case "extreme":
		case "brutal":
			return (DifficultySetting)3;
		default:
			return (DifficultySetting)1;
		}
	}

	public static void VolcarTablero()
	{
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_000a: Unknown result type (might be due to invalid IL or missing references)
		GameTile[] losetas = UnityEngine.Object.FindObjectsOfType<GameTile>();
		UnityEngine.SceneManagement.Scene activeScene = SceneManager.GetActiveScene();
		Volcar(losetas, activeScene.name);
	}

	public static void VolcarTableroSiEsNuevo()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		UnityEngine.SceneManagement.Scene activeScene = SceneManager.GetActiveScene();
		string name = activeScene.name;
		if (!(name == _escenaVolcada))
		{
			GameTile[] array = UnityEngine.Object.FindObjectsOfType<GameTile>();
			if (array.Length != 0)
			{
				_escenaVolcada = name;
				Volcar(array, name);
			}
		}
	}

	private static void Volcar(GameTile[] losetas, string escena)
	{
		//IL_0062: Unknown result type (might be due to invalid IL or missing references)
		//IL_0072: Unknown result type (might be due to invalid IL or missing references)
		StringBuilder stringBuilder = new StringBuilder($"tablero de «{escena}»: {losetas.Length} losetas");
		foreach (GameTile item in losetas.OrderBy((GameTile t) => ((UnityEngine.Object)t).name))
		{
			stringBuilder.Append($"\n  {((UnityEngine.Object)item).name} pos={((Component)item).transform.position} rot={((Component)item).transform.eulerAngles.y:0}").Append($" casillas={item.LocalGridCoords?.Length ?? 0}").Append($" terreno={item.isTerrain} bajo={item.IsUnderlay}");
		}
		Bootstrap.Log(stringBuilder.ToString());
	}
}
