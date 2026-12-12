using CookieJarTools.TerrainMolder.Runtime.TerrainModification;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace CookieJarTools.TerrainMolder.Editor.Ui.Drawers
{
	[CustomPropertyDrawer(typeof(Biome))]
	internal class BiomeDrawer : PropertyDrawer
	{
		public override VisualElement CreatePropertyGUI(SerializedProperty property)
		{
			var container = new VisualElement();
			container.AddToClassList("stamp__editor__drawer");

			var nameProperty = property.FindPropertyRelative("<Name>k__BackingField");
			var rulesProperty = property.FindPropertyRelative("<TextureRules>k__BackingField");

			var subContainer = new VisualElement();
			container.Add(subContainer);

			var nameLabel = new Label { text = nameProperty.stringValue };
			nameLabel.BindProperty(nameProperty);
			nameLabel.AddToClassList("stamp__editor__label");
			subContainer.Add(nameLabel);

			var ruleCountLabel = new Label { text = RuleCountText(rulesProperty.arraySize) };
			ruleCountLabel.AddToClassList("stamp__editor__type");
			ruleCountLabel.AddToClassList("stamp__editor__type--biome");
			ruleCountLabel.TrackPropertyValue(rulesProperty,
				changed => ruleCountLabel.text = RuleCountText(changed.arraySize));
			subContainer.Add(ruleCountLabel);

			return container;

			static string RuleCountText(int count) => count == 1 ? "1 rule" : $"{count} rules";
		}
	}
}
