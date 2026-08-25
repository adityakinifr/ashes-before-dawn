using UnityEngine;

namespace WWIIFPS
{
    public sealed class TankShellProjectile : MonoBehaviour
    {
        private static Material shellMaterial;
        private static Material tracerMaterial;

        private readonly RaycastHit[] flightHits = new RaycastHit[24];
        private Transform owner;
        private Vector3 velocity;
        private float spawnedAt;
        private bool applyGameplayDamage;

        public static void Launch(Vector3 position, Vector3 direction, Transform firingVehicle,
            bool applyDamage)
        {
            GameObject projectile = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            projectile.name = applyDamage ? "Player 75 mm AP Shell" : "Cinematic 75 mm Shell";
            Destroy(projectile.GetComponent<Collider>());
            projectile.transform.position = position + direction * 0.34f;
            projectile.transform.localScale = new Vector3(0.026f, 0.082f, 0.026f);
            projectile.transform.rotation = Quaternion.LookRotation(direction) * Quaternion.Euler(90f, 0f, 0f);
            projectile.GetComponent<Renderer>().sharedMaterial = GetShellMaterial();

            TrailRenderer trail = projectile.AddComponent<TrailRenderer>();
            trail.time = 0.075f;
            trail.minVertexDistance = 0.08f;
            trail.startWidth = 0.025f;
            trail.endWidth = 0.003f;
            trail.sharedMaterial = GetTracerMaterial();
            trail.startColor = new Color(1f, 0.72f, 0.28f, 0.72f);
            trail.endColor = new Color(0.80f, 0.38f, 0.08f, 0f);

            TankShellProjectile flight = projectile.AddComponent<TankShellProjectile>();
            flight.owner = firingVehicle;
            flight.velocity = direction.normalized * 148f;
            flight.spawnedAt = Time.time;
            flight.applyGameplayDamage = applyDamage;
        }

        private void Update()
        {
            float deltaTime = Time.deltaTime;
            Vector3 previous = transform.position;
            velocity += Physics.gravity * (0.065f * deltaTime);
            Vector3 displacement = velocity * deltaTime;
            float distance = displacement.magnitude;
            if (distance > 0.001f && TryFindImpact(previous, displacement.normalized, distance,
                    out RaycastHit hit))
            {
                ImpactEffects.Spawn(hit, true);
                AudioSource.PlayClipAtPoint(ProceduralCombatAudio.ArmorImpact, hit.point, 0.72f);
                if (applyGameplayDamage)
                {
                    hit.collider.GetComponentInParent<TankDamageZone>()?.ReceiveTankShellHit();
                    hit.collider.GetComponentInParent<EnemyGuard>()?.TakeDamage(500f,
                        velocity.normalized, hit.point);
                }
                Destroy(gameObject);
                return;
            }

            transform.position = previous + displacement;
            if (velocity.sqrMagnitude > 0.1f)
            {
                transform.rotation = Quaternion.LookRotation(velocity.normalized) * Quaternion.Euler(90f, 0f, 0f);
            }
            if (Time.time - spawnedAt > 3.1f)
            {
                Destroy(gameObject);
            }
        }

        private bool TryFindImpact(Vector3 origin, Vector3 direction, float distance, out RaycastHit result)
        {
            int count = Physics.SphereCastNonAlloc(origin, 0.045f, direction, flightHits,
                distance, ~0, QueryTriggerInteraction.Ignore);
            float nearestDistance = float.MaxValue;
            result = default;
            bool found = false;
            for (int i = 0; i < count; i++)
            {
                Collider collider = flightHits[i].collider;
                if (collider == null || owner != null &&
                    (collider.transform == owner || collider.transform.IsChildOf(owner)))
                {
                    continue;
                }
                if (flightHits[i].distance >= nearestDistance)
                {
                    continue;
                }
                nearestDistance = flightHits[i].distance;
                result = flightHits[i];
                found = true;
            }
            return found;
        }

        private static Material GetShellMaterial()
        {
            if (shellMaterial != null) return shellMaterial;
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            shellMaterial = new Material(shader) { name = "Runtime 75 mm AP Shell" };
            shellMaterial.SetColor("_BaseColor", new Color(0.16f, 0.12f, 0.045f));
            shellMaterial.SetFloat("_Metallic", 0.82f);
            shellMaterial.SetFloat("_Smoothness", 0.34f);
            return shellMaterial;
        }

        private static Material GetTracerMaterial()
        {
            if (tracerMaterial != null) return tracerMaterial;
            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            tracerMaterial = new Material(shader) { name = "Runtime 75 mm Tracer" };
            tracerMaterial.SetColor("_BaseColor", new Color(1f, 0.56f, 0.14f, 0.66f));
            return tracerMaterial;
        }
    }
}
