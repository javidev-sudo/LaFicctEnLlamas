using UnityEngine;

namespace FicctModulo236.Interaction.UI
{
    /// <summary>
    /// Centralized UI design tokens and visual styling contract for TERROR EN LA FICCT.
    /// Survival Horror aesthetic: deep neutral charcoals, stark bone whites, and blood crimson focus accents.
    /// Per Section 10 of MASTER_VISUAL_OVERHAUL_SPEC.md.
    /// </summary>
    public static class FicctUITheme
    {
        // -------------------------------------------------------------
        // Semantic Color Roles (Survival Horror Palette)
        // -------------------------------------------------------------
        public static readonly Color ScreenBackdropDim = new Color(0.015f, 0.015f, 0.02f, 0.82f);
        public static readonly Color DialogBackground  = new Color(0.06f, 0.06f, 0.07f, 0.96f);
        public static readonly Color CardBackground    = new Color(0.10f, 0.10f, 0.11f, 0.88f);
        public static readonly Color CardSelected      = new Color(0.55f, 0.10f, 0.10f, 0.98f);
        public static readonly Color CardHover         = new Color(0.18f, 0.18f, 0.20f, 0.95f);
        
        // Accents - Blood Crimson
        public static readonly Color AccentPrimary     = new Color(0.72f, 0.12f, 0.12f, 1.00f);
        public static readonly Color AccentSubtle      = new Color(0.72f, 0.12f, 0.12f, 0.30f);
        public static readonly Color AccentActiveGlow  = new Color(0.85f, 0.16f, 0.16f, 1.00f);
        
        // Status & Functional
        public static readonly Color StatusSuccess     = new Color(0.35f, 0.70f, 0.40f, 1.00f);
        public static readonly Color StatusWarning     = new Color(0.85f, 0.55f, 0.18f, 1.00f);
        public static readonly Color StatusDanger      = new Color(0.75f, 0.12f, 0.12f, 1.00f);
        public static readonly Color ButtonDangerBg    = new Color(0.38f, 0.06f, 0.06f, 0.95f);

        // Typography Colors - Bone / Chalk / Stone
        public static readonly Color TextPrimary       = new Color(0.96f, 0.96f, 0.96f, 1.00f);
        public static readonly Color TextSecondary     = new Color(0.75f, 0.75f, 0.78f, 1.00f);
        public static readonly Color TextMuted         = new Color(0.48f, 0.48f, 0.50f, 1.00f);
        public static readonly Color TextAccent        = new Color(0.92f, 0.28f, 0.28f, 1.00f);

        // Control States (Buttons / Selectors - Solid Stone Slab & Crimson Focus)
        public static readonly Color ControlIdle       = new Color(0.15f, 0.15f, 0.16f, 0.92f);
        public static readonly Color ControlActive     = new Color(0.62f, 0.10f, 0.10f, 1.00f);
        public static readonly Color ControlHover      = new Color(0.24f, 0.24f, 0.26f, 0.95f);
        public static readonly Color ControlDisabled   = new Color(0.08f, 0.08f, 0.09f, 0.50f);

        // -------------------------------------------------------------
        // Typography Scales (Legacy Font Points)
        // -------------------------------------------------------------
        public const int FontSizeScreenTitle = 28;
        public const int FontSizeSection     = 15;
        public const int FontSizeLabel       = 13;
        public const int FontSizeValue       = 12;
        public const int FontSizeButton      = 13;
        public const int FontSizeCaption     = 11;

        // -------------------------------------------------------------
        // Layout & Dimension Metrics
        // -------------------------------------------------------------
        public static readonly Vector2 MenuWindowSize = new Vector2(1040f, 660f);
        public const float SidebarWidth               = 260f;
        public const float ContentWidth               = 720f;
        public const float SettingRowHeight           = 46f;
        public const float SegmentButtonHeight        = 34f;
        public const float PrimaryButtonHeight        = 42f;
        public const float SpacingSmall               = 8f;
        public const float SpacingMedium              = 16f;
        public const float SpacingLarge               = 24f;
    }
}
