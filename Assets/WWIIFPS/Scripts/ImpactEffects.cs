using UnityEngine;
using UnityEngine.Rendering;

namespace WWIIFPS
{
    public static class ImpactEffects
    {
        private static Material dustMaterial;
        private static Material sparkMaterial;
        private static Material smokeMaterial;
        private static Material flameMaterial;
        private static Material bulletHoleMaterial;
        private static Material bulletChipMaterial;
        private static Material scorchMaterial;
        private static Texture2D softParticleTexture;

        public static void Spawn(RaycastHit hit, bool heavy = false)
        {
            bool metal = hit.collider.GetComponentInParent<TankActor>() != null ||
                         hit.collider.gameObject.name.Contains("Metal");
            bool organic = hit.collider.GetComponentInParent<EnemyGuard>() != null;
            CreateDebris(hit.point, hit.normal, metal, organic, heavy);
            if (!organic && (!heavy || metal))
            {
                CreateImpactMark(hit.point, hit.normal, heavy, metal);
            }

            if (!heavy)
            {
                return;
            }

            Vector3 plumeDirection = Vector3.Lerp(hit.normal, Vector3.up, 0.68f).normalized;
            CreateFlash(hit.point + hit.normal * 0.08f, 11f, 6f, 0.09f,
                new Color(1f, 0.43f, 0.08f));
            CreateFireBurst("Armor Impact Flash", hit.point + hit.normal * 0.10f,
                plumeDirection, 13, 0.12f, 4.6f, 0.36f, 32f);
            CreateSmokeBurst("Impact Smoke and Pulverised Dust", hit.point + hit.normal * 0.12f,
                plumeDirection, 26, 2.8f, 1.6f, 1.10f, 38f);
            CreateShockDust(hit.point + hit.normal * 0.04f, hit.normal, 24, 0.86f);
            DestructibleArchitecture.TryApplyShellDamage(hit);
        }

        public static void SpawnRifleDischarge(Vector3 point, Vector3 direction)
        {
            direction = SafeDirection(direction, Vector3.forward);
            CreateFlash(point, 2.7f, 2.4f, 0.028f, new Color(1f, 0.67f, 0.24f));
            CreateFireBurst("Rifle Muzzle Flame", point, direction, 3, 0.052f,
                5.8f, 0.064f, 8f);
            CreateSmokeBurst("Rifle Muzzle Gas", point + direction * 0.04f, direction,
                4, 0.75f, 0.42f, 0.11f, 10f);
        }

        public static void SpawnCannonDischarge(Vector3 point, Vector3 direction)
        {
            direction = SafeDirection(direction, Vector3.forward);
            CreateFlash(point + direction * 0.12f, 16f, 12f, 0.08f,
                new Color(1f, 0.48f, 0.10f));
            CreateFireBurst("75 mm Muzzle Fireball", point, direction, 18, 0.13f,
                9.5f, 0.55f, 15f);
            CreateSmokeBurst("75 mm Propellant Cloud", point + direction * 0.10f, direction,
                30, 3.4f, 1.65f, 1.25f, 21f);
            CreateShockDust(point - direction * 0.28f, Vector3.up, 18, 0.68f);
        }

        public static void SpawnPiatDischarge(Vector3 point, Vector3 direction)
        {
            // The PIAT used a powerful spring and spigot charge, not a rocket motor.  Keep the
            // launch visually forceful but smoky and compact instead of drawing a fantasy flame jet.
            direction = SafeDirection(direction, Vector3.forward);
            CreateFlash(point, 7.5f, 5.5f, 0.075f, new Color(1f, 0.54f, 0.16f));
            CreateFireBurst("PIAT Spigot Charge", point, direction, 12, 0.11f,
                5.2f, 0.22f, 20f);
            CreateSmokeBurst("PIAT Launch Smoke", point, direction, 15, 1.05f,
                1.25f, 0.52f, 30f);
        }

        public static void SpawnVehicleExplosion(Vector3 point)
        {
            CreateFlash(point + Vector3.up * 1.1f, 38f, 24f, 0.42f,
                new Color(1f, 0.30f, 0.045f));
            CreateFireBurst("Vehicle Fuel and Ammunition Fireball", point + Vector3.up * 1.05f,
                Vector3.up, 40, 0.72f, 7.6f, 1.65f, 58f, true);
            CreateSmokeBurst("Vehicle Explosion Rolling Smoke", point + Vector3.up * 0.85f,
                Vector3.up, 62, 6.4f, 3.2f, 3.2f, 62f, true);
            CreateShockDust(point + Vector3.up * 0.12f, Vector3.up, 56, 1.7f);
            CreateSparkShower(point + Vector3.up * 1.1f, 52, 1.12f);
            CreatePersistentBurningSmoke(point + Vector3.up * 1.15f, 36f);
        }

        public static void UpgradeVehicleSmoke(ParticleSystem smoke)
        {
            if (smoke == null)
            {
                return;
            }

            smoke.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = smoke.main;
            main.playOnAwake = false;
            main.loop = true;
            main.duration = 4f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(3.2f, 6.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.28f, 0.92f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.62f, 1.55f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.055f, 0.060f, 0.058f, 0.72f),
                new Color(0.22f, 0.22f, 0.20f, 0.46f));
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = -0.035f;
            main.maxParticles = 110;

            ParticleSystem.EmissionModule emission = smoke.emission;
            emission.rateOverTime = new ParticleSystem.MinMaxCurve(4.4f, 6.2f);
            ParticleSystem.ShapeModule shape = smoke.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 17f;
            shape.radius = 0.26f;

            ConfigureSmokeEvolution(smoke, 0.50f, 1.42f);
            ParticleSystemRenderer renderer = smoke.GetComponent<ParticleSystemRenderer>();
            if (renderer != null)
            {
                renderer.sharedMaterial = GetSmokeMaterial();
                renderer.renderMode = ParticleSystemRenderMode.Billboard;
                renderer.sortingFudge = 2f;
            }
        }

        private static void CreateDebris(Vector3 point, Vector3 normal, bool metal, bool organic,
            bool heavy)
        {
            GameObject root = NewParticleRoot(heavy ? "Cannon Impact Debris" : "Bullet Impact Debris",
                point + normal * 0.025f, normal);
            ParticleSystem particles = root.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = particles.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 0.12f;
            main.startLifetime = heavy
                ? new ParticleSystem.MinMaxCurve(0.45f, 1.15f)
                : new ParticleSystem.MinMaxCurve(0.20f, 0.58f);
            main.startSpeed = heavy
                ? new ParticleSystem.MinMaxCurve(2.8f, 8.2f)
                : new ParticleSystem.MinMaxCurve(0.7f, 2.8f);
            main.startSize = heavy
                ? new ParticleSystem.MinMaxCurve(0.045f, 0.18f)
                : new ParticleSystem.MinMaxCurve(0.014f, 0.058f);
            main.startColor = organic
                ? new ParticleSystem.MinMaxGradient(new Color(0.24f, 0.018f, 0.012f, 0.86f),
                    new Color(0.47f, 0.06f, 0.025f, 0.70f))
                : metal
                    ? new ParticleSystem.MinMaxGradient(new Color(1f, 0.68f, 0.16f, 0.95f),
                        new Color(1f, 0.22f, 0.035f, 0.75f))
                    : new ParticleSystem.MinMaxGradient(new Color(0.42f, 0.38f, 0.31f, 0.72f),
                        new Color(0.19f, 0.17f, 0.14f, 0.50f));
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = heavy ? 0.72f : 0.38f;

            ParticleSystem.EmissionModule emission = particles.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[]
            {
                new ParticleSystem.Burst(0f, (short)(heavy ? 38 : metal ? 14 : 10))
            });
            ParticleSystem.ShapeModule shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = heavy ? 44f : 29f;
            shape.radius = heavy ? 0.15f : 0.025f;
            ParticleSystemRenderer renderer = root.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = metal ? ParticleSystemRenderMode.Stretch : ParticleSystemRenderMode.Billboard;
            renderer.lengthScale = metal ? 2.8f : 1f;
            renderer.sharedMaterial = metal ? GetSparkMaterial() : GetDustMaterial();
            particles.Play();
            Object.Destroy(root, heavy ? 2.1f : 1.25f);
        }

        private static void CreateFireBurst(string name, Vector3 point, Vector3 direction, int count,
            float maximumLifetime, float maximumSpeed, float maximumSize, float coneAngle,
            bool spherical = false)
        {
            GameObject root = NewParticleRoot(name, point, direction);
            ParticleSystem particles = root.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = particles.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 0.18f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(maximumLifetime * 0.34f, maximumLifetime);
            main.startSpeed = new ParticleSystem.MinMaxCurve(maximumSpeed * 0.34f, maximumSpeed);
            main.startSize = new ParticleSystem.MinMaxCurve(maximumSize * 0.22f, maximumSize);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(1f, 0.77f, 0.23f, 0.96f), new Color(1f, 0.12f, 0.01f, 0.82f));
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = spherical ? -0.12f : 0f;
            main.maxParticles = count + 8;

            ParticleSystem.EmissionModule emission = particles.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });
            ParticleSystem.ShapeModule shape = particles.shape;
            shape.shapeType = spherical ? ParticleSystemShapeType.Sphere : ParticleSystemShapeType.Cone;
            shape.angle = coneAngle;
            shape.radius = spherical ? maximumSize * 0.22f : maximumSize * 0.06f;

            ParticleSystem.SizeOverLifetimeModule size = particles.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.22f), new Keyframe(0.18f, 1f), new Keyframe(1f, 0.38f)));
            ParticleSystem.ColorOverLifetimeModule color = particles.colorOverLifetime;
            color.enabled = true;
            color.color = CreateGradient(new Color(1f, 0.90f, 0.54f),
                new Color(1f, 0.25f, 0.025f), new Color(0.16f, 0.12f, 0.09f),
                0.98f, 0.70f, 0f);

            ParticleSystemRenderer renderer = root.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = GetFlameMaterial();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.sortingFudge = 4f;
            particles.Play();
            Object.Destroy(root, maximumLifetime + 0.6f);
        }

        private static void CreateSmokeBurst(string name, Vector3 point, Vector3 direction, int count,
            float maximumLifetime, float maximumSpeed, float maximumSize, float coneAngle,
            bool spherical = false)
        {
            GameObject root = NewParticleRoot(name, point, direction);
            ParticleSystem particles = root.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = particles.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 0.22f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(maximumLifetime * 0.55f, maximumLifetime);
            main.startSpeed = new ParticleSystem.MinMaxCurve(maximumSpeed * 0.18f, maximumSpeed);
            main.startSize = new ParticleSystem.MinMaxCurve(maximumSize * 0.25f, maximumSize);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.10f, 0.105f, 0.10f, 0.72f),
                new Color(0.38f, 0.36f, 0.32f, 0.42f));
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = -0.055f;
            main.maxParticles = count + 8;

            ParticleSystem.EmissionModule emission = particles.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });
            ParticleSystem.ShapeModule shape = particles.shape;
            shape.shapeType = spherical ? ParticleSystemShapeType.Sphere : ParticleSystemShapeType.Cone;
            shape.angle = coneAngle;
            shape.radius = spherical ? maximumSize * 0.20f : maximumSize * 0.09f;
            ConfigureSmokeEvolution(particles, 0.42f, spherical ? 1.75f : 1.35f);

            ParticleSystemRenderer renderer = root.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = GetSmokeMaterial();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.sortingFudge = 2f;
            particles.Play();
            Object.Destroy(root, maximumLifetime + 0.7f);
        }

        private static void CreateShockDust(Vector3 point, Vector3 normal, int count, float scale)
        {
            GameObject root = NewParticleRoot("Blast Pressure Dust Ring", point, normal);
            ParticleSystem particles = root.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = particles.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 0.12f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.48f * scale, 1.25f * scale);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.8f * scale, 5.8f * scale);
            main.startSize = new ParticleSystem.MinMaxCurve(0.10f * scale, 0.42f * scale);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.46f, 0.40f, 0.31f, 0.55f),
                new Color(0.19f, 0.18f, 0.16f, 0.28f));
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = 0.30f;
            ParticleSystem.EmissionModule emission = particles.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });
            ParticleSystem.ShapeModule shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Hemisphere;
            shape.radius = 0.18f * scale;
            ParticleSystem.SizeOverLifetimeModule size = particles.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.35f), new Keyframe(0.24f, 1f), new Keyframe(1f, 1.6f)));
            ParticleSystem.ColorOverLifetimeModule color = particles.colorOverLifetime;
            color.enabled = true;
            color.color = CreateGradient(Color.white, Color.white, Color.white, 0f, 0.52f, 0f);
            ParticleSystemRenderer renderer = root.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = GetDustMaterial();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            particles.Play();
            Object.Destroy(root, 2.7f * scale);
        }

        private static void CreateSparkShower(Vector3 point, int count, float scale)
        {
            GameObject root = NewParticleRoot("Armor Fragment Spark Shower", point, Vector3.up);
            ParticleSystem particles = root.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = particles.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 0.10f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 1.25f * scale);
            main.startSpeed = new ParticleSystem.MinMaxCurve(4f, 13f * scale);
            main.startSize = new ParticleSystem.MinMaxCurve(0.018f, 0.052f * scale);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(1f, 0.86f, 0.32f, 1f), new Color(1f, 0.19f, 0.025f, 0.76f));
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = 1.05f;
            ParticleSystem.EmissionModule emission = particles.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });
            ParticleSystem.ShapeModule shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Hemisphere;
            shape.radius = 0.28f;
            ParticleSystemRenderer renderer = root.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = GetSparkMaterial();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.lengthScale = 3.4f;
            particles.Play();
            Object.Destroy(root, 2.2f);
        }

        private static void CreatePersistentBurningSmoke(Vector3 point, float duration)
        {
            GameObject root = NewParticleRoot("Persistent Vehicle Fire Smoke", point, Vector3.up);
            ParticleSystem particles = root.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = particles.main;
            main.playOnAwake = false;
            main.loop = true;
            main.duration = 4f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(4.5f, 8.2f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.62f, 1.45f);
            main.startSize = new ParticleSystem.MinMaxCurve(1.15f, 2.65f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.025f, 0.028f, 0.026f, 0.86f),
                new Color(0.15f, 0.14f, 0.12f, 0.58f));
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = -0.08f;
            main.maxParticles = 180;
            ParticleSystem.EmissionModule emission = particles.emission;
            emission.rateOverTime = new ParticleSystem.MinMaxCurve(6.5f, 9f);
            ParticleSystem.ShapeModule shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 19f;
            shape.radius = 0.70f;
            ConfigureSmokeEvolution(particles, 0.48f, 1.65f);
            ParticleSystemRenderer renderer = root.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = GetSmokeMaterial();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.sortingFudge = 1f;
            particles.Play();
            Object.Destroy(root, duration);
        }

        private static void ConfigureSmokeEvolution(ParticleSystem particles, float initialSize,
            float finalSize)
        {
            ParticleSystem.SizeOverLifetimeModule size = particles.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, initialSize), new Keyframe(0.24f, 1f),
                new Keyframe(1f, finalSize)));
            ParticleSystem.ColorOverLifetimeModule color = particles.colorOverLifetime;
            color.enabled = true;
            color.color = CreateGradient(new Color(0.28f, 0.27f, 0.24f),
                new Color(0.12f, 0.125f, 0.12f), new Color(0.24f, 0.24f, 0.23f),
                0f, 0.68f, 0f);
            ParticleSystem.NoiseModule noise = particles.noise;
            noise.enabled = true;
            noise.quality = ParticleSystemNoiseQuality.Medium;
            noise.strength = new ParticleSystem.MinMaxCurve(0.24f, 0.62f);
            noise.frequency = 0.42f;
            noise.scrollSpeed = new ParticleSystem.MinMaxCurve(0.12f);
            noise.damping = true;
        }

        private static Gradient CreateGradient(Color start, Color middle, Color end,
            float startAlpha, float middleAlpha, float endAlpha)
        {
            Gradient gradient = new Gradient();
            gradient.SetKeys(
                new[]
                {
                    new GradientColorKey(start, 0f),
                    new GradientColorKey(middle, 0.34f),
                    new GradientColorKey(end, 1f)
                },
                new[]
                {
                    new GradientAlphaKey(startAlpha, 0f),
                    new GradientAlphaKey(middleAlpha, 0.18f),
                    new GradientAlphaKey(middleAlpha * 0.72f, 0.70f),
                    new GradientAlphaKey(endAlpha, 1f)
                });
            return gradient;
        }

        private static void CreateFlash(Vector3 point, float intensity, float range,
            float lifetime, Color color)
        {
            GameObject root = new GameObject("Ballistic Flash Light");
            root.transform.position = point;
            Light flash = root.AddComponent<Light>();
            flash.type = LightType.Point;
            flash.color = color;
            flash.range = range;
            flash.intensity = intensity;
            flash.shadows = LightShadows.None;
            TransientCombatLight fade = root.AddComponent<TransientCombatLight>();
            fade.Configure(flash, intensity, lifetime);
            Object.Destroy(root, lifetime + 0.08f);
        }

        private static GameObject NewParticleRoot(string name, Vector3 point, Vector3 direction)
        {
            GameObject root = new GameObject(name);
            root.transform.position = point;
            root.transform.rotation = Quaternion.LookRotation(SafeDirection(direction, Vector3.up));
            return root;
        }

        private static Vector3 SafeDirection(Vector3 direction, Vector3 fallback)
        {
            return direction.sqrMagnitude > 0.0001f ? direction.normalized : fallback;
        }

        private static void CreateImpactMark(Vector3 point, Vector3 normal, bool heavy, bool metal)
        {
            if (heavy)
            {
                CreateJaggedSurfaceMark("Scorched Armor Impact", point, normal,
                    Random.Range(0.13f, 0.18f), 0.72f, GetScorchMaterial(), 150f);
                return;
            }

            const int segments = 12;
            float outerRadius = Random.Range(0.032f, 0.048f);
            float innerRadius = outerRadius * Random.Range(0.38f, 0.53f);
            GameObject root = new GameObject(metal ? "7.92 mm Armor Strike" : "7.92 mm Chipped Bullet Hole");
            root.transform.position = point + normal * 0.0055f;
            root.transform.rotation = Quaternion.LookRotation(SafeDirection(normal, Vector3.forward));
            root.transform.Rotate(0f, 0f, Random.Range(0f, 360f), Space.Self);

            Vector3[] rimVertices = new Vector3[segments * 2];
            Vector2[] rimUv = new Vector2[rimVertices.Length];
            int[] rimTriangles = new int[segments * 6];
            Vector3[] centerVertices = new Vector3[segments + 1];
            Vector2[] centerUv = new Vector2[centerVertices.Length];
            int[] centerTriangles = new int[segments * 3];
            centerVertices[0] = new Vector3(0f, 0f, 0.001f);
            centerUv[0] = new Vector2(0.5f, 0.5f);

            for (int i = 0; i < segments; i++)
            {
                float angle = i / (float)segments * Mathf.PI * 2f;
                float outerJag = Random.Range(0.82f, 1.18f);
                float innerJag = Random.Range(0.82f, 1.12f);
                Vector2 outer = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * outerRadius * outerJag;
                Vector2 inner = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * innerRadius * innerJag;
                rimVertices[i] = new Vector3(outer.x, outer.y, 0f);
                rimVertices[segments + i] = new Vector3(inner.x, inner.y, 0.0035f);
                rimUv[i] = outer / (outerRadius * 2.2f) + Vector2.one * 0.5f;
                rimUv[segments + i] = inner / (outerRadius * 2.2f) + Vector2.one * 0.5f;
                centerVertices[i + 1] = new Vector3(inner.x * 1.04f, inner.y * 1.04f, 0.0015f);
                centerUv[i + 1] = inner / (outerRadius * 2.2f) + Vector2.one * 0.5f;

                int next = (i + 1) % segments;
                int tri = i * 6;
                rimTriangles[tri] = i;
                rimTriangles[tri + 1] = next;
                rimTriangles[tri + 2] = segments + next;
                rimTriangles[tri + 3] = i;
                rimTriangles[tri + 4] = segments + next;
                rimTriangles[tri + 5] = segments + i;
                centerTriangles[i * 3] = 0;
                centerTriangles[i * 3 + 1] = i + 1;
                centerTriangles[i * 3 + 2] = next + 1;
            }

            Mesh centerMesh = new Mesh { name = "Irregular Bullet Puncture" };
            centerMesh.vertices = centerVertices;
            centerMesh.uv = centerUv;
            centerMesh.triangles = centerTriangles;
            centerMesh.RecalculateNormals();
            centerMesh.RecalculateBounds();
            GameObject puncture = new GameObject("Dark Puncture");
            puncture.transform.SetParent(root.transform, false);
            puncture.AddComponent<MeshFilter>().sharedMesh = centerMesh;
            puncture.AddComponent<MeshRenderer>().sharedMaterial = GetBulletHoleMaterial();

            if (!metal)
            {
                Mesh rimMesh = new Mesh { name = "Chipped Plaster Bullet Rim" };
                rimMesh.vertices = rimVertices;
                rimMesh.uv = rimUv;
                rimMesh.triangles = rimTriangles;
                rimMesh.RecalculateNormals();
                rimMesh.RecalculateBounds();
                GameObject chip = new GameObject("Fresh Chipped Stone Rim");
                chip.transform.SetParent(root.transform, false);
                chip.AddComponent<MeshFilter>().sharedMesh = rimMesh;
                chip.AddComponent<MeshRenderer>().sharedMaterial = GetBulletChipMaterial();
            }
            Object.Destroy(root, 180f);
        }

        private static void CreateJaggedSurfaceMark(string name, Vector3 point, Vector3 normal,
            float radius, float yScale, Material material, float lifetime)
        {
            const int segments = 14;
            Vector3[] vertices = new Vector3[segments + 1];
            Vector2[] uv = new Vector2[segments + 1];
            int[] triangles = new int[segments * 3];
            uv[0] = new Vector2(0.5f, 0.5f);
            for (int i = 0; i < segments; i++)
            {
                float angle = i / (float)segments * Mathf.PI * 2f;
                float jag = Random.Range(0.76f, 1.16f);
                float x = Mathf.Cos(angle) * radius * jag;
                float y = Mathf.Sin(angle) * radius * yScale * jag;
                vertices[i + 1] = new Vector3(x, y, 0f);
                uv[i + 1] = new Vector2(x / (radius * 2.2f) + 0.5f,
                    y / (radius * yScale * 2.2f) + 0.5f);
                int next = (i + 1) % segments;
                triangles[i * 3] = 0;
                triangles[i * 3 + 1] = i + 1;
                triangles[i * 3 + 2] = next + 1;
            }
            Mesh mesh = new Mesh { name = name + " Mesh" };
            mesh.vertices = vertices;
            mesh.uv = uv;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            GameObject mark = new GameObject(name);
            mark.transform.position = point + normal * 0.006f;
            mark.transform.rotation = Quaternion.LookRotation(SafeDirection(normal, Vector3.forward));
            mark.transform.Rotate(0f, 0f, Random.Range(0f, 360f), Space.Self);
            mark.AddComponent<MeshFilter>().sharedMesh = mesh;
            mark.AddComponent<MeshRenderer>().sharedMaterial = material;
            Object.Destroy(mark, lifetime);
        }

        private static Material GetDustMaterial()
        {
            if (dustMaterial != null) return dustMaterial;
            Material authored = FindLoadedMaterial("ABD_SmokeParticle");
            dustMaterial = authored != null
                ? new Material(authored) { name = "Runtime Soft Dust" }
                : CreateParticleMaterial("Runtime Soft Dust", false);
            return dustMaterial;
        }

        private static Material GetSparkMaterial()
        {
            if (sparkMaterial != null) return sparkMaterial;
            Material authored = FindLoadedMaterial("ABD_Tracer");
            sparkMaterial = authored != null
                ? new Material(authored) { name = "Runtime Hot Fragments" }
                : CreateParticleMaterial("Runtime Hot Fragments", true);
            return sparkMaterial;
        }

        private static Material GetSmokeMaterial()
        {
            if (smokeMaterial != null) return smokeMaterial;
            Material authored = FindLoadedMaterial("ABD_SmokeParticle");
            smokeMaterial = authored != null
                ? new Material(authored) { name = "Runtime Volumetric Smoke" }
                : CreateParticleMaterial("Runtime Volumetric Smoke", false);
            return smokeMaterial;
        }

        private static Material GetFlameMaterial()
        {
            if (flameMaterial != null) return flameMaterial;
            Material authored = FindLoadedMaterial("ABD_FireParticle");
            flameMaterial = authored != null
                ? new Material(authored) { name = "Runtime Ballistic Flame" }
                : CreateParticleMaterial("Runtime Ballistic Flame", true);
            return flameMaterial;
        }

        private static Material GetBulletHoleMaterial()
        {
            if (bulletHoleMaterial != null) return bulletHoleMaterial;
            Material authored = FindLoadedMaterial("ABD_DarkStone");
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            bulletHoleMaterial = authored != null
                ? new Material(authored) { name = "Runtime Ballistic Puncture" }
                : new Material(shader) { name = "Runtime Ballistic Puncture" };
            bulletHoleMaterial.SetColor("_BaseColor", new Color(0.030f, 0.026f, 0.021f, 1f));
            bulletHoleMaterial.SetFloat("_Smoothness", 0.01f);
            return bulletHoleMaterial;
        }

        private static Material GetBulletChipMaterial()
        {
            if (bulletChipMaterial != null) return bulletChipMaterial;
            Material authored = FindLoadedMaterial("ABD_WeatheredStone");
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            bulletChipMaterial = authored != null
                ? new Material(authored) { name = "Runtime Fresh Bullet Chip" }
                : new Material(shader) { name = "Runtime Fresh Bullet Chip" };
            bulletChipMaterial.SetColor("_BaseColor", new Color(0.66f, 0.61f, 0.51f, 1f));
            bulletChipMaterial.SetFloat("_Smoothness", 0.025f);
            return bulletChipMaterial;
        }

        private static Material GetScorchMaterial()
        {
            if (scorchMaterial != null) return scorchMaterial;
            Material authored = FindLoadedMaterial("ABD_DarkStone");
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            scorchMaterial = authored != null
                ? new Material(authored) { name = "Runtime Armor Scorch" }
                : new Material(shader) { name = "Runtime Armor Scorch" };
            scorchMaterial.SetColor("_BaseColor", new Color(0.045f, 0.034f, 0.024f, 1f));
            scorchMaterial.SetFloat("_Smoothness", 0.03f);
            return scorchMaterial;
        }

        private static Material FindLoadedMaterial(string materialName)
        {
            // These authored particle materials are already referenced by the level's ambient
            // smoke and muzzle systems, so they are loaded without an AssetDatabase dependency.
            // Reusing their verified URP transparency setup avoids platform-specific shader
            // keyword differences while still giving each runtime effect its own material copy.
            foreach (Material material in Resources.FindObjectsOfTypeAll<Material>())
            {
                if (material != null && material.name == materialName)
                {
                    return material;
                }
            }
            return null;
        }

        private static Material CreateParticleMaterial(string name, bool additive)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            Material material = new Material(shader) { name = name };
            material.SetTexture("_BaseMap", GetSoftParticleTexture());
            material.SetTexture("_MainTex", GetSoftParticleTexture());
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", additive ? 1f : 0f);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            material.SetFloat("_ZWrite", 0f);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.SetOverrideTag("RenderType", "Transparent");
            material.renderQueue = (int)RenderQueue.Transparent;
            return material;
        }

        private static Texture2D GetSoftParticleTexture()
        {
            if (softParticleTexture != null) return softParticleTexture;
            const int resolution = 64;
            softParticleTexture = new Texture2D(resolution, resolution, TextureFormat.RGBA32, false)
            {
                name = "Runtime Soft Irregular Particle",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave
            };
            Color[] pixels = new Color[resolution * resolution];
            for (int y = 0; y < resolution; y++)
            {
                for (int x = 0; x < resolution; x++)
                {
                    float nx = (x + 0.5f) / resolution * 2f - 1f;
                    float ny = (y + 0.5f) / resolution * 2f - 1f;
                    float radius = Mathf.Sqrt(nx * nx + ny * ny);
                    float edge = Mathf.Clamp01(1f - radius);
                    float broadNoise = Mathf.PerlinNoise(x * 0.085f + 7.2f, y * 0.085f + 19.4f);
                    float fineNoise = Mathf.PerlinNoise(x * 0.21f + 31.1f, y * 0.21f + 3.8f);
                    float alpha = Mathf.Pow(edge, 1.28f) * Mathf.Lerp(0.48f, 1f,
                        broadNoise * 0.72f + fineNoise * 0.28f);
                    pixels[y * resolution + x] = new Color(1f, 1f, 1f, alpha);
                }
            }
            softParticleTexture.SetPixels(pixels);
            softParticleTexture.Apply(false, true);
            return softParticleTexture;
        }
    }

    internal sealed class TransientCombatLight : MonoBehaviour
    {
        private Light effectLight;
        private float initialIntensity;
        private float lifetime;
        private float createdAt;

        public void Configure(Light target, float intensity, float duration)
        {
            effectLight = target;
            initialIntensity = intensity;
            lifetime = Mathf.Max(0.01f, duration);
            createdAt = Time.time;
        }

        private void Update()
        {
            if (effectLight == null)
            {
                return;
            }

            float progress = Mathf.Clamp01((Time.time - createdAt) / lifetime);
            effectLight.intensity = initialIntensity * (1f - progress) * (1f - progress);
        }
    }
}
