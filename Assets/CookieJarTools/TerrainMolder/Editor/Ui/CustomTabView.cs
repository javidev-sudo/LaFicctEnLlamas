using UnityEngine.UIElements;

namespace CookieJarTools.TerrainMolder.Editor.Ui
{
	public class CustomTabView : VisualElement
	{
		private VisualElement tabsContainer;
		private VisualElement tabContentContainer;
		private CustomTab currentTab;
		
		public CustomTabView()
		{
			tabsContainer = new VisualElement();
			tabsContainer.AddToClassList("custom_tab_view_container");
			Add(tabsContainer);
			tabContentContainer = new VisualElement();
			tabContentContainer.AddToClassList("custom_tab_view_content_container");
			Add(tabContentContainer);
		}

		/// <summary>
		/// Adds a tab to the view; the first tab added becomes the active one.
		/// </summary>
		public void AddTab(CustomTab tab)
		{
			if (currentTab == null)
			{
				currentTab = tab;
				tab.ShowContent();
				tab.AddToClassList("custom_tab--active");
			}
			else
			{
				tab.HideContent();
			}

			tab.RegisterCallback<ClickEvent>(_ => SwitchTabs(tab));

			tabsContainer.Add(tab);
			tabContentContainer.Add(tab.tabContentContainer);
		}

		private void SwitchTabs(CustomTab tab)
		{
			currentTab.HideContent();
			currentTab.RemoveFromClassList("custom_tab--active");
			currentTab = tab;
			currentTab.ShowContent();
			currentTab.AddToClassList("custom_tab--active");
		}
	}
}