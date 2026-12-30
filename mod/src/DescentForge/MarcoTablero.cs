using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using FFG.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace DescentForge;

public static class MarcoTablero
{
	private const string NOMBRE = "@DescentForge-MarcoTablero";

	private const float GROSOR = 0.07f;

	private static readonly Color COLOR = new Color(0.78f, 0.78f, 0.78f, 0.45f);

	private const float ALTURA = 0.03f;

	private const float BORDE = 0.5f;

	private static readonly string[] SHADERS = new string[4] { "Sprites/Default", "UI/Default", "Hidden/Internal-Colored", "Legacy Shaders/Diffuse" };

	public static Vector2Int Tamaño
	{
		[CompilerGenerated]
		get
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			return field;
		}
		[CompilerGenerated]
		private set
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			field = value;
		}
	}

	public static void Dibujar(List<GameTile> losetas)
	{
		//IL_0175: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b9: Unknown result type (might be due to invalid IL or missing references)
		//IL_01be: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d3: Unknown result type (might be due to invalid IL or missing references)
		//IL_0213: Unknown result type (might be due to invalid IL or missing references)
		//IL_0218: Unknown result type (might be due to invalid IL or missing references)
		//IL_0219: Unknown result type (might be due to invalid IL or missing references)
		//IL_0220: Unknown result type (might be due to invalid IL or missing references)
		//IL_0252: Unknown result type (might be due to invalid IL or missing references)
		//IL_0257: Unknown result type (might be due to invalid IL or missing references)
		//IL_0265: Unknown result type (might be due to invalid IL or missing references)
		//IL_026a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0279: Unknown result type (might be due to invalid IL or missing references)
		//IL_027e: Unknown result type (might be due to invalid IL or missing references)
		//IL_028d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0292: Unknown result type (might be due to invalid IL or missing references)
		//IL_02a1: Unknown result type (might be due to invalid IL or missing references)
		//IL_02a6: Unknown result type (might be due to invalid IL or missing references)
		//IL_02b4: Unknown result type (might be due to invalid IL or missing references)
		//IL_02b9: Unknown result type (might be due to invalid IL or missing references)
		Borrar();
		if (losetas == null)
		{
			return;
		}
		List<Vector3> list = (from c in losetas.Where((GameTile t) => (UnityEngine.Object)(object)t != (UnityEngine.Object)null).SelectMany((GameTile t) => ((Component)t).GetComponentsInChildren<GameGridCoordinates>(true))
			where (UnityEngine.Object)(object)c != (UnityEngine.Object)null
			select c).Select((GameGridCoordinates c) =>
		{
			//IL_0006: Unknown result type (might be due to invalid IL or missing references)
			return ((Component)c).transform.position;
		}).ToList();
		if (list.Count == 0)
		{
			Bootstrap.Log("marco del tablero: no hay ni una casilla que medir");
			return;
		}
		float num = list.Min((Vector3 p) =>
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			return p.x;
		}) - 0.5f;
		float num2 = list.Max((Vector3 p) =>
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			return p.x;
		}) + 0.5f;
		float num3 = list.Min((Vector3 p) =>
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			return p.z;
		}) - 0.5f;
		float num4 = list.Max((Vector3 p) =>
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			return p.z;
		}) + 0.5f;
		Tamaño = new Vector2Int(Mathf.RoundToInt(num2 - num), Mathf.RoundToInt(num4 - num3));
		Material val = Material();
		if ((UnityEngine.Object)(object)val == (UnityEngine.Object)null)
		{
			Bootstrap.Log("marco del tablero: no hay ningún shader con el que pintarlo (" + string.Join(", ", SHADERS) + "); me lo salto");
			return;
		}
		GameObject val2 = new GameObject("@DescentForge-MarcoTablero");
		val2.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
		LineRenderer val3 = val2.AddComponent<LineRenderer>();
		((Renderer)val3).material = val;
		val3.useWorldSpace = true;
		val3.alignment = (LineAlignment)1;
		val3.textureMode = (LineTextureMode)1;
		val3.widthMultiplier = 0.07f;
		val3.numCornerVertices = 0;
		Color startColor = (val3.endColor = COLOR);
		val3.startColor = startColor;
		((Renderer)val3).shadowCastingMode = (ShadowCastingMode)0;
		((Renderer)val3).receiveShadows = false;
		val3.loop = true;
		val3.positionCount = 4;
		val3.SetPositions(new Vector3[4]
		{
			new Vector3(num, 0.03f, num3),
			new Vector3(num2, 0.03f, num3),
			new Vector3(num2, 0.03f, num4),
			new Vector3(num, 0.03f, num4)
		});
		Vector2Int tamaño = Tamaño;
		object arg = tamaño.x;
		tamaño = Tamaño;
		Bootstrap.Log($"marco del tablero: {arg}×{tamaño.y} casillas " + $"(x {num:0.0}..{num2:0.0}, z {num3:0.0}..{num4:0.0})");
	}

	private static Material Material()
	{
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0022: Unknown result type (might be due to invalid IL or missing references)
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		//IL_002d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0036: Expected Obj, but got Unknown
		string[] sHADERS = SHADERS;
		for (int i = 0; i < sHADERS.Length; i++)
		{
			Shader val = Shader.Find(sHADERS[i]);
			if (!((UnityEngine.Object)(object)val == (UnityEngine.Object)null))
			{
				return new Material(val)
				{
					color = COLOR,
					hideFlags = (HideFlags)61
				};
			}
		}
		return null;
	}

	public static void Borrar()
	{
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		GameObject val = GameObject.Find("@DescentForge-MarcoTablero");
		if ((UnityEngine.Object)(object)val != (UnityEngine.Object)null)
		{
			UnityEngine.Object.Destroy((UnityEngine.Object)(object)val);
		}
		Tamaño = Vector2Int.zero;
	}

	static MarcoTablero()
	{
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
	}
}
