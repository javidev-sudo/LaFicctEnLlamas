using UnityEngine;

namespace FicctModulo236.Interaction
{
    /// <summary>
    /// Player health during the fire drill (added at runtime by the DrillManager).
    /// Smoke: -8/s standing, -2.5/s crouched (smoke gathers near the ceiling). Flames: -20/s.
    /// Recovers slowly when out of danger. At 0 the drill ends in failure.
    /// </summary>
    public sealed class PlayerHealth : MonoBehaviour
    {
        public const float MaxHealth = 100f;
        public const float SmokeDamageStanding = 8f;
        public const float SmokeDamageCrouched = 2.5f;
        public const float FireDamage = 20f;
        private const float RegenPerSecond = 3f;
        private const float RegenDelay = 3f;

        private FirstPersonController _controller;
        private float _health = MaxHealth;
        private float _lastDamageTime = -99f;

        public float Health => _health;
        public float Health01 => _health / MaxHealth;
        public float SmokeDensity { get; private set; }
        public bool InFlames { get; private set; }
        public bool IsCrouching => _controller != null && _controller.Locomotion != null && _controller.Locomotion.IsCrouching;
        /// <summary>Damage per second currently being taken (for tests and HUD).</summary>
        public float CurrentDamageRate { get; private set; }

        private void Awake()
        {
            _controller = GetComponent<FirstPersonController>();
        }

        private void Update()
        {
            var dm = DrillManager.Instance;
            var fires = FireSpreadManager.Instance;
            bool active = dm != null && fires != null &&
                          (dm.Phase == DrillManager.DrillPhase.Fire || dm.Phase == DrillManager.DrillPhase.Alarm);
            if (!active)
            {
                SmokeDensity = 0f;
                InFlames = false;
                CurrentDamageRate = 0f;
                return;
            }

            Vector3 head = transform.position + Vector3.up * 1.2f;
            SmokeDensity = fires.SmokeDensityAt(head);
            InFlames = fires.IsInFlames(transform.position);

            float rate = 0f;
            if (SmokeDensity > 0.2f)
                rate += (IsCrouching ? SmokeDamageCrouched : SmokeDamageStanding) * Mathf.Clamp(SmokeDensity, 0.5f, 1f);
            if (InFlames) rate += FireDamage;
            CurrentDamageRate = rate;

            if (rate > 0f)
            {
                _health = Mathf.Max(0f, _health - rate * Time.deltaTime);
                _lastDamageTime = Time.time;
                if (_health <= 0f) dm.PlayerDiedInFire();
            }
            else if (Time.time - _lastDamageTime > RegenDelay)
            {
                _health = Mathf.Min(MaxHealth, _health + RegenPerSecond * Time.deltaTime);
            }
        }
    }
}
