using System.Linq;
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
        private Image _objectiveBox, _bannerBg;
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
            DrillManager.RouteBlocked += OnRouteBlocked;
            DrillManager.DrillEnded += OnEnded;
        }

        private void OnDisable()
        {
            DrillManager.FireStarted -= OnFire;
            DrillManager.AlarmRaised -= OnAlarm;
            DrillManager.RouteBlocked -= OnRouteBlocked;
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

        private void OnRouteBlocked() => ShowBanner("¡DERRUMBE EN LA ESCALERA PRINCIPAL!\n<size=26>Usa la escalera de emergencia de metal, al fondo del pasillo (junto a los baños)</size>", 8f);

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
                    SetStatus(dm.IsRouteBlocked ? "¡RUTA BLOQUEADA! EVACUACIÓN" : "¡ALARMA! EVACUACIÓN", FicctUITheme.StatusDanger);
                    if (dm.StaffSafe < dm.StaffTotal && dm.People.Any(p => p != null && p.State == NpcPerson.NpcState.Unaware))
                        _objective.text = "Avisa al personal (E): decano, vicedecano y secretaria te siguen; docente y auxiliar salen solos por atrás";
                    else if (dm.StudentsRescued < DrillManager.StudentsToRescue)
                        _objective.text = $"Rescata al menos {DrillManager.StudentsToRescue} estudiantes (marca AYUDA, E): irán solos a la salida de emergencia trasera";
                    else
                        _objective.text = "Llega al punto de encuentro en la plaza";
                    if (dm.IsRouteBlocked)
                        _objective.text += "\n<color=#FFB347>Escalera principal bloqueada (3er→2do piso): usa la escalera de metal del fondo</color>";
                    break;
                case DrillManager.DrillPhase.Finishing:
                    SetStatus("EN EL PUNTO DE ENCUENTRO", FicctUITheme.StatusSuccess);
                    _objective.text = "Esperando a que lleguen los demás...";
                    break;
            }

            float t = dm.Phase == DrillManager.DrillPhase.Normal ? dm.ElapsedTime : dm.EmergencyTime;
            _timer.text = (dm.Phase == DrillManager.DrillPhase.Normal ? "Tiempo  " : "Emergencia  ") + FormatTime(t);
            _people.text = $"A salvo: <b>{dm.SafeCount}/{dm.TotalPeople}</b>    Puntos: <b><color=#FFD24A>{dm.Score}</color></b> / {dm.MaxScore}";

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
            _bannerBg.color = new Color(0f, 0f, 0f, 0.62f * a);
            _objective.text = _objective.text.Replace("Objetivo: ", "");
            _objectiveBox.gameObject.SetActive(!string.IsNullOrEmpty(_objective.text));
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
                new Vector2(0f, y), new Vector2(-32f, 34f), new Color(0f, 0f, 0f, 0.55f));
            fillImg = CanvasHUDBuilder.CreatePanel(bg.transform, "Fill", Vector2.zero, Vector2.one, new Vector2(0f, 0.5f),
                Vector2.zero, Vector2.zero, fill);
            var rt = fillImg.rectTransform;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            label = CanvasHUDBuilder.CreateText(bg.transform, "Label", Vector2.zero, Vector2.one, new Vector2(10f, 0f),
                new Vector2(-10f, 0f), 21, TextAnchor.MiddleLeft, Color.white, FontStyle.Bold);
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
                new Vector2(24f, 24f), new Vector2(460f, 112f), FicctUITheme.CardBackground, CanvasHUDBuilder.GetRoundedPanelSprite());
            _healthFill = Bar(vitals.transform, "HealthBar", 62f, FicctUITheme.StatusSuccess, out _healthText, out _healthFillImg);
            _chargeFill = Bar(vitals.transform, "ChargeBar", 16f, new Color(0.85f, 0.85f, 0.9f), out _chargeText, out _);
            _chargeRow = _chargeFill.parent.gameObject;
            _chargeText.color = new Color(0.1f, 0.1f, 0.12f);
            _warning = CanvasHUDBuilder.CreateText(root, "Warning", new Vector2(0.15f, 0.2f), new Vector2(0.85f, 0.31f),
                Vector2.zero, Vector2.zero, 38, TextAnchor.MiddleCenter, new Color(1f, 0.75f, 0.3f), FontStyle.Bold);

            // ── "What to do now" box (top centre): the most important line on screen ──
            _objectiveBox = CanvasHUDBuilder.CreatePanel(root, "ObjectiveBox", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f), new Vector2(-40f, -62f), new Vector2(740f, 168f), new Color(0.04f, 0.04f, 0.05f, 0.82f),
                CanvasHUDBuilder.GetRoundedPanelSprite());
            var ob = _objectiveBox.transform;
            CanvasHUDBuilder.CreateText(ob, "ObjectiveLabel", new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(20f, -36f), new Vector2(-20f, -6f), 20, TextAnchor.MiddleCenter, new Color(1f, 0.78f, 0.25f), FontStyle.Bold)
                .text = "QUÉ HACER AHORA";
            _objective = CanvasHUDBuilder.CreateText(ob, "Objective", Vector2.zero, Vector2.one,
                new Vector2(20f, 8f), new Vector2(-20f, -38f), 27, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold);
            _objective.lineSpacing = 1.05f;
            _objective.resizeTextForBestFit = true;   // long objectives shrink to fit inside the box
            _objective.resizeTextMinSize = 17;
            _objective.resizeTextMaxSize = 27;
            _objective.verticalOverflow = VerticalWrapMode.Truncate;

            // ── Drill panel (top right): status, time, people, missions ──
            var panel = CanvasHUDBuilder.CreatePanel(root, "DrillPanel", new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(1f, 1f), new Vector2(-20f, -18f), new Vector2(560f, 470f), new Color(0.04f, 0.04f, 0.05f, 0.82f),
                CanvasHUDBuilder.GetRoundedPanelSprite());
            var p = panel.transform;

            _statusBar = CanvasHUDBuilder.CreatePanel(p, "StatusBar", new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 56f), FicctUITheme.StatusSuccess,
                CanvasHUDBuilder.GetRoundedPanelSprite());
            _status = CanvasHUDBuilder.CreateText(_statusBar.transform, "Status", Vector2.zero, Vector2.one,
                new Vector2(18f, 0f), new Vector2(-18f, 0f), 27, TextAnchor.MiddleLeft, Color.white, FontStyle.Bold);

            _timer = CanvasHUDBuilder.CreateText(p, "Timer", new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(20f, -102f), new Vector2(-20f, -62f), 25, TextAnchor.MiddleLeft, Color.white, FontStyle.Bold);
            _people = CanvasHUDBuilder.CreateText(p, "People", new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(20f, -140f), new Vector2(-20f, -102f), 23, TextAnchor.MiddleLeft, Color.white);
            _missions = CanvasHUDBuilder.CreateText(p, "Missions", new Vector2(0f, 0f), new Vector2(1f, 1f),
                new Vector2(20f, 12f), new Vector2(-20f, -150f), 21, TextAnchor.UpperLeft, new Color(0.92f, 0.92f, 0.94f));
            _missions.lineSpacing = 1.12f;

            // ── Big centre announcements, on a dark band so they are readable over fire and smoke ──
            _bannerBg = CanvasHUDBuilder.CreatePanel(root, "BannerBg", new Vector2(0f, 0.33f), new Vector2(1f, 0.53f),
                new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0f));
            _banner = CanvasHUDBuilder.CreateText(root, "Banner", new Vector2(0.06f, 0.33f), new Vector2(0.94f, 0.53f),
                Vector2.zero, Vector2.zero, 46, TextAnchor.MiddleCenter, new Color(1f, 0.92f, 0.85f, 0f), FontStyle.Bold);
        }
    }
}
