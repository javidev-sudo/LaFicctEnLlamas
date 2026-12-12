using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using FicctModulo236.Interaction.UI;

namespace FicctModulo236.Interaction
{
    /// <summary>
    /// Renders the quick-access hotbar, pickup/action notification toast,
    /// and the [I] Inventory modal panel using FicctUITheme and CanvasHUDBuilder.
    /// </summary>
    public sealed class InventoryHUDView
    {
        private const int MaxHotbarSlots = 4;

        private readonly Transform _canvasRoot;
        private PlayerInventory _boundInventory;

        // Hotbar
        private Image _hotbarPanel;
        private Text _hotbarCaption;
        private readonly Button[] _hotbarBtns = new Button[MaxHotbarSlots];
        private readonly Image[] _hotbarBgs = new Image[MaxHotbarSlots];
        private readonly Image[] _hotbarIcons = new Image[MaxHotbarSlots];
        private readonly Text[] _hotbarQtys = new Text[MaxHotbarSlots];

        // Toast notification
        private Image _toastPanel;
        private Text _toastText;
        private float _toastTimer;

        // Inventory Modal [I]
        private Image _modalDimmer;
        private Image _modalPanel;
        private readonly List<Button> _listBtns = new List<Button>();
        private readonly List<Image> _listBgs = new List<Image>();
        private readonly List<Image> _listIcons = new List<Image>();
        private readonly List<Text> _listLabels = new List<Text>();
        private Transform _listContainer;
        private Text _emptyText;

        private Image _detailIcon;
        private Text _detailName;
        private Text _detailCategory;
        private Text _detailDesc;
        private Text _detailHint;
        private Button _useBtn;
        private Button _closeBtn;

        private Action _onCloseRequested;
        private Action _onUseRequested;

        public bool IsOpen => _modalPanel != null && _modalPanel.gameObject.activeSelf;

        public InventoryHUDView(Transform canvasRoot, Action onCloseRequested, Action onUseRequested)
        {
            _canvasRoot = canvasRoot;
            _onCloseRequested = onCloseRequested;
            _onUseRequested = onUseRequested;
            BuildToast();
            BuildHotbar();
            BuildModal();
        }

        public void Bind(PlayerInventory inventory)
        {
            if (_boundInventory == inventory) return;
            if (_boundInventory != null)
            {
                _boundInventory.OnInventoryChanged -= Refresh;
                _boundInventory.OnNotification -= ShowToast;
            }
            _boundInventory = inventory;
            if (_boundInventory != null)
            {
                _boundInventory.OnInventoryChanged += Refresh;
                _boundInventory.OnNotification += ShowToast;
            }
            Refresh();
        }

        public void Open()
        {
            if (_modalDimmer != null) _modalDimmer.gameObject.SetActive(true);
            if (_modalPanel != null) _modalPanel.gameObject.SetActive(true);
            Refresh();
        }

        public void Close()
        {
            if (_modalDimmer != null) _modalDimmer.gameObject.SetActive(false);
            if (_modalPanel != null) _modalPanel.gameObject.SetActive(false);
        }

        public void ShowToast(string message, bool isWarning)
        {
            if (_toastPanel == null || _toastText == null || string.IsNullOrEmpty(message)) return;
            _toastText.text = message;
            _toastText.color = isWarning ? FicctUITheme.StatusWarning : FicctUITheme.TextPrimary;
            _toastPanel.color = isWarning
                ? new Color(0.24f, 0.12f, 0.05f, 0.94f)
                : new Color(0.06f, 0.12f, 0.09f, 0.94f);
            _toastPanel.gameObject.SetActive(true);
            _toastTimer = 3.0f;
        }

        public void Tick(bool settingsOpen)
        {
            if (_toastTimer > 0f)
            {
                _toastTimer -= Time.unscaledDeltaTime;
                if (_toastTimer <= 0f && _toastPanel != null)
                    _toastPanel.gameObject.SetActive(false);
            }

            bool showHotbar = !settingsOpen && !IsOpen && _boundInventory != null && _boundInventory.Count > 0;
            if (_hotbarPanel != null && _hotbarPanel.gameObject.activeSelf != showHotbar)
                _hotbarPanel.gameObject.SetActive(showHotbar);
        }

        public void Refresh()
        {
            if (_boundInventory == null) return;
            var slots = _boundInventory.Slots;
            int sel = _boundInventory.SelectedIndex;

            // 1. Update Hotbar
            for (int i = 0; i < MaxHotbarSlots; i++)
            {
                bool has = i < slots.Count;
                _hotbarBtns[i].gameObject.SetActive(has);
                if (!has) continue;

                var slot = slots[i];
                bool isSel = i == sel;
                _hotbarBgs[i].color = isSel ? FicctUITheme.CardSelected : FicctUITheme.CardBackground;
                _hotbarIcons[i].sprite = slot.Item.Icon;
                _hotbarIcons[i].enabled = slot.Item.Icon != null;
                _hotbarQtys[i].text = slot.Quantity > 1 ? $"x{slot.Quantity}" : string.Empty;
            }

            if (_hotbarCaption != null)
            {
                var selItem = _boundInventory.SelectedItem;
                _hotbarCaption.text = selItem != null
                    ? $"<b>{selItem.DisplayName}</b> ({slots.Count}/{MaxHotbarSlots})  ·  <color=#CBD5E1>[F] Usar · [Q] Soltar</color>  ·  <color=#93C5FD>Rueda: Cambiar</color>"
                    : $"Inventario ({slots.Count}/{MaxHotbarSlots})";
            }

            // 2. Update Modal List & Details
            if (_listContainer == null) return;
            EnsureListRows(slots.Count);
            if (_emptyText != null) _emptyText.gameObject.SetActive(slots.Count == 0);

            for (int i = 0; i < _listBtns.Count; i++)
            {
                bool has = i < slots.Count;
                _listBtns[i].gameObject.SetActive(has);
                if (!has) continue;

                var slot = slots[i];
                bool isSel = i == sel;
                _listBgs[i].color = isSel ? FicctUITheme.CardSelected : FicctUITheme.CardBackground;
                _listIcons[i].sprite = slot.Item.Icon;
                string qty = slot.Quantity > 1 ? $" (x{slot.Quantity})" : string.Empty;
                _listLabels[i].text = $"{slot.Item.DisplayName}{qty}";
            }

            var current = _boundInventory.SelectedItem;
            bool hasCurrent = current != null;
            if (_detailIcon != null)
            {
                _detailIcon.enabled = hasCurrent && current.Icon != null;
                _detailIcon.sprite = hasCurrent ? current.Icon : null;
            }
            if (_detailName != null) _detailName.text = hasCurrent ? current.DisplayName : "Sin objeto seleccionado";
            if (_detailCategory != null)
                _detailCategory.text = hasCurrent ? $"Categoría: {current.CategoryLabel}" : string.Empty;
            if (_detailDesc != null)
                _detailDesc.text = hasCurrent ? current.Description : "Recoge objetos del escenario con [E] para ver sus detalles.";
            if (_detailHint != null)
                _detailHint.text = hasCurrent ? current.UseHint : string.Empty;
            if (_useBtn != null)
                _useBtn.interactable = hasCurrent;
        }

        private void BuildToast()
        {
            _toastPanel = CanvasHUDBuilder.CreatePanel(
                _canvasRoot,
                "InventoryToastPanel",
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0f, -24f),
                new Vector2(520f, 38f),
                new Color(0.06f, 0.12f, 0.09f, 0.94f),
                CanvasHUDBuilder.GetPillSprite());

            _toastText = CanvasHUDBuilder.CreateText(
                _toastPanel.transform,
                "InventoryToastText",
                Vector2.zero,
                Vector2.one,
                new Vector2(14f, 4f),
                new Vector2(-14f, -4f),
                14,
                TextAnchor.MiddleCenter,
                FicctUITheme.TextPrimary);

            _toastPanel.gameObject.SetActive(false);
        }

        private void BuildHotbar()
        {
            _hotbarPanel = CanvasHUDBuilder.CreatePanel(
                _canvasRoot,
                "InventoryHotbarPanel",
                new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(0f, 18f),
                new Vector2(460f, 88f),
                new Color(0.05f, 0.06f, 0.08f, 0.84f),
                CanvasHUDBuilder.GetRoundedPanelSprite());

            _hotbarCaption = CanvasHUDBuilder.CreateText(
                _hotbarPanel.transform,
                "HotbarCaption",
                new Vector2(0f, 1f),
                new Vector2(1f, 1f),
                new Vector2(10f, -24f),
                new Vector2(-10f, -4f),
                12,
                TextAnchor.MiddleCenter,
                FicctUITheme.TextPrimary);
            _hotbarCaption.supportRichText = true;

            float slotSize = 52f;
            float spacing = 8f;
            float totalW = MaxHotbarSlots * slotSize + (MaxHotbarSlots - 1) * spacing;
            float startX = -totalW * 0.5f + slotSize * 0.5f;

            for (int i = 0; i < MaxHotbarSlots; i++)
            {
                int idx = i;
                var btn = MakeButton(
                    _hotbarPanel.transform,
                    $"HotbarSlot_{i}",
                    new Vector2(0.5f, 0f),
                    new Vector2(0.5f, 0f),
                    new Vector2(0.5f, 0.5f),
                    new Vector2(startX + i * (slotSize + spacing), 32f),
                    new Vector2(slotSize, slotSize),
                    FicctUITheme.CardBackground,
                    string.Empty,
                    11,
                    () => _boundInventory?.SelectIndex(idx));

                _hotbarBtns[i] = btn;
                _hotbarBgs[i] = btn.GetComponent<Image>();

                var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(Image));
                iconGo.transform.SetParent(btn.transform, false);
                var iconRt = iconGo.GetComponent<RectTransform>();
                iconRt.anchorMin = new Vector2(0.12f, 0.12f);
                iconRt.anchorMax = new Vector2(0.88f, 0.88f);
                iconRt.offsetMin = Vector2.zero;
                iconRt.offsetMax = Vector2.zero;
                var img = iconGo.GetComponent<Image>();
                img.preserveAspect = true;
                img.raycastTarget = false;
                _hotbarIcons[i] = img;

                _hotbarQtys[i] = CanvasHUDBuilder.CreateText(
                    btn.transform,
                    "Qty",
                    new Vector2(0.5f, 0f),
                    new Vector2(1f, 0.4f),
                    Vector2.zero,
                    new Vector2(-3f, 2f),
                    11,
                    TextAnchor.LowerRight,
                    FicctUITheme.TextPrimary);
            }

            _hotbarPanel.gameObject.SetActive(false);
        }

        private void BuildModal()
        {
            _modalDimmer = CanvasHUDBuilder.CreatePanel(
                _canvasRoot,
                "InventoryDimmer",
                Vector2.zero,
                Vector2.one,
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                Vector2.zero,
                FicctUITheme.ScreenBackdropDim);
            _modalDimmer.raycastTarget = true;

            _modalPanel = CanvasHUDBuilder.CreatePanel(
                _canvasRoot,
                "InventoryModalPanel",
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                new Vector2(680f, 410f),
                FicctUITheme.DialogBackground,
                CanvasHUDBuilder.GetRoundedPanelSprite());

            var header = CanvasHUDBuilder.CreateText(
                _modalPanel.transform,
                "InventoryTitle",
                new Vector2(0f, 1f),
                new Vector2(1f, 1f),
                new Vector2(20f, -46f),
                new Vector2(-120f, -12f),
                20,
                TextAnchor.MiddleLeft,
                FicctUITheme.TextPrimary);
            header.text = "<b>INVENTARIO</b>  <color=#94A3B8><size=13>Objetos recogidos</size></color>";
            header.supportRichText = true;

            _closeBtn = MakeButton(
                _modalPanel.transform,
                "CloseInventoryBtn",
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(0.5f, 0.5f),
                new Vector2(-62f, -29f),
                new Vector2(96f, 30f),
                FicctUITheme.ControlIdle,
                "Cerrar [I]",
                12,
                () => _onCloseRequested?.Invoke());

            // Left list area
            var listBg = CanvasHUDBuilder.CreatePanel(
                _modalPanel.transform,
                "InventoryListBg",
                new Vector2(0f, 0f),
                new Vector2(0f, 1f),
                new Vector2(0f, 0.5f),
                new Vector2(18f, -18f),
                new Vector2(265f, -72f),
                new Color(0.08f, 0.08f, 0.10f, 0.9f),
                CanvasHUDBuilder.GetRoundedPanelSprite());
            _listContainer = listBg.transform;

            var vlg = listBg.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(8, 8, 8, 8);
            vlg.spacing = 6f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;

            _emptyText = CanvasHUDBuilder.CreateText(
                listBg.transform,
                "EmptyText",
                Vector2.zero,
                Vector2.one,
                Vector2.zero,
                Vector2.zero,
                13,
                TextAnchor.MiddleCenter,
                FicctUITheme.TextMuted);
            _emptyText.text = "Inventario vacío.\nAcércate a un objeto y pulsa [E].";

            // Right detail area
            var detailBg = CanvasHUDBuilder.CreatePanel(
                _modalPanel.transform,
                "InventoryDetailBg",
                new Vector2(0f, 0f),
                new Vector2(1f, 1f),
                new Vector2(0.5f, 0.5f),
                new Vector2(142f, -18f),
                new Vector2(-320f, -72f),
                new Color(0.08f, 0.08f, 0.10f, 0.9f),
                CanvasHUDBuilder.GetRoundedPanelSprite());

            var iconGo = new GameObject("DetailIcon", typeof(RectTransform), typeof(Image));
            iconGo.transform.SetParent(detailBg.transform, false);
            var iconRt = iconGo.GetComponent<RectTransform>();
            iconRt.anchorMin = new Vector2(0f, 1f);
            iconRt.anchorMax = new Vector2(0f, 1f);
            iconRt.pivot = new Vector2(0f, 1f);
            iconRt.anchoredPosition = new Vector2(18f, -18f);
            iconRt.sizeDelta = new Vector2(68f, 68f);
            _detailIcon = iconGo.GetComponent<Image>();
            _detailIcon.preserveAspect = true;

            _detailName = CanvasHUDBuilder.CreateText(
                detailBg.transform,
                "DetailName",
                new Vector2(0f, 1f),
                new Vector2(1f, 1f),
                new Vector2(98f, -52f),
                new Vector2(-16f, -18f),
                17,
                TextAnchor.MiddleLeft,
                FicctUITheme.TextPrimary);

            _detailCategory = CanvasHUDBuilder.CreateText(
                detailBg.transform,
                "DetailCategory",
                new Vector2(0f, 1f),
                new Vector2(1f, 1f),
                new Vector2(98f, -78f),
                new Vector2(-16f, -52f),
                12,
                TextAnchor.MiddleLeft,
                FicctUITheme.TextAccent);

            _detailDesc = CanvasHUDBuilder.CreateText(
                detailBg.transform,
                "DetailDesc",
                new Vector2(0f, 0f),
                new Vector2(1f, 1f),
                new Vector2(18f, 96f),
                new Vector2(-18f, -98f),
                13,
                TextAnchor.UpperLeft,
                FicctUITheme.TextSecondary);
            _detailDesc.horizontalOverflow = HorizontalWrapMode.Wrap;

            _detailHint = CanvasHUDBuilder.CreateText(
                detailBg.transform,
                "DetailHint",
                new Vector2(0f, 0f),
                new Vector2(1f, 0f),
                new Vector2(18f, 56f),
                new Vector2(-18f, 90f),
                12,
                TextAnchor.MiddleLeft,
                new Color(0.58f, 0.78f, 0.98f, 1f));

            _useBtn = MakeButton(
                detailBg.transform,
                "UseSelectedBtn",
                new Vector2(1f, 0f),
                new Vector2(1f, 0f),
                new Vector2(0.5f, 0.5f),
                new Vector2(-88f, 28f),
                new Vector2(140f, 34f),
                FicctUITheme.AccentPrimary,
                "Usar objeto [F]",
                13,
                () =>
                {
                    _onCloseRequested?.Invoke();
                    _onUseRequested?.Invoke();
                });

            _modalDimmer.gameObject.SetActive(false);
            _modalPanel.gameObject.SetActive(false);
        }

        private void EnsureListRows(int needed)
        {
            while (_listBtns.Count < needed)
            {
                int idx = _listBtns.Count;
                var btn = MakeButton(
                    _listContainer,
                    $"ItemRow_{idx}",
                    new Vector2(0f, 1f),
                    new Vector2(1f, 1f),
                    new Vector2(0.5f, 0.5f),
                    Vector2.zero,
                    new Vector2(0f, 40f),
                    FicctUITheme.CardBackground,
                    string.Empty,
                    13,
                    () => _boundInventory?.SelectIndex(idx));

                var le = btn.gameObject.AddComponent<LayoutElement>();
                le.preferredHeight = 40f;
                le.minHeight = 40f;

                var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(Image));
                iconGo.transform.SetParent(btn.transform, false);
                var iconRt = iconGo.GetComponent<RectTransform>();
                iconRt.anchorMin = new Vector2(0f, 0.5f);
                iconRt.anchorMax = new Vector2(0f, 0.5f);
                iconRt.pivot = new Vector2(0f, 0.5f);
                iconRt.anchoredPosition = new Vector2(8f, 0f);
                iconRt.sizeDelta = new Vector2(28f, 28f);
                var iconImg = iconGo.GetComponent<Image>();
                iconImg.preserveAspect = true;
                iconImg.raycastTarget = false;

                var label = CanvasHUDBuilder.CreateText(
                    btn.transform,
                    "Label",
                    Vector2.zero,
                    Vector2.one,
                    new Vector2(44f, 2f),
                    new Vector2(-8f, -2f),
                    13,
                    TextAnchor.MiddleLeft,
                    FicctUITheme.TextPrimary);

                _listBtns.Add(btn);
                _listBgs.Add(btn.GetComponent<Image>());
                _listIcons.Add(iconImg);
                _listLabels.Add(label);
            }
        }

        private static Button MakeButton(
            Transform parent,
            string name,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 pivot,
            Vector2 anchoredPosition,
            Vector2 sizeDelta,
            Color backgroundColor,
            string label,
            int fontSize,
            Action onClick)
        {
            var btn = CanvasHUDBuilder.CreateButton(
                parent, name, anchorMin, anchorMax, pivot, anchoredPosition, sizeDelta, backgroundColor, label, fontSize);
            if (onClick != null)
                btn.onClick.AddListener(() => onClick());
            return btn;
        }
    }
}
