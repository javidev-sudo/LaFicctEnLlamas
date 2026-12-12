using CookieJar.Editor.Utils;
using CookieJarTools.TerrainMolder.Runtime.TerrainModification;
using System.Linq;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace CookieJarTools.TerrainMolder.Editor.Ui.Drawers
{
	[CustomPropertyDrawer(typeof(TextureRule))]
	public class TextureRuleEditor : PropertyDrawer
	{
		public override VisualElement CreatePropertyGUI(SerializedProperty property)
		{
			var propertyCopy = property.Copy();
			var dropdownField = new DropdownField(GetValidTextureChannels().ToList(), 0)
			{
				label = "Texture Channel"
			};
			
			var channelProperty = property.FindPropertyRelative("<Channel>k__BackingField");
			if (channelProperty != null)
			{
				dropdownField.index = channelProperty.intValue;
			}
		
			var container = new VisualElement();
			container.AddToClassList("texture__rule__container");
			container.RegisterCallback<DetachFromPanelEvent>(evt =>
			{
				TerrainMolderWindow.OnSplatmapCollectionSizeChanged -= HandleSplatmapCollectionSizeChanged;
			});

			var (fieldContainer, fields) = property.DrawFields(new[]
			{
				"<Channel>k__BackingField"
			});

			
			dropdownField.RegisterValueChangedCallback(_ =>
			{
				var channelProperty = propertyCopy.FindPropertyRelative("<Channel>k__BackingField");
				if (channelProperty == null) return;

				channelProperty.boxedValue = dropdownField.index;
				channelProperty.serializedObject.ApplyModifiedProperties();
			});

			fieldContainer.Insert(0, dropdownField);

			TerrainMolderWindow.OnSplatmapCollectionSizeChanged += HandleSplatmapCollectionSizeChanged;
			
			container.Add(fieldContainer);
			
			var blendMode = fields.FirstOrDefault(f => f.name == "<BlendMode>k__BackingField");
			var textureBlendMask = fields.FirstOrDefault(f => f.name == "<TextureBlendMask>k__BackingField");

			blendMode?.RegisterValueChangeCallback(HandleBlendValueChanged);
			
			var blendModeProperty = property.FindPropertyRelative("<BlendMode>k__BackingField");
			if (blendModeProperty == null) return container;
			
			var blendModeValue = (TextureBlendMode)blendModeProperty.enumValueIndex;
			HandleBlendValueChange(blendModeValue);

			return container;
			
			void HandleSplatmapCollectionSizeChanged()
			{
				dropdownField.choices = GetValidTextureChannels().ToList();
			}

			string[] GetValidTextureChannels()
			{
				var numberOfTerrainLayers = 0;
				if (TerrainManager.TerrainStampData != null)
				{
					if (TerrainManager.TerrainStampData.TerrainLayerData != null)
					{
						numberOfTerrainLayers = TerrainManager.TerrainStampData.TerrainLayerData.GetUsedTerrainLayersCount();
					}
				}
			
				var textureChannels = new string[numberOfTerrainLayers];
				for (var i = 0; i < numberOfTerrainLayers; i++)
				{
					textureChannels[i] = $"Channel [{i}]";
				}
				return textureChannels;
			}

			void HandleBlendValueChanged(SerializedPropertyChangeEvent evt)
			{
				HandleBlendValueChange((TextureBlendMode)evt.changedProperty.enumValueIndex);
			}

			void HandleBlendValueChange(TextureBlendMode blendMode)
			{
				var visible = blendMode == TextureBlendMode.UseTextureBlendMask;
				if (textureBlendMask != null)
				{
					textureBlendMask.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
				}
			}
		}
	}
}