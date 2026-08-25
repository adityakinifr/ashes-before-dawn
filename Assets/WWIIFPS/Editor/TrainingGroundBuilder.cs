using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace WWIIFPS.Editor
{
    [InitializeOnLoad]
    public static class TrainingGroundBuilder
    {
        private const string ScenePath = "Assets/Scenes/TrainingGround.unity";
        private const string MaterialFolder = "Assets/WWIIFPS/Materials";

        static TrainingGroundBuilder()
        {
            EditorApplication.delayCall += BuildAutomaticallyOnce;
        }

        private static void BuildAutomaticallyOnce()
        {
            if (!File.Exists(ScenePath) && !EditorApplication.isPlayingOrWillChangePlaymode)
            {
                BuildTrainingGround();
            }
        }

        [MenuItem("WWII FPS/Rebuild Training Ground")]
        public static void BuildTrainingGround()
        {
            EnsureFolder("Assets/WWIIFPS", "Materials");

            Material grass = GetOrCreateMaterial("Grass", new Color(0.24f, 0.31f, 0.16f));
            Material dirt = GetOrCreateMaterial("Dirt", new Color(0.28f, 0.22f, 0.15f));
            Material concrete = GetOrCreateMaterial("Concrete", new Color(0.38f, 0.39f, 0.37f));
            Material wood = GetOrCreateMaterial("Wood", new Color(0.31f, 0.19f, 0.09f));
            Material militaryGreen = GetOrCreateMaterial("MilitaryGreen", new Color(0.16f, 0.22f, 0.12f));
            Material darkMetal = GetOrCreateMaterial("DarkMetal", new Color(0.08f, 0.09f, 0.08f), 0.65f);
            Material brass = GetOrCreateMaterial("Brass", new Color(0.48f, 0.34f, 0.10f), 0.7f);
            Material tracer = GetOrCreateUnlitMaterial("Tracer", new Color(1f, 0.65f, 0.12f));

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            scene.name = "TrainingGround";

            CreateLighting();
            CreateEnvironment(grass, dirt, concrete, wood);
            GameObject player = CreatePlayer(darkMetal, wood, brass, tracer);
            CreateTargets(militaryGreen, darkMetal, concrete);

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Selection.activeGameObject = player;
            SceneView.lastActiveSceneView?.FrameSelected();
            Debug.Log("WWII FPS training ground created. Press Play to test it.");
        }

        private static void CreateLighting()
        {
            GameObject sunObject = new GameObject("Sun");
            Light sun = sunObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.4f;
            sun.color = new Color(1f, 0.92f, 0.78f);
            sun.shadows = LightShadows.Soft;
            sunObject.transform.rotation = Quaternion.Euler(42f, -28f, 0f);

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.46f, 0.53f, 0.61f);
            RenderSettings.ambientEquatorColor = new Color(0.28f, 0.29f, 0.25f);
            RenderSettings.ambientGroundColor = new Color(0.12f, 0.11f, 0.09f);
            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(0.53f, 0.57f, 0.55f);
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 42f;
            RenderSettings.fogEndDistance = 115f;
        }

        private static void CreateEnvironment(Material grass, Material dirt, Material concrete, Material wood)
        {
            GameObject environment = new GameObject("Environment");

            CreatePrimitive(PrimitiveType.Cube, "Ground", new Vector3(0f, -0.5f, 18f),
                new Vector3(64f, 1f, 86f), grass, environment.transform);
            CreatePrimitive(PrimitiveType.Cube, "Firing Lane", new Vector3(0f, 0.02f, 19f),
                new Vector3(9f, 0.04f, 70f), dirt, environment.transform);

            for (int i = 0; i < 7; i++)
            {
                float z = -8f + i * 10f;
                CreatePrimitive(PrimitiveType.Cube, $"Left Barrier {i + 1}", new Vector3(-6.2f, 0.65f, z),
                    new Vector3(2.8f, 1.3f, 0.7f), concrete, environment.transform);
                CreatePrimitive(PrimitiveType.Cube, $"Right Barrier {i + 1}", new Vector3(6.2f, 0.65f, z),
                    new Vector3(2.8f, 1.3f, 0.7f), concrete, environment.transform);
            }

            for (int i = 0; i < 12; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;
                Vector3 position = new Vector3(side * (9f + (i % 3) * 2.2f), 0.55f, -4f + i * 5.2f);
                GameObject crate = CreatePrimitive(PrimitiveType.Cube, $"Supply Crate {i + 1}", position,
                    new Vector3(1.1f, 1.1f, 1.1f), wood, environment.transform);
                crate.transform.rotation = Quaternion.Euler(0f, i * 17f, 0f);
            }

            CreatePrimitive(PrimitiveType.Cube, "Backstop", new Vector3(0f, 2.5f, 53f),
                new Vector3(30f, 5f, 1.2f), concrete, environment.transform);
        }

        private static GameObject CreatePlayer(Material darkMetal, Material wood, Material brass, Material tracer)
        {
            GameObject player = new GameObject("Player");
            player.transform.position = new Vector3(0f, 1f, -12f);

            CharacterController characterController = player.AddComponent<CharacterController>();
            characterController.height = 1.85f;
            characterController.radius = 0.34f;
            characterController.center = Vector3.zero;
            characterController.stepOffset = 0.3f;

            GameObject cameraObject = new GameObject("Player Camera");
            cameraObject.tag = "MainCamera";
            cameraObject.transform.SetParent(player.transform, false);
            cameraObject.transform.localPosition = new Vector3(0f, 0.68f, 0f);
            Camera playerCamera = cameraObject.AddComponent<Camera>();
            playerCamera.fieldOfView = 72f;
            playerCamera.nearClipPlane = 0.03f;
            cameraObject.AddComponent<AudioListener>();

            FpsPlayerController controller = player.AddComponent<FpsPlayerController>();
            controller.Configure(cameraObject.transform);

            GameObject weaponRoot = new GameObject("M1 Rifle Placeholder");
            weaponRoot.transform.SetParent(cameraObject.transform, false);
            weaponRoot.transform.localPosition = new Vector3(0.34f, -0.30f, 0.62f);
            weaponRoot.transform.localRotation = Quaternion.Euler(2f, -2f, 0f);

            CreateVisualPrimitive(PrimitiveType.Cube, "Receiver", new Vector3(0f, 0f, 0f),
                new Vector3(0.12f, 0.12f, 0.55f), darkMetal, weaponRoot.transform);
            CreateVisualPrimitive(PrimitiveType.Cube, "Stock", new Vector3(0f, -0.025f, -0.35f),
                new Vector3(0.16f, 0.16f, 0.42f), wood, weaponRoot.transform);
            CreateVisualPrimitive(PrimitiveType.Cylinder, "Barrel", new Vector3(0f, 0.02f, 0.52f),
                new Vector3(0.035f, 0.38f, 0.035f), darkMetal, weaponRoot.transform,
                Quaternion.Euler(90f, 0f, 0f));
            CreateVisualPrimitive(PrimitiveType.Cube, "Rear Sight", new Vector3(0f, 0.10f, 0.05f),
                new Vector3(0.06f, 0.08f, 0.04f), brass, weaponRoot.transform);

            GameObject muzzle = new GameObject("Muzzle");
            muzzle.transform.SetParent(weaponRoot.transform, false);
            muzzle.transform.localPosition = new Vector3(0f, 0.02f, 0.92f);

            Light flash = muzzle.AddComponent<Light>();
            flash.type = LightType.Point;
            flash.range = 3.5f;
            flash.intensity = 4f;
            flash.color = new Color(1f, 0.55f, 0.12f);
            flash.enabled = false;

            LineRenderer trail = weaponRoot.AddComponent<LineRenderer>();
            trail.useWorldSpace = true;
            trail.startWidth = 0.018f;
            trail.endWidth = 0.006f;
            trail.material = tracer;
            trail.positionCount = 0;

            Rifle rifle = weaponRoot.AddComponent<Rifle>();
            rifle.Configure(playerCamera, muzzle.transform, flash, null, trail);

            PrototypeHud hud = player.AddComponent<PrototypeHud>();
            hud.Configure(rifle);
            return player;
        }

        private static void CreateTargets(Material uniform, Material helmet, Material baseMaterial)
        {
            GameObject targetGroup = new GameObject("Targets");
            Vector3[] positions =
            {
                new Vector3(-3f, 0f, 8f),
                new Vector3(2.5f, 0f, 16f),
                new Vector3(-1f, 0f, 26f),
                new Vector3(3.3f, 0f, 36f),
                new Vector3(-3.5f, 0f, 46f)
            };

            for (int i = 0; i < positions.Length; i++)
            {
                GameObject target = new GameObject($"Target Dummy {i + 1}");
                target.transform.SetParent(targetGroup.transform);
                target.transform.position = positions[i];

                CreatePrimitive(PrimitiveType.Cube, "Base", new Vector3(0f, 0.15f, 0f),
                    new Vector3(0.9f, 0.3f, 0.7f), baseMaterial, target.transform, true);
                CreatePrimitive(PrimitiveType.Capsule, "Torso", new Vector3(0f, 1.35f, 0f),
                    new Vector3(0.72f, 0.9f, 0.42f), uniform, target.transform, true);
                CreatePrimitive(PrimitiveType.Sphere, "Head", new Vector3(0f, 2.25f, 0f),
                    new Vector3(0.42f, 0.48f, 0.42f), uniform, target.transform, true);
                CreatePrimitive(PrimitiveType.Sphere, "Helmet", new Vector3(0f, 2.45f, 0f),
                    new Vector3(0.56f, 0.24f, 0.56f), helmet, target.transform, true);

                target.AddComponent<TargetDummy>();
            }
        }

        private static GameObject CreatePrimitive(PrimitiveType primitiveType, string objectName, Vector3 position,
            Vector3 scale, Material material, Transform parent, bool localPosition = false)
        {
            GameObject gameObject = GameObject.CreatePrimitive(primitiveType);
            gameObject.name = objectName;
            gameObject.transform.SetParent(parent, false);
            gameObject.transform.localScale = scale;
            gameObject.transform.position = localPosition ? parent.TransformPoint(position) : position;
            gameObject.GetComponent<Renderer>().sharedMaterial = material;
            return gameObject;
        }

        private static GameObject CreateVisualPrimitive(PrimitiveType primitiveType, string objectName,
            Vector3 localPosition, Vector3 localScale, Material material, Transform parent, Quaternion? localRotation = null)
        {
            GameObject gameObject = GameObject.CreatePrimitive(primitiveType);
            gameObject.name = objectName;
            gameObject.transform.SetParent(parent, false);
            gameObject.transform.localPosition = localPosition;
            gameObject.transform.localScale = localScale;
            gameObject.transform.localRotation = localRotation ?? Quaternion.identity;
            gameObject.GetComponent<Renderer>().sharedMaterial = material;
            Object.DestroyImmediate(gameObject.GetComponent<Collider>());
            return gameObject;
        }

        private static void EnsureFolder(string parent, string child)
        {
            string path = $"{parent}/{child}";
            if (!AssetDatabase.IsValidFolder(path))
            {
                AssetDatabase.CreateFolder(parent, child);
            }
        }

        private static Material GetOrCreateMaterial(string name, Color color, float smoothness = 0.1f)
        {
            string path = $"{MaterialFolder}/{name}.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null)
            {
                return material;
            }

            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            material = new Material(shader) { name = name, color = color };
            material.SetFloat("_Smoothness", smoothness);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static Material GetOrCreateUnlitMaterial(string name, Color color)
        {
            string path = $"{MaterialFolder}/{name}.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null)
            {
                return material;
            }

            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            material = new Material(shader) { name = name, color = color };
            AssetDatabase.CreateAsset(material, path);
            return material;
        }
    }
}
