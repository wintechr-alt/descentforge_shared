using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DescentForge;

public class BotonComunidad : MonoBehaviour
{
	[Serializable]
	[CompilerGenerated]
	private sealed class _003C_003Ec
	{
		public static readonly _003C_003Ec _003C_003E9 = new _003C_003Ec();

		public static UnityAction _003C_003E9__8_0;

		public static Func<Button, Transform> _003C_003E9__9_0;

		public static Func<IGrouping<Transform, Button>, int> _003C_003E9__9_1;

		public static Func<Button, float> _003C_003E9__9_2;

		public static Func<Button, bool> _003C_003E9__10_0;

		internal void _003CIntentar_003Eb__8_0()
		{
			PanelMapas.Alternar();
		}

		internal Transform _003CBuscarColumna_003Eb__9_0(Button b)
		{
			return ((Component)b).transform.parent;
		}

		internal int _003CBuscarColumna_003Eb__9_1(IGrouping<Transform, Button> g)
		{
			return g.Count();
		}

		internal float _003CBuscarColumna_003Eb__9_2(Button b)
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			return Pos((Component)(object)b).y;
		}

		internal bool _003CBotonesDelMenu_003Eb__10_0(Button b)
		{
			if (((Component)b).gameObject.activeInHierarchy)
			{
				return (UnityEngine.Object)(object)((Component)b).GetComponentInChildren<TMP_Text>(true) != (UnityEngine.Object)null;
			}
			return false;
		}
	}

	private const string NOMBRE = "@BotonMapasComunidad";

	// v0.1.14C.018: el juego YA tiene su propia cascada de entrada — UITitleAnimationController
	// (FFG.D3.Titlescene) deja a 0 todos los CanvasGroups de ButtonsCanvasGroupArray y su
	// ShowButtonsCoroutine los funde uno tras otro (SecondaryTransitionTime cada uno). La estrategia
	// es UNIRSE a ese array con el clon, para que «COMMUNITY MAPS» aparezca en su posición dentro de
	// la MISMA secuencia; la cascada propia queda solo como respaldo. Por eso se sondea cada
	// fotograma hasta que exista el clon: hay que entrar antes de que ShowButtonsCoroutine copie el array.
	private const float PERIODO = 1f;

	// v0.1.14C.015: cascada DE RESPALDO (si unirse al array vanilla falla): oculta toda la columna
	// y la funde de arriba abajo, un botón por paso.
	private const float RETARSO_PASO = 0.09f;

	private const float DURACION_FUNDIDO = 0.35f;

	private float _proximoIntento;

	private string _ultimoMotivo;

	private bool _volcado;

	private int _ultimoConteo = -1;

	private int _pintadoEn = -1;

	// v0.1.14C.016: ¿el clon ya está puesto? Determina el ritmo de sondeo (rápido→lento).
	private bool _botonPuesto;

	private void Update()
	{
		if (Bootstrap.ModoDesarrollo && Input.GetKeyDown((KeyCode)290))
		{
			_volcado = false;
			Volcar(_ultimoConteo);
		}
		if (Time.unscaledTime < _proximoIntento)
		{
			return;
		}
		_proximoIntento = Time.unscaledTime + (_botonPuesto ? PERIODO : 0f);
		try
		{
			Intentar();
		}
		catch (Exception ex)
		{
			Motivo("excepción al añadir el botón: " + ex);
		}
	}

	private bool Intentar()
	{
		//IL_00f4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fe: Expected Obj, but got Unknown
		//IL_0118: Unknown result type (might be due to invalid IL or missing references)
		//IL_011d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0123: Expected Obj, but got Unknown
		Transform val = BuscarColumna(out var columna);
		if ((UnityEngine.Object)(object)val == (UnityEngine.Object)null)
		{
			return false;
		}
		Textos.Permitir();
		Transform val2 = val.Find("@BotonMapasComunidad");
		if ((UnityEngine.Object)(object)val2 != (UnityEngine.Object)null)
		{
			if (_pintadoEn != Textos.Cambio)
			{
				PonerTexto(((Component)val2).gameObject, Textos.T("boton"));
				_pintadoEn = Textos.Cambio;
			}
			return true;
		}
		Button val3 = columna[^1];
		// v0.1.14C.018: sin espera por alfa — se inyecta en cuanto la columna existe (el envoltorio
		// ButtonsCanvasGroup del juego ya está a 0 hasta que ShowButtonsCoroutine revele los botones).
		GameObject val4 = UnityEngine.Object.Instantiate<GameObject>(((Component)val3).gameObject, val);
		((UnityEngine.Object)val4).name = "@BotonMapasComunidad";
		val4.SetActive(true);
		Mostrar(val4);
		Colocar(val4, val3, columna);
		PonerTexto(val4, Textos.T("boton"));
		_pintadoEn = Textos.Cambio;
		Button component = val4.GetComponent<Button>();
		component.onClick = new Button.ButtonClickedEvent();
		Button.ButtonClickedEvent onClick = component.onClick;
		UnityAction val5 = _003C_003Ec._003C_003E9__8_0;
		if (val5 == null)
		{
			UnityAction val6 = () =>
			{
				PanelMapas.Alternar();
			};
			_003C_003Ec._003C_003E9__8_0 = val6;
			val5 = val6;
		}
		((UnityEvent)onClick).AddListener(val5);
		((Selectable)component).interactable = true;
		// v0.1.14C.018: el clon nace oculto y se UNE al array de vanilla (UITitleAnimationController),
		// para que su propio ShowButtonsCoroutine lo funde en su posición — una sola cascada, la del juego.
		CanvasGroup propio = val4.GetComponent<CanvasGroup>();
		if ((UnityEngine.Object)(object)propio == (UnityEngine.Object)null)
		{
			propio = val4.AddComponent<CanvasGroup>();
		}
		propio.alpha = 0f;
		propio.blocksRaycasts = false;
		if (!UnirseAparicionVanilla(val4, val3))
		{
			// Respaldo: sin acceso al array vanilla, cascada propia (oculta todo y funde de arriba abajo).
			StartCoroutine(Cascada(val));
		}
		_botonPuesto = true;
		Bootstrap.Log("botón añadido al menú (clonado de «" + ((UnityEngine.Object)val3).name + "», " + $"padre «{Ruta(val)}», {columna.Length} botones, " + $"alfa {AlfaEfectiva(val4.transform):0.00})");
		_ultimoMotivo = null;
		return true;
	}

	private Transform BuscarColumna(out Button[] columna)
	{
		columna = null;
		Button[] array = BotonesDelMenu();
		if (array.Length < 2)
		{
			Motivo($"aún no hay botones utilizables en pantalla ({array.Length})");
			Volcar(array.Length);
			return null;
		}
		IGrouping<Transform, Button> grouping = (from b in array
			group b by ((Component)b).transform.parent into g
			orderby g.Count() descending
			select g).First();
		if (grouping.Count() < 2)
		{
			Motivo("hay botones, pero ninguno comparte padre con otro");
			Volcar(array.Length);
			return null;
		}
		columna = grouping.OrderByDescending((Button b) =>
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			return Pos((Component)(object)b).y;
		}).ToArray();
		return grouping.Key;
	}

	// v0.1.14C.015/018: cascada DE RESPALDO — oculta toda la columna (incluido «COMMUNITY MAPS») y la
	// funde de arriba abajo, un botón por paso. Solo se usa si UnirseAparicionVanilla falla.
	private IEnumerator Cascada(Transform columna)
	{
		Button[] topDown = (from b in columna.GetComponentsInChildren<Button>(true)
			where ((Component)b).gameObject.activeInHierarchy && ((UnityEngine.Object)(object)((Component)b).GetComponentInChildren<TMP_Text>(true) != (UnityEngine.Object)null)
			orderby Pos(b).y descending
			select b).ToArray();
		if (topDown.Length < 2)
		{
			yield break;
		}
		CanvasGroup[] grupos = new CanvasGroup[topDown.Length];
		float[] inicio = new float[topDown.Length];
		float ahora = Time.unscaledTime;
		for (int i = 0; i < topDown.Length; i++)
		{
			CanvasGroup cg = ((Component)topDown[i]).gameObject.GetComponent<CanvasGroup>();
			if ((UnityEngine.Object)(object)cg == (UnityEngine.Object)null)
			{
				cg = ((Component)topDown[i]).gameObject.AddComponent<CanvasGroup>();
			}
			cg.alpha = 0f;
			cg.interactable = false;
			cg.blocksRaycasts = false;
			grupos[i] = cg;
			inicio[i] = ahora + (float)i * RETARSO_PASO;
		}
		float limite = inicio[topDown.Length - 1] + DURACION_FUNDIDO;
		while (Time.unscaledTime < limite)
		{
			float tiempo = Time.unscaledTime;
			for (int i = 0; i < grupos.Length; i++)
			{
				if (tiempo >= inicio[i])
				{
					grupos[i].alpha = Mathf.Clamp01((tiempo - inicio[i]) / DURACION_FUNDIDO);
				}
			}
			yield return null;
		}
		for (int i = 0; i < grupos.Length; i++)
		{
			grupos[i].alpha = 1f;
			grupos[i].interactable = true;
			grupos[i].blocksRaycasts = true;
		}
	}

	// v0.1.14C.018: une el CanvasGroup del clon al array vanilla (UITitleAnimationController.ButtonsCanvasGroupArray)
	// para que su propio ShowButtonsCoroutine lo funde dentro de la misma cascada, en la posición
	// correcta (justo sobre «Quit»). Se inserta SIN reordenar las entradas existentes: solo se calcula
	// el hueco según la dirección del array (arriba→abajo o abajo→arriba) detectada con las Y reales.
	// Devuelve false si no hay acceso al controlador (versión distinta del juego) → cascada de respaldo.
	private static bool UnirseAparicionVanilla(GameObject clon, Button quit)
	{
		try
		{
			Type tipo = Type.GetType("FFG.D3.Titlescene.UITitleAnimationController, Assembly-CSharp");
			if ((UnityEngine.Object)(object)tipo == (UnityEngine.Object)null)
			{
				return false;
			}
			PropertyInfo propiedadInstancia = tipo.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static);
			object instancia = ((propiedadInstancia != null) ? propiedadInstancia.GetValue(null) : null);
			if ((UnityEngine.Object)(object)instancia == (UnityEngine.Object)null)
			{
				return false;
			}
			FieldInfo campoArray = tipo.GetField("ButtonsCanvasGroupArray");
			CanvasGroup[] array = ((campoArray != null) ? campoArray.GetValue(instancia) as CanvasGroup[] : null);
			if (array == null || array.Length == 0)
			{
				return false;
			}
			Button[] todos = BotonesDelMenu();
			int indiceQuit = -1;
			for (int i = 0; i < array.Length && indiceQuit < 0; i++)
			{
				if (((object)BotonDe(array[i], todos)) == ((object)quit))
				{
					indiceQuit = i;
				}
			}
			Button primero = BotonDe(array[0], todos);
			Button ultimo = BotonDe(array[array.Length - 1], todos);
			bool desdeArriba = true;
			if (((UnityEngine.Object)(object)primero != (UnityEngine.Object)null) && ((UnityEngine.Object)(object)ultimo != (UnityEngine.Object)null))
			{
				desdeArriba = Pos(primero).y >= Pos(ultimo).y;
			}
			int destino = (((indiceQuit >= 0) ? (desdeArriba ? indiceQuit : indiceQuit + 1) : array.Length));
			CanvasGroup propio = clon.GetComponent<CanvasGroup>();
			if ((UnityEngine.Object)(object)propio == (UnityEngine.Object)null)
			{
				return false;
			}
			CanvasGroup[] nuevo = new CanvasGroup[array.Length + 1];
			for (int i = 0, j = 0; i < nuevo.Length; i++)
			{
				if (i == destino)
				{
					nuevo[i] = propio;
				}
				else
				{
					nuevo[i] = array[j++];
				}
			}
			campoArray.SetValue(instancia, nuevo);
			Bootstrap.Log($"COMMUNITY MAPS unido a la cascada vanilla (posición {destino} de {nuevo.Length}, top-down={desdeArriba})");
			return true;
		}
		catch (Exception ex)
		{
			Bootstrap.Log("no se pudo unir al array vanilla: " + ex);
			return false;
		}
	}

	// v0.1.14C.018: ¿qué botón de la columna «posee» este CanvasGroup? Puede estar en el propio GO del
	// botón o en un contenedor suyo (o abarcarlo) — se compara por ascendencia.
	private static Button BotonDe(CanvasGroup cg, Button[] todos)
	{
		if ((UnityEngine.Object)(object)cg == (UnityEngine.Object)null)
		{
			return null;
		}
		foreach (Button b in todos)
		{
			Transform tBoton = ((Component)b).transform;
			if (tBoton == cg.transform || tBoton.IsChildOf(cg.transform) || cg.transform.IsChildOf(tBoton))
			{
				return b;
			}
		}
		return null;
	}

	private static Button[] BotonesDelMenu()
	{
		GameObject val = BuscarMenuPrincipal();
		if ((UnityEngine.Object)(object)val == (UnityEngine.Object)null)
		{
			return new Button[0];
		}
		return (from b in val.GetComponentsInChildren<Button>(true)
			where ((Component)b).gameObject.activeInHierarchy && (UnityEngine.Object)(object)((Component)b).GetComponentInChildren<TMP_Text>(true) != (UnityEngine.Object)null
			select b).ToArray();
	}

	private static GameObject BuscarMenuPrincipal()
	{
		Type type = Type.GetType("FFG.D3.Titlescene.TitlescreenController, Assembly-CSharp");
		if (type == null)
		{
			return null;
		}
		UnityEngine.Object val = UnityEngine.Object.FindObjectOfType(type, true);
		Component val2 = (Component)(object)((val is Component) ? val : null);
		if (!((UnityEngine.Object)(object)val2 != (UnityEngine.Object)null) || !val2.gameObject.activeInHierarchy)
		{
			return null;
		}
		return val2.gameObject;
	}

	private static float AlfaEfectiva(Transform t)
	{
		float num = 1f;
		Transform val = t;
		while ((UnityEngine.Object)(object)val != (UnityEngine.Object)null)
		{
			CanvasGroup component = ((Component)val).GetComponent<CanvasGroup>();
			if (!((UnityEngine.Object)(object)component == (UnityEngine.Object)null))
			{
				num *= component.alpha;
				if (component.ignoreParentGroups)
				{
					break;
				}
			}
			val = val.parent;
		}
		return num;
	}

	private static void Mostrar(GameObject clon)
	{
		CanvasGroup[] componentsInChildren = clon.GetComponentsInChildren<CanvasGroup>(true);
		foreach (CanvasGroup obj in componentsInChildren)
		{
			obj.alpha = 1f;
			obj.blocksRaycasts = true;
			obj.interactable = true;
		}
	}

	private static Vector2 Pos(Component c)
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		return ((RectTransform)c.transform).anchoredPosition;
	}

	private static void Colocar(GameObject clon, Button quit, Button[] columna)
	{
		//IL_0035: Unknown result type (might be due to invalid IL or missing references)
		//IL_003b: Expected Obj, but got Unknown
		//IL_0041: Unknown result type (might be due to invalid IL or missing references)
		//IL_0047: Expected Obj, but got Unknown
		//IL_0048: Unknown result type (might be due to invalid IL or missing references)
		//IL_004d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0064: Unknown result type (might be due to invalid IL or missing references)
		//IL_006f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0087: Unknown result type (might be due to invalid IL or missing references)
		//IL_0093: Unknown result type (might be due to invalid IL or missing references)
		//IL_009e: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c8: Unknown result type (might be due to invalid IL or missing references)
		Transform parent = ((Component)quit).transform.parent;
		clon.transform.SetSiblingIndex(((Component)quit).transform.GetSiblingIndex());
		if (!((UnityEngine.Object)(object)((Component)parent).GetComponent<LayoutGroup>() != (UnityEngine.Object)null))
		{
			RectTransform val = (RectTransform)clon.transform;
			RectTransform val2 = (RectTransform)((Component)quit).transform;
			Rect rect = val2.rect;
			float num = rect.height * 1.3f;
			float num2 = Pos((Component)(object)columna[^2]).y - Pos((Component)(object)quit).y;
			if (num2 > 1f)
			{
				num = num2;
			}
			val.anchoredPosition = val2.anchoredPosition;
			val2.anchoredPosition -= new Vector2(0f, num);
			Bootstrap.Log($"  botón en {val.anchoredPosition}, " + $"Quit movido a {val2.anchoredPosition} (paso {num})");
		}
	}

	private static void PonerTexto(GameObject clon, string texto)
	{
		MonoBehaviour[] componentsInChildren = clon.GetComponentsInChildren<MonoBehaviour>(true);
		foreach (MonoBehaviour val in componentsInChildren)
		{
			if ((UnityEngine.Object)(object)val != (UnityEngine.Object)null && ((object)val).GetType().FullName.StartsWith("I2.Loc."))
			{
				UnityEngine.Object.Destroy((UnityEngine.Object)(object)val);
			}
		}
		TMP_Text[] componentsInChildren2 = clon.GetComponentsInChildren<TMP_Text>(true);
		for (int i = 0; i < componentsInChildren2.Length; i++)
		{
			componentsInChildren2[i].text = texto;
		}
	}

	private void Motivo(string motivo)
	{
		if (!(motivo == _ultimoMotivo))
		{
			_ultimoMotivo = motivo;
			Bootstrap.Log(motivo);
		}
	}

	private void Volcar(int cuantos = -1)
	{
		//IL_00c9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ce: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f8: Unknown result type (might be due to invalid IL or missing references)
		//IL_016f: Unknown result type (might be due to invalid IL or missing references)
		if (_volcado && cuantos == _ultimoConteo)
		{
			return;
		}
		_volcado = true;
		_ultimoConteo = cuantos;
		StringBuilder stringBuilder = new StringBuilder("volcado de botones de la escena:");
		Type type = Type.GetType("FFG.D3.Titlescene.TitlescreenController, Assembly-CSharp");
		stringBuilder.Append("\n  TitlescreenController: ").Append((type == null) ? "tipo NO encontrado" : "tipo ok");
		if (type != null)
		{
			UnityEngine.Object val = UnityEngine.Object.FindObjectOfType(type, true);
			Component val2 = (Component)(object)((val is Component) ? val : null);
			stringBuilder.Append(((UnityEngine.Object)(object)val2 == (UnityEngine.Object)null) ? ", sin instancia en escena" : $", instancia «{Ruta(val2.transform)}» activeInHierarchy={val2.gameObject.activeInHierarchy}");
		}
		Button[] array = Resources.FindObjectsOfTypeAll<Button>();
		foreach (Button val3 in array)
		{
			Scene scene = ((Component)val3).gameObject.scene;
			if (scene.name != null)
			{
				TMP_Text componentInChildren = ((Component)val3).GetComponentInChildren<TMP_Text>(true);
				scene = ((Component)val3).gameObject.scene;
				stringBuilder.Append("\n  [" + scene.name + "] " + Ruta(((Component)val3).transform)).Append($" activo={((Component)val3).gameObject.activeInHierarchy}").Append(" texto=«" + (((UnityEngine.Object)(object)componentInChildren != (UnityEngine.Object)null) ? componentInChildren.text : "-") + "»")
					.Append($" pos={Pos((Component)(object)val3)}");
			}
		}
		Bootstrap.Log(stringBuilder.ToString());
	}

	private static string Ruta(Transform t)
	{
		StringBuilder stringBuilder = new StringBuilder(((UnityEngine.Object)t).name);
		Transform parent = t.parent;
		while ((UnityEngine.Object)(object)parent != (UnityEngine.Object)null)
		{
			stringBuilder.Insert(0, ((UnityEngine.Object)parent).name + "/");
			parent = parent.parent;
		}
		return stringBuilder.ToString();
	}
}
