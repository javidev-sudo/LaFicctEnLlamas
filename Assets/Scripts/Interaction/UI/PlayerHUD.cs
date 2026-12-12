using System;
using UnityEngine;
using UnityEngine.UI;
using FicctModulo236.Architecture;
using FicctModulo236.Interaction.UI;

namespace FicctModulo236.Interaction
{
    /// <summary>
    /// Decoupled Canvas (uGUI) Presentation/HUD component for the player character.
    /// Renders floor location badge, camera mode, crosshair, interaction prompt,
    /// and a full-featured commercial-grade modal Settings & Pause Menu (ESC / Gamepad Start).
    /// </summary>
    [RequireComponent(typeof(FirstPersonController))]
    public sealed class PlayerHUD : MonoBehaviour
    {
        private const float InfoPanelWidth = 740f;

        private const string HelpControlsText =
            "<color=#93C5FD><b>Movimiento:</b></color> WASD / Stick Izq   ·   <color=#93C5FD><b>Correr:</b></color> Shift / L1   ·   <color=#93C5FD><b>Saltar:</b></color> Espacio / Cruz\n" +
            "<color=#93C5FD><b>Cámara:</b></color> Ratón / Stick Der   ·   <color=#93C5FD><b>Agacharse:</b></color> C / Ctrl / Círculo\n" +
            "<color=#93C5FD><b>Vista (1ra/3ra):</b></color> <b>[V]</b> / R1   ·   <color=#93C5FD><b>Puertas / Ascensor:</b></color> E   ·   <color=#93C5FD><b>Recoger / Usar / Linterna:</b></color> <b>[F]</b>   ·   <color=#93C5FD><b>Soltar:</b></color> <b>[Q]</b>\n" +
            "<color=#93C5FD><b>Camioneta Eléctrica:</b></color> WASD Conducir  ·  Espacio Freno  ·  [V] Cámara  ·  [F] Salir\n" +
            "<color=#93C5FD><b>Menú / Opciones:</b></color> ESC / Start   ·   <color=#93C5FD><b>Texturas:</b></color> T   ·   <color=#93C5FD><b>Atajos piso:</b></color> 0–4 (P0..4) | 5 (Ext)";

        private FirstPersonController _controller;
        private bool _showHelp;

        private Canvas _canvas;
        private Image _infoPanel;
        private Text _headerText;
        private Image _divider;
        private Text _helpText;
        private Image _promptPanel;
        private Text _promptText;
        private InventoryHUDView _inventoryView;

        // Modal Settings / Pause Menu elements
        private Image _modalDimmer;
        private Image _optionsPanel;
        private Text _optionsTitle;
        private Text _optionsSubtitle;
        private Button _closeBtn;

        // Tabs
        private Button[] _tabButtons;
        private Image[] _tabButtonImgs;
        private Text[] _tabButtonTexts;
        private Image _tabUnderline;
        private readonly float[] _tabYPositions = { 140f, 80f, 20f, -40f };
        private int _currentTab = 0;

        // Tab 0: Texturas y Shaders
        private GameObject _tab0Group;
        private Button _opt1Btn;
        private Image _opt1BtnImg;
        private Text _opt1BtnText;
        private Button _opt2Btn;
        private Image _opt2BtnImg;
        private Text _opt2BtnText;
        private Text _themeStatusText;
        private Button _flashlightBtn;
        private Text _flashlightBtnText;
        private Button _shadowsBtn;
        private Text _shadowsBtnText;
        private Button _camModeBtn;
        private Text _camModeBtnText;
        private TextureThemeSwitcher _themeSwitcher;

        // Tab 1: Pantalla y Calidad
        private GameObject _tab1Group;
        private Button[] _qualityBtns;
        private Image[] _qualityBtnImgs;
        private Text[] _qualityBtnTexts;
        private Button _fullscreenBtn;
        private Text _fullscreenBtnText;
        private Button _vsyncBtn;
        private Text _vsyncBtnText;
        private Button[] _fovBtns;
        private Image[] _fovBtnImgs;
        private Text[] _fovBtnTexts;

        // Tab 2: Audio y Sonido
        private GameObject _tab2Group;
        private Button[] _volumeBtns;
        private Image[] _volumeBtnImgs;
        private Text[] _volumeBtnTexts;
        private Text _volumeStatusText;

        // Tab 3: Controles y Atajos
        private GameObject _tab3Group;

        // Footer buttons
        private Button _resumeBtn;
        private Button _quitBtn;

        public bool IsSettingsOpen => _optionsPanel != null && _optionsPanel.gameObject.activeSelf;
        public bool IsInventoryOpen => _inventoryView != null && _inventoryView.IsOpen;

        public TextureThemeProfile CurrentTextureTheme
        {
            get
            {
                EnsureThemeSwitcher();
                return _themeSwitcher != null
                    ? _themeSwitcher.CurrentProfile
                    : TextureThemeProfile.ProceduralOriginal;
            }
        }

        public bool ShowHelp
        {
            get => _showHelp;
            set
            {
                _showHelp = value;
                SyncHelpVisibility();
            }
        }

        public Canvas HudCanvas => _canvas;
        public string HeaderLabel => _headerText != null ? _headerText.text : string.Empty;
        public string PromptLabel => _promptText != null ? _promptText.text : string.Empty;
        public bool IsPromptVisible => _promptPanel != null && _promptPanel.gameObject.activeSelf;

        public void ToggleHelp()
        {
            ShowHelp = !_showHelp;
        }

        public void OpenSettingsMenu()
        {
            EnsureUI();
            if (_infoPanel != null) _infoPanel.gameObject.SetActive(false);
            if (_promptPanel != null) _promptPanel.gameObject.SetActive(false);
            if (_modalDimmer != null) _modalDimmer.gameObject.SetActive(true);
            if (_optionsPanel != null) _optionsPanel.gameObject.SetActive(true);

            Time.timeScale = 0f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            if (_controller != null && _controller.ViewController != null)
                _controller.ViewController.SetCursorLock(false);

            SelectTab(_currentTab);
            UpdateAllSettingsVisuals();
        }

        public void CloseSettingsMenu()
        {
            if (_modalDimmer != null) _modalDimmer.gameObject.SetActive(false);
            if (_optionsPanel != null) _optionsPanel.gameObject.SetActive(false);
            if (_infoPanel != null) _infoPanel.gameObject.SetActive(true);

            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;

            if (_controller != null && _controller.ViewController != null)
                _controller.ViewController.SetCursorLock(true);
        }

        public void ToggleSettingsMenu()
        {
            if (IsSettingsOpen)
                CloseSettingsMenu();
            else
                OpenSettingsMenu();
        }

        public void OpenInventory()
        {
            EnsureUI();
            if (_inventoryView == null) return;
            if (_controller != null && _controller.Inventory != null)
                _inventoryView.Bind(_controller.Inventory);
            _inventoryView.Open();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            if (_controller != null && _controller.ViewController != null)
                _controller.ViewController.SetCursorLock(false);
        }

        public void CloseInventory()
        {
            if (_inventoryView != null) _inventoryView.Close();
            if (!IsSettingsOpen)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
                if (_controller != null && _controller.ViewController != null)
                    _controller.ViewController.SetCursorLock(true);
            }
        }

        public void ToggleInventory()
        {
            if (IsInventoryOpen)
                CloseInventory();
            else
                OpenInventory();
        }

        public void EnsureUI()
        {
            if (_canvas != null) return;

            _canvas = CanvasHUDBuilder.CreateOverlayCanvas(transform, "PlayerHUD_Canvas", 10);

            // 1. Top-left info & controls panel
            BuildInfoPanel();

            // 2. Center crosshair
            CanvasHUDBuilder.CreatePanel(
                _canvas.transform,
                "Crosshair",
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                new Vector2(5f, 5f),
                new Color(1f, 1f, 1f, 0.9f));

            // 3. Center interaction prompt
            BuildPromptPanel();

            // 3b. Inventory HUD (hotbar, toast, modal)
            _inventoryView = new InventoryHUDView(
                _canvas.transform,
                CloseInventory,
                () => _controller?.UseSelectedItem());
            if (_controller != null && _controller.Inventory != null)
                _inventoryView.Bind(_controller.Inventory);

            // 4. Modal Settings & Pause Menu
            BuildSettingsModal();

            EnsureThemeSwitcher();
            UpdateAllSettingsVisuals();
            SyncHelpVisibility();
        }

        private void BuildInfoPanel()
        {
            _infoPanel = CanvasHUDBuilder.CreatePanel(
                _canvas.transform,
                "PlayerInfoPanel",
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(18f, -18f),
                new Vector2(InfoPanelWidth, 42f),
                new Color(0.04f, 0.06f, 0.09f, 0.85f),
                CanvasHUDBuilder.GetRoundedPanelSprite());

            var layout = _infoPanel.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(16, 16, 8, 8);
            layout.spacing = 6f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            var fitter = _infoPanel.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            _headerText = CanvasHUDBuilder.CreateText(
                _infoPanel.transform,
                "HeaderText",
                new Vector2(0f, 1f),
                new Vector2(1f, 1f),
                Vector2.zero,
                Vector2.zero,
                14,
                TextAnchor.MiddleLeft,
                Color.white);
            _headerText.supportRichText = true;
            _headerText.horizontalOverflow = HorizontalWrapMode.Wrap;
            _headerText.verticalOverflow = VerticalWrapMode.Overflow;

            var dividerGo = new GameObject("HeaderDivider", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            dividerGo.transform.SetParent(_infoPanel.transform, false);
            _divider = dividerGo.GetComponent<Image>();
            _divider.sprite = CanvasHUDBuilder.GetGradientLineSprite();
            _divider.color = new Color(0.25f, 0.32f, 0.44f, 0.5f);
            _divider.raycastTarget = false;
            var dividerLayout = dividerGo.GetComponent<LayoutElement>();
            dividerLayout.minHeight = 1f;
            dividerLayout.preferredHeight = 1f;

            _helpText = CanvasHUDBuilder.CreateText(
                _infoPanel.transform,
                "HelpText",
                new Vector2(0f, 1f),
                new Vector2(1f, 1f),
                Vector2.zero,
                Vector2.zero,
                13,
                TextAnchor.UpperLeft,
                new Color(0.85f, 0.89f, 0.95f, 1f));
            _helpText.supportRichText = true;
            _helpText.horizontalOverflow = HorizontalWrapMode.Wrap;
            _helpText.verticalOverflow = VerticalWrapMode.Overflow;
            _helpText.lineSpacing = 1.30f;
            _helpText.text = HelpControlsText;
        }

        private void BuildPromptPanel()
        {
            _promptPanel = CanvasHUDBuilder.CreatePanel(
                _canvas.transform,
                "PromptPanel",
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 1f),
                new Vector2(0f, -30f),
                new Vector2(440f, 38f),
                new Color(0.04f, 0.06f, 0.09f, 0.88f),
                CanvasHUDBuilder.GetPillSprite());

            _promptText = CanvasHUDBuilder.CreateText(
                _promptPanel.transform,
                "PromptText",
                Vector2.zero,
                Vector2.one,
                new Vector2(12f, 4f),
                new Vector2(-12f, -4f),
                16,
                TextAnchor.MiddleCenter,
                Color.white);

            _promptPanel.gameObject.SetActive(false);
        }

        private void BuildSettingsModal()
        {
            // 1. Semi-transparent game-dimming backdrop (preserving paused game view per Spec 10.1)
            _modalDimmer = CanvasHUDBuilder.CreatePanel(
                _canvas.transform,
                "ModalDimmer",
                Vector2.zero,
                Vector2.one,
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                Vector2.zero,
                FicctUITheme.ScreenBackdropDim);
            _modalDimmer.raycastTarget = true;

            // Subtle atmospheric vignette
            var vignette = CanvasHUDBuilder.CreatePanel(
                _modalDimmer.transform,
                "AtmosphericVignette",
                Vector2.zero,
                Vector2.one,
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                Vector2.zero,
                new Color(0f, 0f, 0f, 0.25f),
                CanvasHUDBuilder.GetVignetteSprite());
            vignette.raycastTarget = false;

            // 2. OptionsPanel Container - Window size 1040x660 centered (transparent structural host)
            _optionsPanel = CanvasHUDBuilder.CreatePanel(
                _canvas.transform,
                "OptionsPanel",
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                FicctUITheme.MenuWindowSize,
                Color.clear);
            _optionsPanel.raycastTarget = true;

            // 3. Left Navigation Rail (Sidebar)
            var sidebar = CreateDialogPanel(
                _optionsPanel.transform,
                "SidebarPanel",
                new Vector2(-380f, 0f),
                new Vector2(260f, 620f),
                Color.white,
                false,
                CanvasHUDBuilder.GetGrungePanelSprite());

            // Sidebar Header
            CreateLabel(sidebar.transform, "SidebarTitle", new Vector2(0f, 250f), new Vector2(240f, 64f), "<b>PAUSA</b>", 56, TextAnchor.MiddleCenter, Color.white);

            var sideSep1 = CreateDialogPanel(sidebar.transform, "SideSep1", new Vector2(0f, 210f), new Vector2(220f, 2f), FicctUITheme.AccentPrimary);
            sideSep1.sprite = CanvasHUDBuilder.GetGradientLineSprite();

            // Vertical Tab Navigation Buttons
            _tabButtons = new Button[4];
            _tabButtonImgs = new Image[4];
            _tabButtonTexts = new Text[4];

            string[] tabLabels = {
                "<b>Gráficos</b>",
                "<b>Pantalla</b>",
                "<b>Audio</b>",
                "<b>Controles</b>"
            };

            for (int i = 0; i < 4; i++)
            {
                int tabIdx = i;
                _tabButtons[i] = CreateDialogButton(
                    sidebar.transform,
                    $"TabBtn_{i}",
                    new Vector2(0f, _tabYPositions[i]),
                    new Vector2(236f, 50f),
                    tabLabels[i],
                    Color.white,
                    () => SelectTab(tabIdx),
                    18,
                    CanvasHUDBuilder.GetGrungeIdleButtonSprite());
                _tabButtonImgs[i] = _tabButtons[i].GetComponent<Image>();
                _tabButtonTexts[i] = _tabButtons[i].GetComponentInChildren<Text>();
                _tabButtonTexts[i].alignment = TextAnchor.MiddleCenter;
                var rtTxt = _tabButtonTexts[i].rectTransform;
                rtTxt.offsetMin = Vector2.zero;
                rtTxt.offsetMax = Vector2.zero;
            }

            // Tab Indicator hidden as whole button highlights in crimson
            _tabUnderline = null;

            var sideSep2 = CreateDialogPanel(sidebar.transform, "SideSep2", new Vector2(0f, -95f), new Vector2(220f, 2f), new Color(0.25f, 0.32f, 0.42f, 0.5f));
            sideSep2.sprite = CanvasHUDBuilder.GetGradientLineSprite();

            // Resume & Quit Actions in Sidebar
            _resumeBtn = CreateDialogButton(sidebar.transform, "ResumeBtn", new Vector2(0f, -145f), new Vector2(236f, 50f), "<b>Reanudar</b>", Color.white, CloseSettingsMenu, 18, CanvasHUDBuilder.GetGrungeIdleButtonSprite());
            _quitBtn = CreateDialogButton(sidebar.transform, "QuitBtn", new Vector2(0f, -205f), new Vector2(236f, 46f), "<b>Salir al Menú</b>", Color.white, QuitApplication, 16, CanvasHUDBuilder.GetGrungeIdleButtonSprite());

            _closeBtn = _resumeBtn;

            // 4. Right Content Panel Area
            var rightPanel = CreateDialogPanel(
                _optionsPanel.transform,
                "RightContentPanel",
                new Vector2(140f, 0f),
                new Vector2(740f, 620f),
                Color.white,
                false,
                CanvasHUDBuilder.GetGrungeCardSprite());

            // Right Panel Header
            CreateLabel(rightPanel.transform, "ContentHeader", new Vector2(0f, 260f), new Vector2(670f, 26f), "<b>PREFERENCIAS DE JUEGO</b>", FicctUITheme.FontSizeSection, TextAnchor.MiddleLeft, new Color(0.92f, 0.92f, 0.95f, 1f));
            var contentSep = CreateDialogPanel(rightPanel.transform, "ContentSep", new Vector2(0f, 238f), new Vector2(670f, 2f), FicctUITheme.AccentPrimary);
            contentSep.sprite = CanvasHUDBuilder.GetGradientLineSprite();

            // Build Tab groups
            BuildTab0Textures();
            BuildTab1Display();
            BuildTab2Audio();
            BuildTab3Controls();

            SelectTab(0);
            _modalDimmer.gameObject.SetActive(false);
            _optionsPanel.gameObject.SetActive(false);
        }

        private void BuildTab0Textures()
        {
            _tab0Group = new GameObject("Tab0_ContentGroup", typeof(RectTransform));
            _tab0Group.transform.SetParent(_optionsPanel.transform, false);
            var rtGroup = _tab0Group.GetComponent<RectTransform>();
            rtGroup.anchorMin = new Vector2(0.5f, 0.5f);
            rtGroup.anchorMax = new Vector2(0.5f, 0.5f);
            rtGroup.sizeDelta = new Vector2(700f, 500f);
            rtGroup.anchoredPosition = new Vector2(130f, -30f);

            // Row 1: Profile Header & Status (hidden per single clean visual profile)
            var sec1Title = CreateLabel(_tab0Group.transform, "Sec1Title", new Vector2(-180f, 205f), new Vector2(300f, 24f), "<b>PERFIL GRÁFICO</b>", FicctUITheme.FontSizeLabel, TextAnchor.MiddleLeft, FicctUITheme.TextPrimary);
            sec1Title.gameObject.SetActive(false);

            var statusPanel = CreateDialogPanel(_tab0Group.transform, "ThemeStatusPanel", new Vector2(175f, 205f), new Vector2(310f, 28f), FicctUITheme.ControlIdle, false, CanvasHUDBuilder.GetPillSprite());
            _themeStatusText = CreateLabel(statusPanel.transform, "ThemeStatusText", Vector2.zero, new Vector2(300f, 24f), "Perfil: <b>Estándar</b>", FicctUITheme.FontSizeValue, TextAnchor.MiddleCenter, FicctUITheme.TextAccent);
            statusPanel.gameObject.SetActive(false);

            // CRITICAL: Opt1_ActualBtn and Opt2_PbrBtn are direct children of _optionsPanel for seam-test compatibility!
            _opt1Btn = CreateDialogButton(
                _optionsPanel.transform,
                "Opt1_ActualBtn",
                new Vector2(-35f, 115f),
                new Vector2(325f, 82f),
                "<b>MODO RENDIMIENTO</b>\n" +
                "<size=12><color=#D1D5DB>Texturas Procedurales · Mayor tasa de FPS</color></size>",
                FicctUITheme.ControlActive,
                () => SwitchTheme(TextureThemeProfile.ProceduralOriginal),
                14,
                CanvasHUDBuilder.GetRoundedButtonSprite());
            _opt1BtnImg = _opt1Btn.GetComponent<Image>();
            _opt1BtnText = _opt1Btn.GetComponentInChildren<Text>();

            _opt2Btn = CreateDialogButton(
                _optionsPanel.transform,
                "Opt2_PbrBtn",
                new Vector2(295f, 115f),
                new Vector2(325f, 82f),
                "<b>MODO CALIDAD VISUAL</b>\n" +
                "<size=12><color=#D1D5DB>Materiales PBR CC0 · Alta fidelidad gráfica</color></size>",
                FicctUITheme.ControlIdle,
                () => SwitchTheme(TextureThemeProfile.PbrOpenSource),
                14,
                CanvasHUDBuilder.GetRoundedButtonSprite());
            _opt2BtnImg = _opt2Btn.GetComponent<Image>();
            _opt2BtnText = _opt2Btn.GetComponentInChildren<Text>();

            // Row 2: Secondary Controls (moved up to fill removed shader profile row)
            CreateLabel(_tab0Group.transform, "Sec2Title", new Vector2(-180f, 195f), new Vector2(300f, 24f), "<b>ILUMINACIÓN Y CÁMARA</b>", FicctUITheme.FontSizeLabel, TextAnchor.MiddleLeft, FicctUITheme.TextPrimary);

            _flashlightBtn = CreateDialogButton(_tab0Group.transform, "FlashlightBtn", new Vector2(-225f, 145f), new Vector2(215f, 42f), "Linterna [F]: <b>APAGADA</b>", FicctUITheme.ControlIdle, ToggleFlashlight, FicctUITheme.FontSizeButton, CanvasHUDBuilder.GetRoundedButtonSprite());
            _flashlightBtnText = _flashlightBtn.GetComponentInChildren<Text>();

            _shadowsBtn = CreateDialogButton(_tab0Group.transform, "ShadowsBtn", new Vector2(0f, 145f), new Vector2(215f, 42f), "Sombras: <b>ALTA</b>", FicctUITheme.ControlIdle, CycleShadows, FicctUITheme.FontSizeButton, CanvasHUDBuilder.GetRoundedButtonSprite());
            _shadowsBtnText = _shadowsBtn.GetComponentInChildren<Text>();

            _camModeBtn = CreateDialogButton(_tab0Group.transform, "CamModeBtn", new Vector2(225f, 145f), new Vector2(215f, 42f), "Cámara [V]: <b>1RA PERS.</b>", FicctUITheme.ControlIdle, ToggleViewMode, FicctUITheme.FontSizeButton, CanvasHUDBuilder.GetRoundedButtonSprite());
            _camModeBtnText = _camModeBtn.GetComponentInChildren<Text>();

            // Note Card (Concise help)
            var notePanel = CreateDialogPanel(_tab0Group.transform, "NotePanel", new Vector2(0f, 35f), new Vector2(665f, 75f), new Color(0.04f, 0.06f, 0.09f, 0.70f), false, CanvasHUDBuilder.GetGrungeCardSprite());
            CreateLabel(
                notePanel.transform,
                "NoteText",
                Vector2.zero,
                new Vector2(640f, 65f),
                "• Pulsa <b>[T]</b> en cualquier momento del juego para alternar el perfil gráfico en tiempo real.\n" +
                "• Pulsa <b>[V]</b> para alternar libremente entre vista en primera y tercera persona.",
                FicctUITheme.FontSizeCaption,
                TextAnchor.MiddleLeft,
                FicctUITheme.TextSecondary);
        }

        private void BuildTab1Display()
        {
            _tab1Group = new GameObject("Tab1_ContentGroup", typeof(RectTransform));
            _tab1Group.transform.SetParent(_optionsPanel.transform, false);
            var rtGroup = _tab1Group.GetComponent<RectTransform>();
            rtGroup.anchorMin = new Vector2(0.5f, 0.5f);
            rtGroup.anchorMax = new Vector2(0.5f, 0.5f);
            rtGroup.sizeDelta = new Vector2(700f, 500f);
            rtGroup.anchoredPosition = new Vector2(130f, -30f);

            // Quality
            CreateLabel(_tab1Group.transform, "SecQualityTitle", new Vector2(-180f, 210f), new Vector2(300f, 24f), "<b>PREAJUSTE DE CALIDAD</b>", FicctUITheme.FontSizeLabel, TextAnchor.MiddleLeft, FicctUITheme.TextPrimary);

            _qualityBtns = new Button[4];
            _qualityBtnImgs = new Image[4];
            _qualityBtnTexts = new Text[4];
            string[] qNames = { "Bajo", "Medio", "Alto", "Ultra" };
            float[] qX = { -245f, -80f, 85f, 250f };

            for (int i = 0; i < 4; i++)
            {
                int qIdx = i;
                _qualityBtns[i] = CreateDialogButton(
                    _tab1Group.transform,
                    $"QualityBtn_{i}",
                    new Vector2(qX[i], 165f),
                    new Vector2(155f, 38f),
                    qNames[i],
                    FicctUITheme.ControlIdle,
                    () => SetQualityLevel(qIdx),
                    FicctUITheme.FontSizeButton,
                    CanvasHUDBuilder.GetRoundedButtonSprite());
                _qualityBtnImgs[i] = _qualityBtns[i].GetComponent<Image>();
                _qualityBtnTexts[i] = _qualityBtns[i].GetComponentInChildren<Text>();
            }

            // FOV
            CreateLabel(_tab1Group.transform, "SecFovTitle", new Vector2(-180f, 105f), new Vector2(300f, 24f), "<b>CAMPO VISUAL (FOV)</b>", FicctUITheme.FontSizeLabel, TextAnchor.MiddleLeft, FicctUITheme.TextPrimary);

            _fovBtns = new Button[3];
            _fovBtnImgs = new Image[3];
            _fovBtnTexts = new Text[3];
            float[] fovValues = { 65f, 75f, 85f };
            string[] fovLabels = { "Estándar (65°)", "Recomendado (75°)", "Amplio (85°)" };
            float[] fovX = { -220f, 0f, 220f };

            for (int i = 0; i < 3; i++)
            {
                float fov = fovValues[i];
                _fovBtns[i] = CreateDialogButton(
                    _tab1Group.transform,
                    $"FovBtn_{i}",
                    new Vector2(fovX[i], 60f),
                    new Vector2(210f, 38f),
                    fovLabels[i],
                    FicctUITheme.ControlIdle,
                    () => SetFov(fov),
                    FicctUITheme.FontSizeButton,
                    CanvasHUDBuilder.GetRoundedButtonSprite());
                _fovBtnImgs[i] = _fovBtns[i].GetComponent<Image>();
                _fovBtnTexts[i] = _fovBtns[i].GetComponentInChildren<Text>();
            }

            // Screen & V-Sync
            CreateLabel(_tab1Group.transform, "SecScreenTitle", new Vector2(-180f, 0f), new Vector2(300f, 24f), "<b>PANTALLA Y FRECUENCIA</b>", FicctUITheme.FontSizeLabel, TextAnchor.MiddleLeft, FicctUITheme.TextPrimary);

            _fullscreenBtn = CreateDialogButton(_tab1Group.transform, "FullscreenBtn", new Vector2(-165f, -42f), new Vector2(325f, 40f), "Pantalla Completa: <b>SÍ</b>", FicctUITheme.ControlIdle, ToggleFullscreen, FicctUITheme.FontSizeButton, CanvasHUDBuilder.GetRoundedButtonSprite());
            _fullscreenBtnText = _fullscreenBtn.GetComponentInChildren<Text>();

            _vsyncBtn = CreateDialogButton(_tab1Group.transform, "VsyncBtn", new Vector2(165f, -42f), new Vector2(325f, 40f), "V-Sync (60 Hz): <b>ACTIVADO</b>", FicctUITheme.ControlIdle, ToggleVsync, FicctUITheme.FontSizeButton, CanvasHUDBuilder.GetRoundedButtonSprite());
            _vsyncBtnText = _vsyncBtn.GetComponentInChildren<Text>();

            // Note
            var screenNote = CreateDialogPanel(_tab1Group.transform, "ScreenNote", new Vector2(0f, -125f), new Vector2(665f, 65f), new Color(0.04f, 0.06f, 0.09f, 0.70f), false, CanvasHUDBuilder.GetRoundedPanelSprite());
            CreateLabel(screenNote.transform, "ScreenNoteText", Vector2.zero, new Vector2(640f, 55f), "Los ajustes de renderizado y sincronización vertical se aplican inmediatamente al motor gráfico.", FicctUITheme.FontSizeCaption, TextAnchor.MiddleLeft, FicctUITheme.TextSecondary);
        }

        private void BuildTab2Audio()
        {
            _tab2Group = new GameObject("Tab2_ContentGroup", typeof(RectTransform));
            _tab2Group.transform.SetParent(_optionsPanel.transform, false);
            var rtGroup = _tab2Group.GetComponent<RectTransform>();
            rtGroup.anchorMin = new Vector2(0.5f, 0.5f);
            rtGroup.anchorMax = new Vector2(0.5f, 0.5f);
            rtGroup.sizeDelta = new Vector2(700f, 500f);
            rtGroup.anchoredPosition = new Vector2(130f, -30f);

            CreateLabel(_tab2Group.transform, "SecVolTitle", new Vector2(-180f, 210f), new Vector2(300f, 24f), "<b>VOLUMEN MAESTRO</b>", FicctUITheme.FontSizeLabel, TextAnchor.MiddleLeft, FicctUITheme.TextPrimary);

            var volStatusPanel = CreateDialogPanel(_tab2Group.transform, "VolStatusPanel", new Vector2(160f, 210f), new Vector2(340f, 28f), FicctUITheme.ControlIdle, false, CanvasHUDBuilder.GetPillSprite());
            _volumeStatusText = CreateLabel(volStatusPanel.transform, "VolStatusText", Vector2.zero, new Vector2(330f, 24f), "Nivel: <b>100%</b>", FicctUITheme.FontSizeValue, TextAnchor.MiddleCenter, FicctUITheme.TextAccent);

            _volumeBtns = new Button[5];
            _volumeBtnImgs = new Image[5];
            _volumeBtnTexts = new Text[5];
            float[] volValues = { 0f, 0.25f, 0.50f, 0.75f, 1f };
            string[] volLabels = { "Silencio (0%)", "25%", "50%", "75%", "100%" };
            float[] volX = { -265f, -132f, 0f, 132f, 265f };

            for (int i = 0; i < 5; i++)
            {
                float vol = volValues[i];
                _volumeBtns[i] = CreateDialogButton(
                    _tab2Group.transform,
                    $"VolBtn_{i}",
                    new Vector2(volX[i], 155f),
                    new Vector2(125f, 38f),
                    volLabels[i],
                    FicctUITheme.ControlIdle,
                    () => SetVolume(vol),
                    FicctUITheme.FontSizeButton,
                    CanvasHUDBuilder.GetRoundedButtonSprite());
                _volumeBtnImgs[i] = _volumeBtns[i].GetComponent<Image>();
                _volumeBtnTexts[i] = _volumeBtns[i].GetComponentInChildren<Text>();
            }

            CreateLabel(_tab2Group.transform, "SecAudioEnvTitle", new Vector2(-180f, 65f), new Vector2(300f, 24f), "<b>AMBIENTACIÓN ESPACIAL</b>", FicctUITheme.FontSizeLabel, TextAnchor.MiddleLeft, FicctUITheme.TextPrimary);

            var audioInfoPanel = CreateDialogPanel(_tab2Group.transform, "AudioInfoPanel", new Vector2(0f, -25f), new Vector2(665f, 110f), new Color(0.04f, 0.06f, 0.09f, 0.70f), false, CanvasHUDBuilder.GetGrungeCardSprite());
            CreateLabel(
                audioInfoPanel.transform,
                "AudioInfoText",
                Vector2.zero,
                new Vector2(640f, 100f),
                "• <b>Audio Diegético 3D:</b> Acústica posicional con cálculo dinámico de oclusión y reverberación según el recinto (aulas, pasillos y áreas exteriores).\n" +
                "• <b>Auriculares recomendados:</b> Permiten percibir la dirección precisa de pasos, sonidos ambientales y anomalías sonoras.",
                FicctUITheme.FontSizeCaption,
                TextAnchor.MiddleLeft,
                FicctUITheme.TextSecondary);
        }

        private void BuildTab3Controls()
        {
            _tab3Group = new GameObject("Tab3_ContentGroup", typeof(RectTransform));
            _tab3Group.transform.SetParent(_optionsPanel.transform, false);
            var rtGroup = _tab3Group.GetComponent<RectTransform>();
            rtGroup.anchorMin = new Vector2(0.5f, 0.5f);
            rtGroup.anchorMax = new Vector2(0.5f, 0.5f);
            rtGroup.sizeDelta = new Vector2(700f, 500f);
            rtGroup.anchoredPosition = new Vector2(130f, -30f);

            CreateLabel(_tab3Group.transform, "SecCtrlTitle", new Vector2(-180f, 220f), new Vector2(300f, 24f), "<b>CONTROLES Y ATAJOS</b>", FicctUITheme.FontSizeLabel, TextAnchor.MiddleLeft, FicctUITheme.TextPrimary);

            var tablePanel = CreateDialogPanel(_tab3Group.transform, "ControlsTablePanel", new Vector2(0f, 25f), new Vector2(665f, 330f), new Color(0.04f, 0.06f, 0.09f, 0.70f), false, CanvasHUDBuilder.GetGrungeCardSprite());

            string colLeft =
                "<color=#EF4444><b>LOCOMOCIÓN Y CÁMARA</b></color>\n\n" +
                "• <b>[ W ][ A ][ S ][ D ]</b>  Desplazamiento (Stick Izq)\n" +
                "• <b>[ SHIFT ]</b>  Correr / Sprint (L1)\n" +
                "• <b>[ ESPACIO ]</b>  Saltar obstáculos (Cruz)\n" +
                "• <b>[ C ] / [ CTRL ]</b>  Agacharse (Círculo)\n" +
                "• <b>[ RATÓN ]</b>  Mirar y rotar cámara (Stick Der)\n" +
                "• <b>[ V ] / [ R1 ]</b>  Alternar 1ra / 3ra persona";

            string colRight =
                "<color=#EF4444><b>ACCIONES Y VEHÍCULO</b></color>\n\n" +
                "• <b>[ E ]</b>  Interactuar / Conducir / Salir\n" +
                "• <b>[ W / S ]</b>  Acelerar / Frenar / Reversa\n" +
                "• <b>[ A / D ]</b>  Dirección vehículo\n" +
                "• <b>[ ESPACIO ]</b>  Freno de mano vehículo\n" +
                "• <b>[ V ]</b>  Cambiar vista de cámara\n" +
                "• <b>[ F ]</b>  Linterna  ·  <b>[ T ]</b> Texturas  ·  <b>[ H ]</b> HUD";

            CreateLabel(tablePanel.transform, "ColLeft", new Vector2(-160f, 0f), new Vector2(300f, 290f), colLeft, 12, TextAnchor.UpperLeft, FicctUITheme.TextPrimary);
            CreateLabel(tablePanel.transform, "ColRight", new Vector2(160f, 0f), new Vector2(300f, 290f), colRight, 12, TextAnchor.UpperLeft, FicctUITheme.TextPrimary);
        }

        public void SelectTab(int tabIndex)
        {
            _currentTab = Mathf.Clamp(tabIndex, 0, 3);

            bool isTab0 = _currentTab == 0;
            if (_tab0Group != null) _tab0Group.SetActive(isTab0);
            if (_opt1Btn != null) _opt1Btn.gameObject.SetActive(false);
            if (_opt2Btn != null) _opt2Btn.gameObject.SetActive(false);

            if (_tab1Group != null) _tab1Group.SetActive(_currentTab == 1);
            if (_tab2Group != null) _tab2Group.SetActive(_currentTab == 2);
            if (_tab3Group != null) _tab3Group.SetActive(_currentTab == 3);

            if (_tabUnderline != null)
            {
                var rt = _tabUnderline.rectTransform;
                rt.anchoredPosition = new Vector2(-104f, _tabYPositions[_currentTab]);
            }

            Color activeText = FicctUITheme.TextPrimary;
            Color inactiveText = FicctUITheme.TextPrimary;

            for (int i = 0; i < 4; i++)
            {
                if (_tabButtonImgs != null && _tabButtonImgs[i] != null)
                {
                    bool isCurrent = (i == _currentTab);
                    _tabButtonImgs[i].sprite = isCurrent ? CanvasHUDBuilder.GetGrungeActiveButtonSprite() : CanvasHUDBuilder.GetGrungeIdleButtonSprite();
                    _tabButtonImgs[i].color = Color.white;
                }
                if (_tabButtonTexts != null && _tabButtonTexts[i] != null)
                    _tabButtonTexts[i].color = Color.white;
            }

            UpdateAllSettingsVisuals();
        }

        public void UpdateAllSettingsVisuals()
        {
            UpdateTextureButtonsState();

            // Flashlight
            if (_flashlightBtnText != null && _controller != null)
            {
                bool flOn = _controller.IsFlashlightOn;
                _flashlightBtnText.text = flOn ? "Linterna del Jugador [F]: <color=#EF4444><b>ENCENDIDA</b></color>" : "Linterna del Jugador [F]: <b>APAGADA</b>";
            }

            // Shadows
            if (_shadowsBtnText != null)
            {
                string sName = QualitySettings.shadows == ShadowQuality.All ? "<color=#EF4444>ALTA (SUAVES)</color>" : (QualitySettings.shadows == ShadowQuality.HardOnly ? "MEDIA (DURAS)" : "DESACTIVADA");
                _shadowsBtnText.text = $"Calidad de Sombras: <b>{sName}</b>";
            }

            // Camera View Mode
            if (_camModeBtnText != null && _controller != null)
            {
                string vMode = _controller.IsThirdPerson ? "3RA PERSONA" : "1RA PERSONA";
                _camModeBtnText.text = $"Modo de Cámara [V]: <b>{vMode}</b>";
            }

            // Quality Presets
            int currentQuality = QualitySettings.GetQualityLevel();

            if (_qualityBtnImgs != null)
            {
                for (int i = 0; i < _qualityBtnImgs.Length; i++)
                {
                    if (_qualityBtnImgs[i] != null)
                    {
                        bool isQ = (i == currentQuality);
                        _qualityBtnImgs[i].sprite = isQ ? CanvasHUDBuilder.GetGrungeActiveButtonSprite() : CanvasHUDBuilder.GetGrungeIdleButtonSprite();
                        _qualityBtnImgs[i].color = Color.white;
                    }
                    if (_qualityBtnTexts != null && _qualityBtnTexts[i] != null)
                    {
                        _qualityBtnTexts[i].color = Color.white;
                    }
                }
            }

            // Fullscreen
            if (_fullscreenBtnText != null)
            {
                _fullscreenBtnText.text = Screen.fullScreen
                    ? "Pantalla Completa: <color=#EF4444><b>ACTIVADA</b></color>"
                    : "Pantalla Completa: <b>EN VENTANA</b>";
            }

            // V-Sync
            if (_vsyncBtnText != null)
            {
                bool vsyncOn = QualitySettings.vSyncCount > 0;
                _vsyncBtnText.text = vsyncOn
                    ? "V-Sync: <color=#EF4444><b>ACTIVADO (60 FPS)</b></color>"
                    : "V-Sync: <b>DESACTIVADO</b>";
            }

            // FOV
            Camera activeCam = _controller != null && _controller.PlayerCamera != null ? _controller.PlayerCamera : Camera.main;
            float currentFov = activeCam != null ? activeCam.fieldOfView : 75f;
            float[] fovValues = { 65f, 75f, 85f };
            if (_fovBtnImgs != null)
            {
                for (int i = 0; i < _fovBtnImgs.Length; i++)
                {
                    if (_fovBtnImgs[i] != null)
                    {
                        bool isF = Mathf.Abs(currentFov - fovValues[i]) < 2f;
                        _fovBtnImgs[i].sprite = isF ? CanvasHUDBuilder.GetGrungeActiveButtonSprite() : CanvasHUDBuilder.GetGrungeIdleButtonSprite();
                        _fovBtnImgs[i].color = Color.white;
                    }
                    if (_fovBtnTexts != null && _fovBtnTexts[i] != null)
                    {
                        _fovBtnTexts[i].color = Color.white;
                    }
                }
            }

            // Volume
            float vol = AudioListener.volume;
            float[] volValues = { 0f, 0.25f, 0.50f, 0.75f, 1f };
            if (_volumeBtnImgs != null)
            {
                for (int i = 0; i < _volumeBtnImgs.Length; i++)
                {
                    if (_volumeBtnImgs[i] != null)
                    {
                        bool isV = Mathf.Abs(vol - volValues[i]) < 0.10f;
                        _volumeBtnImgs[i].sprite = isV ? CanvasHUDBuilder.GetGrungeActiveButtonSprite() : CanvasHUDBuilder.GetGrungeIdleButtonSprite();
                        _volumeBtnImgs[i].color = Color.white;
                    }
                    if (_volumeBtnTexts != null && _volumeBtnTexts[i] != null)
                    {
                        _volumeBtnTexts[i].color = Color.white;
                    }
                }
            }

            if (_volumeStatusText != null)
            {
                int pct = Mathf.RoundToInt(vol * 100f);
                _volumeStatusText.text = $"Nivel de Audio Maestro: <b>{pct}%</b>";
            }
        }

        public void UpdateTextureButtonsState()
        {
            if (_opt1BtnImg == null || _opt2BtnImg == null) return;
            var current = CurrentTextureTheme;

            Color activeText = FicctUITheme.TextPrimary;
            Color inactiveText = FicctUITheme.TextSecondary;

            bool isOpt1 = current == TextureThemeProfile.ProceduralOriginal;
            _opt1BtnImg.sprite = isOpt1 ? CanvasHUDBuilder.GetGrungeActiveButtonSprite() : CanvasHUDBuilder.GetGrungeIdleButtonSprite();
            _opt1BtnImg.color = Color.white;
            if (_opt1BtnText != null) _opt1BtnText.color = Color.white;

            bool isOpt2 = current == TextureThemeProfile.PbrOpenSource;
            _opt2BtnImg.sprite = isOpt2 ? CanvasHUDBuilder.GetGrungeActiveButtonSprite() : CanvasHUDBuilder.GetGrungeIdleButtonSprite();
            _opt2BtnImg.color = Color.white;
            if (_opt2BtnText != null) _opt2BtnText.color = Color.white;

            if (_themeStatusText != null)
            {
                string themeName = isOpt2
                    ? "<color=#EF4444>Calidad Visual (PBR)</color>"
                    : "<color=#EF4444>Rendimiento (Procedural)</color>";
                _themeStatusText.text = $"Perfil Activo: <b>{themeName}</b>";
            }
        }

        private void ToggleFlashlight()
        {
            if (_controller != null)
            {
                _controller.ToggleFlashlight();
                UpdateAllSettingsVisuals();
            }
        }

        private void CycleShadows()
        {
            if (QualitySettings.shadows == ShadowQuality.All)
                QualitySettings.shadows = ShadowQuality.Disable;
            else if (QualitySettings.shadows == ShadowQuality.Disable)
                QualitySettings.shadows = ShadowQuality.HardOnly;
            else
                QualitySettings.shadows = ShadowQuality.All;

            UpdateAllSettingsVisuals();
        }

        private void ToggleViewMode()
        {
            if (_controller != null && _controller.ViewController != null)
            {
                _controller.ViewController.TogglePerspective();
                UpdateAllSettingsVisuals();
            }
        }

        private void SetQualityLevel(int level)
        {
            QualitySettings.SetQualityLevel(Mathf.Clamp(level, 0, 3), true);
            UpdateAllSettingsVisuals();
        }

        private void ToggleFullscreen()
        {
            Screen.fullScreen = !Screen.fullScreen;
            UpdateAllSettingsVisuals();
        }

        private void ToggleVsync()
        {
            QualitySettings.vSyncCount = QualitySettings.vSyncCount > 0 ? 0 : 1;
            UpdateAllSettingsVisuals();
        }

        private void SetFov(float fov)
        {
            Camera activeCam = _controller != null && _controller.PlayerCamera != null ? _controller.PlayerCamera : Camera.main;
            if (activeCam != null)
                activeCam.fieldOfView = fov;
            UpdateAllSettingsVisuals();
        }

        private void SetVolume(float volume)
        {
            AudioListener.volume = Mathf.Clamp01(volume);
            UpdateAllSettingsVisuals();
        }

        private void QuitApplication()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void OnEnable()
        {
            TextureThemeSwitcher.OnProfileChanged += HandleProfileChanged;
        }

        private void OnDisable()
        {
            TextureThemeSwitcher.OnProfileChanged -= HandleProfileChanged;
        }

        private void HandleProfileChanged(TextureThemeProfile profile)
        {
            UpdateAllSettingsVisuals();
        }

        public void SwitchTheme(TextureThemeProfile profile)
        {
            EnsureThemeSwitcher();
            if (_themeSwitcher != null)
            {
                _themeSwitcher.ApplyTheme(profile);
                UpdateAllSettingsVisuals();
            }
        }

        public void BindThemeSwitcher(TextureThemeSwitcher switcher)
        {
            _themeSwitcher = switcher;
            UpdateAllSettingsVisuals();
        }

        public void EnsureThemeSwitcher()
        {
            if (_themeSwitcher != null) return;
            _themeSwitcher = GetComponent<TextureThemeSwitcher>() ?? TextureThemeSwitcher.Instance ?? FindObjectOfType<TextureThemeSwitcher>();
            if (_themeSwitcher == null)
            {
                _themeSwitcher = gameObject.AddComponent<TextureThemeSwitcher>();
            }
        }

        private void Awake()
        {
            _controller = GetComponent<FirstPersonController>();
            EnsureUI();
        }

        private void LateUpdate()
        {
            if (_controller == null) _controller = GetComponent<FirstPersonController>();
            EnsureUI();

            bool active = _controller != null && _controller.enabled;
            if (_canvas.gameObject.activeSelf != active)
                _canvas.gameObject.SetActive(active);

            if (!active) return;

            if (_inventoryView != null)
            {
                if (_controller.Inventory != null) _inventoryView.Bind(_controller.Inventory);
                _inventoryView.Tick(IsSettingsOpen);
            }

            // When settings menu is open, suppress in-game HUD widgets and only handle tab shortcuts
            if (IsSettingsOpen)
            {
                if (_infoPanel != null && _infoPanel.gameObject.activeSelf)
                    _infoPanel.gameObject.SetActive(false);
                if (_promptPanel != null && _promptPanel.gameObject.activeSelf)
                    _promptPanel.gameObject.SetActive(false);

                if (Input.GetKeyDown(KeyCode.Q))
                {
                    SelectTab((_currentTab + 3) % 4);
                }
                else if (Input.GetKeyDown(KeyCode.E))
                {
                    SelectTab((_currentTab + 1) % 4);
                }
                else if (Input.GetKeyDown(KeyCode.Tab))
                {
                    if (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift))
                        SelectTab((_currentTab + 3) % 4);
                    else
                        SelectTab((_currentTab + 1) % 4);
                }
                return;
            }

            if (_infoPanel != null && !_infoPanel.gameObject.activeSelf)
                _infoPanel.gameObject.SetActive(true);

            // In-game floor & mode info
            int currentFloor = Mathf.Clamp(Mathf.FloorToInt((transform.position.y + 0.5f) / BuildingSpec.FloorHeight), 0, 4);
            string floorLabel = currentFloor == 0 ? "Planta Baja (0)" : $"Piso {currentFloor}";
            if (transform.position.z < 0f || Mathf.Abs(transform.position.x) > BuildingSpec.HalfWidth)
                floorLabel = "Exterior (Campus / Parqueo / Plaza)";

            string camMode = _controller.IsThirdPerson ? "3ra Persona" : "1ra Persona";
            string toggleHint = _showHelp
                ? "<color=#93C5FD>[H] Ocultar controles</color>"
                : "<color=#93C5FD>[H] Controles</color>";
            _headerText.text = $"<b>Módulo 236 - FICCT</b>  ·  {floorLabel}  ·  <color=#67E8F9><b>[V]</b> {camMode}</color>  ·  {toggleHint}  ·  <color=#93C5FD>[ESC] Opciones</color>";

            string prompt = _controller.ActivePrompt;
            bool hasPrompt = !string.IsNullOrEmpty(prompt);
            if (_promptPanel.gameObject.activeSelf != hasPrompt)
                _promptPanel.gameObject.SetActive(hasPrompt);

            if (hasPrompt)
                _promptText.text = prompt;

            // Quick theme switch shortcut (T)
            if (Input.GetKeyDown(KeyCode.T))
            {
                EnsureThemeSwitcher();
                if (_themeSwitcher != null)
                {
                    _themeSwitcher.ToggleProfile();
                    UpdateAllSettingsVisuals();
                }
            }
        }

        private void SyncHelpVisibility()
        {
            if (_divider != null)
                _divider.gameObject.SetActive(_showHelp);

            if (_helpText != null)
                _helpText.gameObject.SetActive(_showHelp);

            if (_infoPanel != null)
                LayoutRebuilder.ForceRebuildLayoutImmediate(_infoPanel.rectTransform);
        }

        private Text CreateLabel(Transform parent, string name, Vector2 pos, Vector2 size, string text, int fontSize, TextAnchor alignment, Color color, FontStyle style = FontStyle.Normal)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            var txt = go.GetComponent<Text>();
            txt.font = CanvasHUDBuilder.GetDefaultFont();
            txt.text = text;
            txt.fontSize = fontSize;
            txt.alignment = alignment;
            txt.color = color;
            txt.fontStyle = style;
            txt.supportRichText = true;
            txt.raycastTarget = false;
            txt.horizontalOverflow = HorizontalWrapMode.Overflow;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            if (txt.font != null && !string.IsNullOrEmpty(text))
            {
                txt.font.RequestCharactersInTexture(text, fontSize, style);
            }

            if (fontSize >= 24)
            {
                var outline = go.AddComponent<Outline>();
                outline.effectColor = new Color(0.01f, 0.01f, 0.01f, 0.98f);
                outline.effectDistance = new Vector2(2.0f, -2.0f);

                var shadow = go.AddComponent<Shadow>();
                shadow.effectColor = new Color(0f, 0f, 0f, 0.98f);
                shadow.effectDistance = new Vector2(2.0f, -5.5f);
            }
            else if (fontSize >= 14)
            {
                var outline = go.AddComponent<Outline>();
                outline.effectColor = new Color(0.01f, 0.01f, 0.01f, 0.98f);
                outline.effectDistance = new Vector2(1.2f, -1.2f);

                var shadow = go.AddComponent<Shadow>();
                shadow.effectColor = new Color(0f, 0f, 0f, 0.95f);
                shadow.effectDistance = new Vector2(1.8f, -2.5f);
            }
            else
            {
                var shadow = go.AddComponent<Shadow>();
                shadow.effectColor = new Color(0f, 0f, 0f, 0.90f);
                shadow.effectDistance = new Vector2(1.0f, -1.0f);
            }

            return txt;
        }

        private Button CreateDialogButton(Transform parent, string name, Vector2 pos, Vector2 size, string label, Color bg, Action onClick, int fontSize = 13, Sprite sprite = null)
        {
            Color effectiveBg = (bg == FicctUITheme.ControlIdle || bg == default(Color)) ? Color.white : bg;
            var btn = CanvasHUDBuilder.CreateButton(parent, name, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size, effectiveBg, label, fontSize, sprite ?? CanvasHUDBuilder.GetGrungeIdleButtonSprite());
            if (onClick != null) btn.onClick.AddListener(() => onClick());
            return btn;
        }

        private Image CreateDialogPanel(Transform parent, string name, Vector2 pos, Vector2 size, Color color, bool raycast = false, Sprite sprite = null)
        {
            var img = CanvasHUDBuilder.CreatePanel(parent, name, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size, color, sprite ?? CanvasHUDBuilder.GetRoundedPanelSprite());
            img.raycastTarget = raycast;
            return img;
        }
    }
}
