using System;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;
using TerrainLayer = CookieJarTools.TerrainMolder.Runtime.TerrainModification.TerrainLayer;

namespace CookieJarTools.TerrainMolder.Editor.Ui.Drawers
{
	[CustomPropertyDrawer(typeof(TerrainLayer))]
	internal class TerrainLayerEditor : PropertyDrawer
	{
		public override VisualElement CreatePropertyGUI(SerializedProperty property)
		{
			var propertyCopy = property.Copy();
			
			var container = new VisualElement();
			container.AddToClassList("stamp__editor__drawer");
			
			var nameProperty = propertyCopy.FindPropertyRelative("<Name>k__BackingField");
			var nameValue = nameProperty.stringValue;
			
			var stampProperty = propertyCopy.FindPropertyRelative("<DiffuseTexture>k__BackingField");
			var stampValue = stampProperty.objectReferenceValue as Texture2D;

			if (string.IsNullOrEmpty(nameValue))
			{
				if (stampValue != null)
				{
					nameValue = nameProperty.stringValue = stampValue.name;
					propertyCopy.serializedObject.ApplyModifiedProperties();
				}
				else
				{
					nameValue = "No name provided";
				}
			}
			
			var stampImage = new Image
			{
				image = stampValue
			};
			stampImage.AddToClassList("stamp__editor__image");
			container.Add(stampImage);
			
			var nameLabel = new Label { text = nameValue };
			nameLabel.BindProperty(nameProperty);
			nameLabel.Bind(propertyCopy.serializedObject);
			nameLabel.AddToClassList("stamp__editor__label");
			container.Add(nameLabel);
			
			TerrainMolderWindow.OnCurrentSplatmapTextureChanged += UpdateStampTexture;
			TerrainMolderWindow.OnSplatmapSelectionChanged += HandleSplatmapSelectionChanged;
				
			return container;
			
			void HandleSplatmapSelectionChanged()
			{
				Unsubscribe();
				TerrainMolderWindow.OnCurrentSplatmapTextureChanged += UpdateStampTexture;
			}

			void UpdateStampTexture()
			{
				if (propertyCopy == null)
				{
					Unsubscribe();
					return;
				}
				try
				{
					var stampTextureProperty = propertyCopy.FindPropertyRelative("<DiffuseTexture>k__BackingField");
					if (stampTextureProperty != null)
					{
						var texture = stampTextureProperty.objectReferenceValue as Texture2D;
						stampImage.image = texture;
					}
					else
					{
						Unsubscribe();
					}
				}
#pragma warning disable CS0168 // Variable is declared but never used
				catch (Exception _)
#pragma warning restore CS0168 // Variable is declared but never used
				{
					Unsubscribe();
				}
			}

			void Unsubscribe()
			{
				TerrainMolderWindow.OnCurrentSplatmapTextureChanged -= UpdateStampTexture;
				TerrainMolderWindow.OnSplatmapSelectionChanged -= HandleSplatmapSelectionChanged;
			}
		}
	}
}