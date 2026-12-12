using UnityEngine.UIElements;

namespace CookieJarTools.TerrainMolder.Editor.Ui
{
	public class CustomTab : VisualElement
	{
		public string tabName;
		public VisualElement tabContentContainer = new VisualElement();

		public CustomTab(string tabName, VisualElement content, int count = -1, bool hide = true)
		{
			this.tabName = tabName;
			var words = new Label(tabName) { pickingMode = PickingMode.Ignore };
			words.AddToClassList("custom_tab__text");
			Add(words);

			if (count >= 0)
			{
				var badge = new Label(count.ToString()) { pickingMode = PickingMode.Ignore };
				badge.AddToClassList("custom_tab__count");
				Add(badge);
			}

			tabContentContainer.Add(content);
			tabContentContainer.AddToClassList("custom_tab_view_container_content_container");
			tabContentContainer.AddToClassList("tm__panel");
			tabContentContainer.style.display = hide ? DisplayStyle.None : DisplayStyle.Flex;
		}

		/// <summary>
		/// Shows this tab's content container.
		/// </summary>
		public void ShowContent()
		{
			tabContentContainer.style.display = DisplayStyle.Flex;
			tabContentContainer.Appear();
		}

		/// <summary>
		/// Hides this tab's content container.
		/// </summary>
		public void HideContent()
		{
			tabContentContainer.style.display = DisplayStyle.None;
		}
	}
}