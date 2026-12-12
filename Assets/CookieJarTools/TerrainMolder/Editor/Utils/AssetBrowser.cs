using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace CookieJar.Editor.Utils
{
	/// <summary>
	/// Opens Unity's own object picker, the one an object field opens, filtered to a single type.
	/// <para>
	/// The picker has no public entry point, so it is reached by reflection. Only the shape that
	/// matters is matched: the object, the type, the owner, whether scene objects are allowed and
	/// whether a None entry is offered. The two arguments in between change between Unity versions
	/// (the allowed ids went from a list of ints to a list of entity ids in Unity 6.4), so they are
	/// left to their defaults rather than named, which keeps this working across versions.
	/// </para>
	/// </summary>
	internal static class AssetBrowser
	{
		private const string SelectorType = "UnityEditor.ObjectSelector";
		private const string ShowMethod = "Show";

		public static void ShowAssetBrowser<T>(Action<T> onSelected) where T : UnityEngine.Object
		{
			var type = typeof(UnityEditor.Editor).Assembly.GetType(SelectorType);
			var instance = type?.GetProperty("get", BindingFlags.Static | BindingFlags.Public)?.GetValue(null);

			if (instance == null)
			{
				Debug.LogError("Could not reach Unity's object picker, so nothing can be chosen.");
				return;
			}

			var show = type.GetMethods(BindingFlags.NonPublic | BindingFlags.Instance).FirstOrDefault(Fits);

			if (show == null)
			{
				Debug.LogError("Unity's object picker has changed shape, so nothing can be chosen.");
				return;
			}

			show.Invoke(instance, Arguments(show, typeof(T), Chosen));

			void Chosen(UnityEngine.Object chosen) => onSelected?.Invoke(chosen as T);
		}

		/// <summary>The overload that takes one type, an owner and a None entry, whatever sits in the middle.</summary>
		private static bool Fits(MethodInfo method)
		{
			var parameters = method.GetParameters();

			return method.Name == ShowMethod &&
				   parameters.Length == 8 &&
				   parameters[0].ParameterType == typeof(UnityEngine.Object) &&
				   parameters[1].ParameterType == typeof(Type) &&
				   parameters[2].ParameterType == typeof(UnityEngine.Object) &&
				   parameters[3].ParameterType == typeof(bool) &&
				   typeof(Delegate).IsAssignableFrom(parameters[5].ParameterType) &&
				   parameters[7].ParameterType == typeof(bool);
		}

		/// <summary>
		/// Nothing selected to begin with, assets only, a None entry at the top, and the choice
		/// handed back once the picker closes. Anything else the overload asks for is left at its
		/// default, which is what keeps the call version proof.
		/// </summary>
		private static object[] Arguments(MethodInfo show, Type wanted, Action<UnityEngine.Object> chosen)
		{
			var parameters = show.GetParameters();
			var arguments = parameters.Select(p => p.HasDefaultValue ? p.DefaultValue : null).ToArray();

			arguments[1] = wanted;
			arguments[3] = false;
			arguments[5] = Handler(parameters[5].ParameterType, chosen);
			arguments[7] = true;

			return arguments;
		}

		/// <summary>The picker wants its own delegate type, so the callback is bound to it.</summary>
		private static object Handler(Type wanted, Action<UnityEngine.Object> chosen)
		{
			return wanted == typeof(Action<UnityEngine.Object>)
				? chosen
				: Delegate.CreateDelegate(wanted, chosen.Target, chosen.Method);
		}
	}
}
