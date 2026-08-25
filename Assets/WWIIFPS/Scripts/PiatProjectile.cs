using UnityEngine;

namespace WWIIFPS
{
    public sealed class PiatProjectile : MonoBehaviour
    {
        private static Material bombMaterial;
        private static Material trailMaterial;

        private Vector3 velocity;
        private float spawnedAt;

        public static void Launch(Vector3 position, Vector3 direction)
        {
            GameObject projectile = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            projectile.name = "PIAT Bomb In Flight";
            Destroy(projectile.GetComponent<Collider>());
            projectile.transform.position = position + direction * 0.18f;
            projectile.transform.localScale = new Vector3(0.042f, 0.105f, 0.042f);
            projectile.transform.rotation = Quaternion.LookRotation(direction) * Quaternion.Euler(90f, 0f, 0f);
            projectile.GetComponent<Renderer>().sharedMaterial = GetBombMaterial();

            TrailRenderer trail = projectile.AddComponent<TrailRenderer>();
            trail.time = 0.20f;
            trail.minVertexDistance = 0.025f;
            trail.startWidth = 0.018f;
            trail.endWidth = 0.002f;
            trail.sharedMaterial = GetTrailMaterial();
            trail.startColor = new Color(0.54f, 0.55f, 0.52f, 0.46f);
            trail.endColor = new Color(0.20f, 0.22f, 0.22f, 0f);

            PiatProjectile flight = projectile.AddComponent<PiatProjectile>();
            flight.velocity = direction.normalized * 72f;
            flight.spawnedAt = Time.time;
        }

        private void Update()
        {
            float deltaTime = Time.deltaTime;
            Vector3 previous = transform.position;
            velocity += Physics.gravity * (0.42f * deltaTime);
            Vector3 displacement = velocity * deltaTime;
            float distance = displacement.magnitude;
            if (distance > 0.001f && Physics.SphereCast(previous, 0.035f, displacement.normalized,
                    out RaycastHit hit, distance, ~0, QueryTriggerInteraction.Ignore))
            {
                ImpactEffects.Spawn(hit, true);
                hit.collider.GetComponentInParent<TankDamageZone>()?.ReceivePiatHit();
                hit.collider.GetComponentInParent<EnemyGuard>()?.TakeDamage(250f,
                    velocity.normalized, hit.point);
                Destroy(gameObject);
                return;
            }

            transform.position = previous + displacement;
            if (velocity.sqrMagnitude > 0.1f)
            {
                transform.rotation = Quaternion.LookRotation(velocity.normalized) * Quaternion.Euler(90f, 0f, 0f);
            }
            if (Time.time - spawnedAt > 3.6f)
            {
                Destroy(gameObject);
            }
        }

        private static Material GetBombMaterial()
        {
            if (bombMaterial != null) return bombMaterial;
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            bombMaterial = new Material(shader) { name = "Runtime PIAT Bomb" };
            bombMaterial.SetColor("_BaseColor", new Color(0.15f, 0.18f, 0.09f));
            bombMaterial.SetFloat("_Smoothness", 0.12f);
            return bombMaterial;
        }

        private static Material GetTrailMaterial()
        {
            if (trailMaterial != null) return trailMaterial;
            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            trailMaterial = new Material(shader) { name = "Runtime PIAT Smoke Trail" };
            trailMaterial.SetColor("_BaseColor", new Color(0.34f, 0.36f, 0.35f, 0.42f));
            return trailMaterial;
        }
    }
}
