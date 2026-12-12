using CookieJarTools.TerrainMolder.Runtime.TerrainModification;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace CookieJarTools.TerrainMolder.Editor.Ui.Editors
{
	[CustomEditor(typeof(SceneTerrainStampData))]
	public class SceneTerrainStampDataEditor : UnityEditor.Editor
	{
		[SerializeField]
		private StyleSheet styleSheet;
		
		public override VisualElement CreateInspectorGUI()
		{
			var container = new VisualElement();
			container.styleSheets.Add(styleSheet);
			
			var textField = new Label("Scene Terrain Stamp Data, This stores all the data for Terrain Molder");
			textField.AddToClassList("info_label");
			container.Add(textField);
			
			var warningField = new Label("Warning: This is mainly a debug feature, it will slow your machine down, but I do plan to try and add a live preview feature.");
			warningField.AddToClassList("warning_label");
			container.Add(warningField);
			
			var liveUpdatesPropertyField = new PropertyField(serializedObject.FindProperty("<LiveStampUpdates>k__BackingField"));
			container.Add(liveUpdatesPropertyField);
			
			return container;
		}
	}
}