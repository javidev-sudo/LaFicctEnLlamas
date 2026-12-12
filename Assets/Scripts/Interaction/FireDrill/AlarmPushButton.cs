using UnityEngine;

namespace FicctModulo236.Interaction
{
    /// <summary>
    /// Red manual fire-alarm call point on a corridor wall (one per floor, 1st to 4th).
    /// The player presses E on it to sound the building alarm.
    /// </summary>
    public sealed class AlarmPushButton : MonoBehaviour, IInteractable
    {
        [SerializeField] private int floor;
        [SerializeField] private Transform knob;

        private bool _pressed;
        private Vector3 _knobRest;

        public int Floor => floor;

        public void Configure(int floorIndex, Transform pushKnob)
        {
            floor = floorIndex;
            knob = pushKnob;
        }

        private void Awake()
        {
            if (knob != null) _knobRest = knob.localPosition;
        }

        public string PromptLabel
        {
            get
            {
                var dm = DrillManager.Instance;
                if (dm != null && dm.Phase >= DrillManager.DrillPhase.Alarm) return "Alarma contra incendio (activada)";
                return "<b>[E] Activar alarma contra incendio</b>";
            }
        }

        public void Interact(GameObject interactor)
        {
            var dm = DrillManager.Instance;
            if (dm == null) return;

            PressAnimation();
            switch (dm.Phase)
            {
                case DrillManager.DrillPhase.Normal:
                    DrillManager.Notify("No hay ninguna emergencia: el pulsador solo se activa ante un incendio real.", true);
                    break;
                case DrillManager.DrillPhase.Fire:
                    if (dm.RaiseAlarm(true))
                        DrillManager.Notify("¡Alarma activada! Evacúa hacia el punto de encuentro.", false);
                    break;
                default:
                    DrillManager.Notify("La alarma ya está sonando: ¡evacúa!", false);
                    break;
            }
        }

        private void PressAnimation()
        {
            if (knob == null || _pressed) return;
            _pressed = true;
            knob.localPosition = _knobRest + new Vector3(0f, 0f, 0.012f);
            Invoke(nameof(Release), 0.25f);
        }

        private void Release()
        {
            if (knob != null) knob.localPosition = _knobRest;
            _pressed = false;
        }
    }
}
