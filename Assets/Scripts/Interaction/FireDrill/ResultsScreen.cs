using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using FicctModulo236.Interaction.UI;

namespace FicctModulo236.Interaction
{
    /// <summary>
    /// Results screen shown when the drill ends: evacuation time, alarm response, people safe,
    /// missions completed and SUCCESS / FAILURE, with Restart and Quit buttons.
    /// </summary>
    public sealed class ResultsScreen : MonoBehaviour
    {
        private GameObject _root;
        private Text _title, _body;

        private void Awake()
        {
            BuildUI();
            _root.SetActive(false);
        }

        private void OnEnable() => DrillManager.DrillEnded += Show;
        private void OnDisable() => DrillManager.DrillEnded -= Show;

        public void Show()
        {
            var dm = DrillManager.Instance;
            if (dm == null) return;

            // Freeze the player and free the mouse for the buttons
            var player = dm.Player;
            if (player != null)
            {
                if (player.ViewController != null) player.ViewController.SetCursorLock(false);
                player.enabled = false;
            }
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            bool success = dm.IsSuccess;
            _title.text = success ? "ÉXITO" : "FRACASO";
            _title.color = success ? FicctUITheme.StatusSuccess : FicctUITheme.StatusDanger;

            var sb = new StringBuilder();
            sb.AppendLine($"Tiempo de evacuación:  <b>{DrillHUD.FormatTime(dm.EmergencyTime)}</b>");
            sb.AppendLine(dm.AlarmResponseTime >= 0f
                ? $"Alarma activada a los:  <b>{dm.AlarmResponseTime:0} s</b> {(dm.AlarmByPlayer ? "(por ti)" : "(automática)")}"
                : "Alarma:  <b>no se activó</b>");
            sb.AppendLine($"Personas a salvo:  <b>{dm.SafeCount} / {dm.TotalPeople}</b>");
            sb.AppendLine($"Puntaje:  <b><color=#FFD24A>{dm.Score}</color> / {dm.MaxScore} pts</b>");
            int studentsSafe = dm.People.Count(p => p != null && p.IsStudent && p.State == NpcPerson.NpcState.Safe);
            int students = dm.People.Count(p => p != null && p.IsStudent);
            var staff = dm.People.Where(p => p != null && !p.IsStudent).OrderByDescending(p => p.Points)
                .Select(p => $"{p.RoleLabel} {(p.State == NpcPerson.NpcState.Safe ? $"<color=#5BD16A>✔ +{p.Points}</color>" : "<color=#E04848>✘</color>")}");
            sb.AppendLine($"    Estudiantes {studentsSafe}/{students} (+{studentsSafe * 5})  ·  rescatados por ti: {dm.StudentsRescued}");
            sb.AppendLine("    " + string.Join("  ·  ", staff));
            sb.AppendLine($"Misiones cumplidas:  <b>{dm.MissionsDone} / {dm.Missions.Count}</b>");
            foreach (var m in dm.Missions)
            {
                string mark = m.state == DrillManager.MissionState.Done ? "<color=#5BD16A>✔</color>" : "<color=#E04848>✘</color>";
                sb.AppendLine($"    {mark} {m.title}");
            }
            sb.AppendLine();
            if (dm.PlayerDied) sb.Append("<color=#E04848>No lograste salir del edificio.</color>");
            else if (dm.StaffSafe < dm.StaffTotal) sb.Append("<color=#E0A048>No todo el personal (decano, vicedecano, secretaria, docente, auxiliar) llegó a salvo.</color>");
            else if (!success) sb.Append($"<color=#E0A048>Debías rescatar al menos {DrillManager.StudentsToRescue} estudiantes heridos o desorientados.</color>");
            else sb.Append("<color=#5BD16A>¡Evacuación completada correctamente!</color>");
            _body.text = sb.ToString();

            _root.SetActive(true);
        }

        public void Restart()
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex >= 0
                ? SceneManager.GetActiveScene().buildIndex : 0);
        }

        public void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void BuildUI()
        {
            var canvas = CanvasHUDBuilder.CreateOverlayCanvas(transform, "ResultsCanvas", 60);
            canvas.gameObject.AddComponent<GraphicRaycaster>();
            _root = canvas.gameObject;

            var dim = CanvasHUDBuilder.CreatePanel(canvas.transform, "Backdrop", Vector2.zero, Vector2.one,
                new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, FicctUITheme.ScreenBackdropDim);
            dim.raycastTarget = true;

            var card = CanvasHUDBuilder.CreatePanel(canvas.transform, "Card", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(980f, 860f), FicctUITheme.DialogBackground,
                CanvasHUDBuilder.GetRoundedPanelSprite());
            var c = card.transform;

            CanvasHUDBuilder.CreateText(c, "Header", new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(30f, -70f), new Vector2(-30f, -20f), 22, TextAnchor.MiddleCenter, FicctUITheme.TextSecondary)
                .text = "RESULTADOS DEL SIMULACRO DE INCENDIO — FICCT";
            _title = CanvasHUDBuilder.CreateText(c, "Result", new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(30f, -150f), new Vector2(-30f, -75f), 64, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold);
            _body = CanvasHUDBuilder.CreateText(c, "Body", new Vector2(0f, 0f), new Vector2(1f, 1f),
                new Vector2(60f, 110f), new Vector2(-60f, -165f), 20, TextAnchor.UpperLeft, FicctUITheme.TextPrimary);

            var restart = CanvasHUDBuilder.CreateButton(c, "RestartButton", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f), new Vector2(-130f, 30f), new Vector2(230f, 56f), FicctUITheme.ControlActive,
                "REINICIAR", 20, CanvasHUDBuilder.GetRoundedButtonSprite());
            restart.onClick.AddListener(Restart);

            var quit = CanvasHUDBuilder.CreateButton(c, "QuitButton", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f), new Vector2(130f, 30f), new Vector2(230f, 56f), FicctUITheme.ControlIdle,
                "SALIR", 20, CanvasHUDBuilder.GetRoundedButtonSprite());
            quit.onClick.AddListener(Quit);
        }
    }
}
