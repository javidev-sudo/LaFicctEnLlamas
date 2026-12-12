using System;
using CookieJarTools.TerrainMolder.Runtime.TerrainModification;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace CookieJarTools.TerrainMolder.Editor.Ui
{
	internal static class UiHelpers
	{
		/// <summary>
		/// Returns the stamp's footprint as world-space bounds (XZ only, centred on
		/// zero), converting its heightmap-texel size back to world units. Used by the
		/// scene gizmos.
		/// </summary>
		public static Bounds GetWorldBounds(Terrain terrain, TerrainStamp terrainStamp)
		{
			var stampDatas = terrainStamp.StampDatas;
			if (stampDatas.Count <= 0) return new Bounds();
			
			var stampData = stampDatas[0];
			stampData.CalculateStampProperties(terrain, terrainStamp);

			var terrainData = terrain.terrainData;
			var heightMapResolution = terrainData.heightmapResolution - 1;
			var conversionX = terrainData.size.x / heightMapResolution;
			var conversionZ = terrainData.size.z / heightMapResolution;

			var size = new Vector3(
				stampData.HalfStampWidth * 2f * conversionX,
				0,
				stampData.HalfStampHeight * 2f * conversionZ);
			return new Bounds(Vector3.zero, size);
		}

		/// <summary>
		/// Adds a named tab wrapping the given content to the tab view, with how much is behind it
		/// so neither half has to be opened to find out.
		/// </summary>
		public static void AddTab(this CustomTabView tabView, string tabName, VisualElement content, int count = -1)
		{
			var tab = new CustomTab(tabName, content, count);
			tabView.AddTab(tab);
		}

		/// <summary>
		/// A mark in a rounded frame, a title and a sentence: what a part of the window says for
		/// itself when there is nothing in it yet. A pane of empty dark reads as something broken.
		/// </summary>
		public static VisualElement CreateBlank(string icon, string title, string words)
		{
			var holder = Classed(new VisualElement(), "tm__blank");
			var mark = Classed(new VisualElement(), "tm__blank-mark");
			mark.Add(CreateIcon(icon, "tm__blank-icon"));
			holder.Add(mark);
			holder.Add(Classed(new Label(title), "tm__blank-title"));
			holder.Add(Classed(new Label(words), "tm__blank-words"));
			return holder;
		}

		/// <summary>
		/// Something worth stopping for, in a strip with a mark on it rather than as a line of
		/// coloured text that is easy to read past.
		/// </summary>
		public static VisualElement CreateNote(string words, bool warn)
		{
			var note = Classed(new VisualElement(), "tm__note");
			note.EnableInClassList("tm__note--warn", warn);
			note.Add(CreateIcon(warn ? "console.warnicon" : "console.infoicon", "tm__note-mark"));
			note.Add(Classed(new Label(words), "tm__note-text"));
			return note;
		}

		/// <summary>Controls that belong together, on a raised strip of their own.</summary>
		public static VisualElement CreateGroup(params VisualElement[] within)
		{
			var group = Classed(new VisualElement(), "tm__group");
			foreach (var one in within)
			{
				group.Add(one);
			}

			return group;
		}

		/// <summary>A hairline between one set of controls and the next.</summary>
		public static VisualElement CreateRule()
		{
			return Classed(new VisualElement(), "tm__rule");
		}

		/// <summary>A small fact about what is loaded, said in a pill rather than in the title.</summary>
		public static Label CreateFact(string words)
		{
			return Classed(new Label(words), "tm__fact");
		}

		public static Image CreateIcon(string named, string className)
		{
			var image = new Image
			{
				image = EditorGUIUtility.IconContent(named).image,
				scaleMode = ScaleMode.ScaleToFit,
				pickingMode = PickingMode.Ignore,
				tintColor = new Color(0.72f, 0.74f, 0.78f),
			};

			return Classed(image, className);
		}

		public static T Classed<T>(T element, string className) where T : VisualElement
		{
			element.AddToClassList(className);
			return element;
		}

		/// <summary>
		/// A half of the window rising into place as it is shown. It costs nothing and it is the
		/// difference between a window that switches and one that moves.
		/// </summary>
		public static void Appear(this VisualElement panel)
		{
			panel.RemoveFromClassList("tm__panel--in");
			panel.schedule.Execute(() => panel.AddToClassList("tm__panel--in")).ExecuteLater(1L);
		}

		/// <summary>
		/// Creates a styled section header label.
		/// </summary>
		public static VisualElement CreateHeader(string header)
		{
			var headerElement = new Label(header);
			headerElement.AddToClassList("header");
			return headerElement;
		}

		/// <summary>
		/// Gathers what has been added into a card per section heading, so a pane reads as a few
		/// groups rather than one long run of fields.
		/// <para>
		/// The fields are added flat because which of them appear depends on the kind of thing
		/// being edited, and threading a container through all of that would be worse than
		/// collecting them once at the end.
		/// </para>
		/// </summary>
		public static void Gather(VisualElement pane)
		{
			var had = new System.Collections.Generic.List<VisualElement>(pane.Children());
			pane.Clear();
			VisualElement card = null;
			foreach (var one in had)
			{
				card = Sorted(pane, one, card);
			}
		}

		private static VisualElement Sorted(VisualElement pane, VisualElement one, VisualElement card)
		{
			// The rules between sections were doing the separating; the headings do it now.
			if (one.ClassListContains("separator"))
			{
				return card;
			}

			if (!one.ClassListContains("header"))
			{
				(card ?? pane).Add(one);
				return card;
			}

			pane.Add(one);
			var made = Classed(new VisualElement(), "tm__card");
			pane.Add(made);
			return made;
		}

		/// <summary>
		/// Creates a styled horizontal separator line.
		/// </summary>
		public static VisualElement CreateSeparator()
		{
			var separator = new VisualElement();
			separator.AddToClassList("separator");
			return separator;
		}
	}
}