using System.Collections;
using UnityEngine;

namespace WWIIFPS
{
    public sealed class TargetDummy : MonoBehaviour
    {
        [SerializeField] private float maximumHealth = 100f;
        [SerializeField] private float respawnDelay = 3f;

        private Renderer[] targetRenderers;
        private Collider[] targetColliders;
        private Color[] normalColors;
        private float health;
        private bool isDown;

        private void Awake()
        {
            targetRenderers = GetComponentsInChildren<Renderer>();
            targetColliders = GetComponentsInChildren<Collider>();
            normalColors = new Color[targetRenderers.Length];

            for (int i = 0; i < targetRenderers.Length; i++)
            {
                normalColors[i] = targetRenderers[i].material.color;
            }

            health = maximumHealth;
        }

        public void TakeDamage(float amount)
        {
            if (isDown)
            {
                return;
            }

            health -= amount;
            StartCoroutine(FlashHit());

            if (health <= 0f)
            {
                StartCoroutine(KnockDownAndRespawn());
            }
        }

        private IEnumerator FlashHit()
        {
            SetColor(new Color(0.85f, 0.12f, 0.08f));
            yield return new WaitForSeconds(0.12f);
            RestoreColors();
        }

        private IEnumerator KnockDownAndRespawn()
        {
            isDown = true;
            PrototypeHud.TargetsDestroyed++;

            foreach (Renderer targetRenderer in targetRenderers)
            {
                targetRenderer.enabled = false;
            }

            foreach (Collider targetCollider in targetColliders)
            {
                targetCollider.enabled = false;
            }

            yield return new WaitForSeconds(respawnDelay);

            health = maximumHealth;
            RestoreColors();

            foreach (Renderer targetRenderer in targetRenderers)
            {
                targetRenderer.enabled = true;
            }

            foreach (Collider targetCollider in targetColliders)
            {
                targetCollider.enabled = true;
            }

            isDown = false;
        }

        private void SetColor(Color color)
        {
            foreach (Renderer targetRenderer in targetRenderers)
            {
                targetRenderer.material.color = color;
            }
        }

        private void RestoreColors()
        {
            for (int i = 0; i < targetRenderers.Length; i++)
            {
                targetRenderers[i].material.color = normalColors[i];
            }
        }
    }
}
