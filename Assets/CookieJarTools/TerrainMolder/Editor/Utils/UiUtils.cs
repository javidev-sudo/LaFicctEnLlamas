using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace CookieJar.Editor.Utils
{
	internal static class UiUtils
	{
		/// <summary>
		/// Finds and loads the first StyleSheet asset matching the given name.
		/// </summary>
		public static StyleSheet LoadStyleSheet(string name)
		{
			StyleSheet styleSheet = null;
			var assetPaths = AssetDatabase.FindAssets($"t:StyleSheet {name}");
			if (assetPaths.Length <= 0) return styleSheet;
			
			var guidToAssetPath = AssetDatabase.GUIDToAssetPath(assetPaths[0]);
			var loadAsset = AssetDatabase.LoadAssetAtPath(guidToAssetPath, typeof(StyleSheet));
			if (loadAsset != null)
			{
				styleSheet = (StyleSheet)loadAsset;
			}
			return styleSheet;
		}
		
		/// <summary>
		/// Finds and loads every StyleSheet asset whose name starts with the prefix.
		/// </summary>
		public static List<StyleSheet> LoadStyleSheets(string prefix)
		{
			var styleSheets = new List<StyleSheet>();
			var assetPaths = AssetDatabase.FindAssets($"t:StyleSheet {prefix}");
			if (assetPaths.Length <= 0) return styleSheets;
			
			foreach (var assetPath in assetPaths)
			{
				var guidToAssetPath = AssetDatabase.GUIDToAssetPath(assetPath);
				var loadAsset = AssetDatabase.LoadAssetAtPath(guidToAssetPath, typeof(StyleSheet));
				if (loadAsset != null)
				{
					styleSheets.Add((StyleSheet)loadAsset);
				}
			}
			
			return styleSheets;
		}
		
		public static (VisualElement, IList<PropertyField>) DrawFields(this SerializedObject serializedObject, string[] excludedFields = null)
		{
			var iterator = serializedObject.GetIterator();
			return DrawFields(iterator, excludedFields);
		}
		
		public static (VisualElement, IList<PropertyField>) DrawFields(this SerializedProperty serializedProperty, string[] excludedFields = null)
		{
			var root = new VisualElement();
			var propertyFields = new List<PropertyField>();
			
			serializedProperty.serializedObject.Update();
			if (!serializedProperty.NextVisible(true)) return (root, propertyFields);
			
			var depth = serializedProperty.depth;
			do
			{
				if (depth != serializedProperty.depth)
				{
					break;
				}
				if (excludedFields != null && excludedFields.Contains(serializedProperty.name)) continue;
				
				var propertyField = serializedProperty.Copy().CreatePropertyField();
				root.Add(propertyField);
				propertyFields.Add(propertyField);
			} while (serializedProperty.NextVisible(false));

			return (root, propertyFields);
		}
		
		/// <summary>
		/// Returns the reflection attributes of the field backing a serialized property.
		/// </summary>
		public static FieldAttributes GetAttributes(SerializedProperty property)
		{
			var fieldInfo = property.serializedObject.targetObject.GetType().GetField(property.propertyPath);
			var attributes = fieldInfo.Attributes;
			return attributes;
		}

		/// <summary>
		/// Creates a PropertyField that is already bound to the given property.
		/// </summary>
		public static PropertyField CreatePropertyField(this SerializedProperty property)
		{
			var propertyField = new PropertyField(property)
			{
				name = property.name
			};
			propertyField.BindProperty(property);
			return propertyField;
		}
	}
}