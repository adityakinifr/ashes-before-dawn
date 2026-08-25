using UnityEngine;

namespace WWIIFPS
{
    public sealed class PlayerVitals : MonoBehaviour
    {
        [SerializeField] private float maximumHealth = 100f;

        private float health;
        private bool debugInvulnerable;

        public float Health => health;
        public float MaximumHealth => maximumHealth;
        public bool IsDead => health <= 0f;
        public float LastDamageTime { get; private set; } = -100f;
        public Vector3 LastDamageSourceDirection { get; private set; } = Vector3.forward;

        private void Awake()
        {
            health = maximumHealth;
        }

        public void TakeDamage(float damage)
        {
            TakeDamage(damage, transform.position + transform.forward);
        }

        public void TakeDamage(float damage, Vector3 sourcePosition)
        {
            if (IsDead || debugInvulnerable)
            {
                return;
            }

            health = Mathf.Max(0f, health - damage);
            LastDamageTime = Time.time;
            Vector3 sourceDirection = Vector3.ProjectOnPlane(sourcePosition - transform.position,
                Vector3.up).normalized;
            if (sourceDirection.sqrMagnitude > 0.01f)
            {
                LastDamageSourceDirection = sourceDirection;
            }
            if (!IsDead && !PlayerTankController.IsAnyTankControlled)
            {
                GetComponent<FpsPlayerController>()?.AddViewKick(0.55f,
                    Random.Range(-0.65f, 0.65f));
            }
            if (IsDead)
            {
                FpsPlayerController movement = GetComponent<FpsPlayerController>();
                if (movement != null) movement.enabled = false;
                Rifle weapon = GetComponentInChildren<Rifle>(true);
                if (weapon != null) weapon.enabled = false;
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
        }

        public void RestoreFullHealth()
        {
            health = maximumHealth;
        }

#if UNITY_EDITOR
        public void SetDebugInvulnerable(bool value)
        {
            debugInvulnerable = value;
            if (value) RestoreFullHealth();
        }
#endif
    }
}
