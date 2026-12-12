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

            float a = Time.time < _bannerUntil ? Mathf.Clamp01((_bannerUntil - Time.time) / 0.6f) : 0f;
            _banner.color = new Color(1f, 0.92f, 0.85f, a);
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
