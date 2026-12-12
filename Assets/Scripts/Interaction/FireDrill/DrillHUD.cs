using System.Text;
using UnityEngine;
using UnityEngine.UI;
using FicctModulo236.Interaction.UI;

namespace FicctModulo236.Interaction
{
    /// <summary>
    /// Fire drill HUD (built at runtime): status, timer, people safe, current objective and missions,
    /// plus a big centre banner for key moments (fire, alarm).
    /// </summary>
    public sealed class DrillHUD : MonoBehaviour
    {
        private Text _status, _timer, _people, _objective, _missions, _banner;
        private Image _statusBar;
        private Image _smokeOverlay, _dangerVignette;
        private RectTransform _healthFill, _chargeFill;
        private Image _healthFillImg;
        private Text _healthText, _chargeText, _warning;
        private GameObject _chargeRow;
        private float _bannerUntil;

        private void Awake()
        {
            BuildUI();
        }

        private void OnEnable()
        {
            DrillManager.FireStarted += OnFire;
            DrillManager.AlarmRaised += OnAlarm;
            DrillManager.DrillEnded += OnEnded;
        }

        private void OnDisable()
        {
            DrillManager.FireStarted -= OnFire;
            DrillManager.AlarmRaised -= OnAlarm;
            DrillManager.DrillEnded -= OnEnded;
        }

        private void OnFire() => ShowBanner("¡INCENDIO EN EL AUDITORIO DEL 4TO PISO!\n<size=26>Busca un pulsador rojo de alarma y presiona E</size>", 6f);

        private void OnAlarm()
        {
            var dm = DrillManager.Instance;
            bool byPlayer = dm != null && dm.AlarmByPlayer;
            ShowBanner(byPlayer
                ? "¡ALARMA ACTIVADA!\n<size=26>Evacúa por las escaleras hasta el punto de encuentro (plaza)</size>"
                : "LA ALARMA SONÓ AUTOMÁTICAMENTE\n<size=26>No activaste el pulsador a tiempo. ¡Evacúa!</size>", 6f);
        }

        private void OnEnded()
        {
            _bannerUntil = 0f;
            gameObject.SetActive(false);
        }

        public void ShowBanner(string text, float seconds)
        {
            _banner.text = text;
            _bannerUntil = Time.time + seconds;
        }

        private void Update()
        {
            var dm = DrillManager.Instance;
            if (dm == null) return;

            switch (dm.Phase)
            {
                case DrillManager.DrillPhase.Normal:
                    SetStatus("CLASES NORMALES", FicctUITheme.StatusSuccess);
                    _objective.text = "Objetivo: ve a los servicios higiénicos del 4to piso";
                    break;
                case DrillManager.DrillPhase.Fire:
                    SetStatus("¡INCENDIO!", FicctUITheme.StatusWarning);
                    _objective.text = $"Objetivo: activa un pulsador rojo de alarma (E)\n<color=#BBBBBB>Alarma automática en {dm.AutoAlarmRemaining:0} s</color>";
                    break;
                case DrillManager.DrillPhase.Alarm:
                    SetStatus("¡ALARMA! EVACUACIÓN", FicctUITheme.StatusDanger);
                    _objective.text = dm.RescuedCount < dm.RescueTotal
                        ? "Objetivo: rescata a los heridos (marca AYUDA) y llega al punto de encuentro"
                        : "Objetivo: llega al punto de encuentro en la plaza";
                    break;
                case DrillManager.DrillPhase.Finishing:
                    SetStatus("EN EL PUNTO DE ENCUENTRO", FicctUITheme.StatusSuccess);
                    _objective.text = "Esperando a que lleguen los demás...";
                    break;
            }

            float t = dm.Phase == DrillManager.DrillPhase.Normal ? dm.ElapsedTime : dm.EmergencyTime;
            _timer.text = (dm.Phase == DrillManager.DrillPhase.Normal ? "Tiempo  " : "Emergencia  ") + FormatTime(t);
            _people.text = $"A salvo: <b>{dm.SafeCount}/{dm.TotalPeople}</b>    Rescatados: <b>{dm.RescuedCount}/{dm.RescueTotal}</b>";

            var sb = new StringBuilder("<b>Misiones</b>");
            foreach (var m in dm.Missions)
            {
                string mark = m.state == DrillManager.MissionState.Done ? "<color=#5BD16A>✔</color>"
                    : m.state == DrillManager.MissionState.Failed ? "<color=#E04848>✘</color>" : "<color=#BBBBBB>○</color>";
                sb.Append('\n').Append(mark).Append(' ').Append(m.title);
            }
            _missions.text = sb.ToString();

            UpdateVitals(dm);

            float a = Time.time < _bannerUntil ? Mathf.Clamp01((_bannerUntil - Time.time) / 0.6f) : 0f;
            _banner.color = new Color(1f, 0.92f, 0.85f, a);
        }

        private void UpdateVitals(DrillManager dm)
        {
            var hp = dm.Health;
            float h01 = hp != null ? hp.Health01 : 1f;
            _healthFill.anchorMax = new Vector2(h01, 1f);
            _healthFillImg.color = Color.Lerp(FicctUITheme.StatusDanger, FicctUITheme.StatusSuccess, Mathf.InverseLerp(0.25f, 0.8f, h01));
            _healthText.text = $"Vida  {Mathf.CeilToInt(hp != null ? hp.Health : 100f)}";

            float smoke = hp != null ? hp.SmokeDensity : 0f;
            _smokeOverlay.color = new Color(0.22f, 0.22f, 0.24f, Mathf.SmoothStep(0f, 0.38f, smoke));
            float danger = h01 < 0.3f ? (0.35f + 0.25f * Mathf.Sin(Time.time * 6f)) * (1f - h01 / 0.3f) + 0.25f : 0f;
            if (hp != null && hp.InFlames) danger = Mathf.Max(danger, 0.55f);
            _dangerVignette.color = new Color(0.9f, 0.08f, 0.05f, danger);

            if (hp != null && hp.InFlames) _warning.text = "¡TE ESTÁS QUEMANDO! Aléjate del fuego";
            else if (hp != null && smoke > 0.2f && !hp.IsCrouching) _warning.text = "¡HUMO! Agáchate (C) y sal de la zona";
            else if (hp != null && smoke > 0.2f) _warning.text = "Avanza agachado por debajo del humo";
            else _warning.text = string.Empty;

            var tool = dm.Player != null ? dm.Player.GetComponent<FireExtinguisherTool>() : null;
            bool showCharge = tool != null && tool.HasExtinguisher;
            _chargeRow.SetActive(showCharge);
            if (showCharge)
            {
                _chargeFill.anchorMax = new Vector2(tool.Charge01, 1f);
                _chargeText.text = tool.IsSelected ? "Extintor  (mantén F / clic)" : "Extintor  (selecciónalo con la rueda)";
            }
        }

        private static RectTransform Bar(Transform parent, string name, float y, Color fill, out Text label, out Image fillImg)
        {
            var bg = CanvasHUDBuilder.CreatePanel(parent, name, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, y), new Vector2(-32f, 26f), new Color(0f, 0f, 0f, 0.55f));
            fillImg = CanvasHUDBuilder.CreatePanel(bg.transform, "Fill", Vector2.zero, Vector2.one, new Vector2(0f, 0.5f),
                Vector2.zero, Vector2.zero, fill);
            var rt = fillImg.rectTransform;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            label = CanvasHUDBuilder.CreateText(bg.transform, "Label", Vector2.zero, Vector2.one, new Vector2(10f, 0f),
                new Vector2(-10f, 0f), 15, TextAnchor.MiddleLeft, Color.white, FontStyle.Bold);
            return rt;
        }

        private void SetStatus(string text, Color c)
        {
            _status.text = text;
            _statusBar.color = c;
        }

        public static string FormatTime(float seconds)
        {
            int s = Mathf.Max(0, Mathf.FloorToInt(seconds));
            return $"{s / 60:00}:{s % 60:00}";
        }

        private void BuildUI()
        {
            var canvas = CanvasHUDBuilder.CreateOverlayCanvas(transform, "DrillHUDCanvas", 30);
            var root = canvas.transform;

            // Full-screen overlays first (behind the panels)
            _smokeOverlay = CanvasHUDBuilder.CreatePanel(root, "SmokeOverlay", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero, new Color(0.22f, 0.22f, 0.24f, 0f));
            _dangerVignette = CanvasHUDBuilder.CreatePanel(root, "DangerVignette", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero, new Color(0.9f, 0.08f, 0.05f, 0f), CanvasHUDBuilder.GetVignetteSprite());
            _dangerVignette.type = Image.Type.Simple;

            // Vitals (bottom left): health + extinguisher charge
            var vitals = CanvasHUDBuilder.CreatePanel(root, "Vitals", Vector2.zero, Vector2.zero, Vector2.zero,
                new Vector2(24f, 24f), new Vector2(380f, 96f), FicctUITheme.CardBackground, CanvasHUDBuilder.GetRoundedPanelSprite());
            _healthFill = Bar(vitals.transform, "HealthBar", 56f, FicctUITheme.StatusSuccess, out _healthText, out _healthFillImg);
            _chargeFill = Bar(vitals.transform, "ChargeBar", 16f, new Color(0.85f, 0.85f, 0.9f), out _chargeText, out _);
            _chargeRow = _chargeFill.parent.gameObject;
            _chargeText.color = new Color(0.1f, 0.1f, 0.12f);
            _warning = CanvasHUDBuilder.CreateText(root, "Warning", new Vector2(0.2f, 0.2f), new Vector2(0.8f, 0.3f),
                Vector2.zero, Vector2.zero, 30, TextAnchor.MiddleCenter, new Color(1f, 0.75f, 0.3f), FontStyle.Bold);

            var panel = CanvasHUDBuilder.CreatePanel(root, "DrillPanel", new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(1f, 1f), new Vector2(-24f, -24f), new Vector2(460f, 360f), FicctUITheme.CardBackground,
                CanvasHUDBuilder.GetRoundedPanelSprite());
            var p = panel.transform;

            _statusBar = CanvasHUDBuilder.CreatePanel(p, "StatusBar", new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 44f), FicctUITheme.StatusSuccess,
                CanvasHUDBuilder.GetRoundedPanelSprite());
            _status = CanvasHUDBuilder.CreateText(_statusBar.transform, "Status", Vector2.zero, Vector2.one,
                new Vector2(14f, 0f), new Vector2(-14f, 0f), 20, TextAnchor.MiddleLeft, Color.white, FontStyle.Bold);

            _timer = CanvasHUDBuilder.CreateText(p, "Timer", new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(16f, -80f), new Vector2(-16f, -50f), 18, TextAnchor.MiddleLeft, FicctUITheme.TextPrimary);
            _people = CanvasHUDBuilder.CreateText(p, "People", new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(16f, -108f), new Vector2(-16f, -80f), 16, TextAnchor.MiddleLeft, FicctUITheme.TextPrimary);
            _objective = CanvasHUDBuilder.CreateText(p, "Objective", new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(16f, -160f), new Vector2(-16f, -110f), 15, TextAnchor.UpperLeft, new Color(1f, 0.85f, 0.4f));
            _missions = CanvasHUDBuilder.CreateText(p, "Missions", new Vector2(0f, 0f), new Vector2(1f, 1f),
                new Vector2(16f, 10f), new Vector2(-16f, -165f), 15, TextAnchor.UpperLeft, FicctUITheme.TextSecondary);

            _banner = CanvasHUDBuilder.CreateText(root, "Banner", new Vector2(0.1f, 0.62f), new Vector2(0.9f, 0.82f),
                Vector2.zero, Vector2.zero, 40, TextAnchor.MiddleCenter, new Color(1f, 0.92f, 0.85f, 0f), FontStyle.Bold);
        }
    }
}
