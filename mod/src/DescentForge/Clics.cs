using System;
using System.Runtime.CompilerServices;
using FFG.Core;
using UnityEngine;

namespace DescentForge;

public static class Clics
{
	[Serializable]
	[CompilerGenerated]
	private sealed class _003C_003Ec
	{
		public static readonly _003C_003Ec _003C_003E9 = new _003C_003Ec();

		public static InputController.ClickDelegate _003C_003E9__4_0;

		public static Comparison<RaycastHit> _003C_003E9__5_0;

		internal bool _003CInstalar_003Eb__4_0(Vector3 pos, bool apretado)
		{
			//IL_000c: Unknown result type (might be due to invalid IL or missing references)
			//IL_003c: Unknown result type (might be due to invalid IL or missing references)
			if (Conversacion.RecienCerrado)
			{
				return true;
			}
			if (!apretado)
			{
				try
				{
					if (NuestroObjeto(pos))
					{
						return true;
					}
				}
				catch (Exception ex)
				{
					Bootstrap.Log("clics: " + ex.Message);
				}
			}
			InputController.ClickDelegate anterior = _anterior;
			if (anterior != null)
			{
				return anterior.Invoke(pos, apretado);
			}
			return false;
		}

		internal int _003CNuestroObjeto_003Eb__5_0(RaycastHit a, RaycastHit b)
		{
			return a.distance.CompareTo(b.distance);
		}
	}

	private static InputController.ClickDelegate _nuestro;

	private static InputController.ClickDelegate _anterior;

	private static InputController _donde;

	public static void Latido()
	{
		if (!Tablero.Montado || !SingletonBehaviour<GameSceneController>.IsInitialized)
		{
			return;
		}
		try
		{
			Instalar();
		}
		catch (Exception ex)
		{
			Bootstrap.Log("clics: " + ex.Message);
		}
	}

	private static void Instalar()
	{
		//IL_0064: Unknown result type (might be due to invalid IL or missing references)
		//IL_0069: Unknown result type (might be due to invalid IL or missing references)
		//IL_006f: Expected Obj, but got Unknown
		InputController inputSystem = SingletonBehaviour<GameSceneController>.Instance.InputSystem;
		if ((UnityEngine.Object)(object)inputSystem == (UnityEngine.Object)null || (inputSystem == _donde && (Delegate?)(object)inputSystem.ClickHandler == (Delegate?)(object)_nuestro))
		{
			return;
		}
		InputController.ClickDelegate val = inputSystem.ClickHandler;
		if ((Delegate?)(object)val == (Delegate?)(object)_nuestro)
		{
			val = _anterior;
		}
		_anterior = val;
		InputController.ClickDelegate val2 = _003C_003Ec._003C_003E9__4_0;
		if (val2 == null)
		{
			InputController.ClickDelegate val3 = (Vector3 pos, bool apretado) =>
			{
				//IL_000c: Unknown result type (might be due to invalid IL or missing references)
				//IL_003c: Unknown result type (might be due to invalid IL or missing references)
				if (Conversacion.RecienCerrado)
				{
					return true;
				}
				if (!apretado)
				{
					try
					{
						if (NuestroObjeto(pos))
						{
							return true;
						}
					}
					catch (Exception ex)
					{
						Bootstrap.Log("clics: " + ex.Message);
					}
				}
				InputController.ClickDelegate anterior = _anterior;
				return anterior != null && anterior.Invoke(pos, apretado);
			};
			_003C_003Ec._003C_003E9__4_0 = val3;
			val2 = val3;
		}
		_nuestro = val2;
		inputSystem.ClickHandler = _nuestro;
		_donde = inputSystem;
		Bootstrap.Log("clics: filtro puesto" + ((val != null) ? " (encadenado al del juego)" : ""));
	}

	private static bool NuestroObjeto(Vector3 pos)
	{
		//IL_0045: Unknown result type (might be due to invalid IL or missing references)
		//IL_0046: Unknown result type (might be due to invalid IL or missing references)
		//IL_008c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0091: Unknown result type (might be due to invalid IL or missing references)
		InputController donde = _donde;
		object obj;
		if (donde == null)
		{
			obj = null;
		}
		else
		{
			GameCamera inputCamera = donde.InputCamera;
			obj = ((inputCamera != null) ? inputCamera.Camera : null);
		}
		if (obj == null)
		{
			obj = Camera.main;
		}
		Camera val = (Camera)obj;
		if ((UnityEngine.Object)(object)val == (UnityEngine.Object)null)
		{
			return false;
		}
		int num = -1;
		try
		{
			num = SingletonBehaviour<GameSceneController>.Instance.GetCurrentCameraCullingMask();
		}
		catch
		{
		}
		RaycastHit[] array = Physics.RaycastAll(val.ScreenPointToRay(pos), 100f, num);
		if (array.Length == 0)
		{
			return false;
		}
		Array.Sort(array, (RaycastHit a, RaycastHit b) => a.distance.CompareTo(b.distance));
		RaycastHit[] array2 = array;
		for (int num2 = 0; num2 < array2.Length; num2++)
		{
			RaycastHit val2 = array2[num2];
			if ((UnityEngine.Object)(object)val2.collider == (UnityEngine.Object)null)
			{
				continue;
			}
			IClickable componentInParent = ((Component)val2.collider).GetComponentInParent<IClickable>();
			if (componentInParent != null)
			{
				if (!(componentInParent is Objetos.Pulsable))
				{
					return false;
				}
				if (componentInParent.Click())
				{
					return true;
				}
			}
		}
		return false;
	}
}
