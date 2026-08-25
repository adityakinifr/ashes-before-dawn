using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace WWIIFPS.Editor
{
    [InitializeOnLoad]
    public static class AshesBeforeDawnBuilder
    {
        private const string FrontendScenePath = "Assets/Scenes/Frontend.unity";
        private const string LevelScenePath = "Assets/Scenes/Level1_SilentBell.unity";
        private const string MaterialFolder = "Assets/WWIIFPS/Materials";
        private const string ArmorTexturePath = "Assets/WWIIFPS/Textures/WeatheredArmorSteel.png";
        private const string ShermanPaintTexturePath = "Assets/WWIIFPS/Textures/ShermanOliveDrab.png";
        private const string PanzerCamoTexturePath = "Assets/WWIIFPS/Textures/PanzerThreeToneCamo.png";
        private const string StoneTexturePath = "Assets/WWIIFPS/Textures/ItalianLimestonePlaster.png";
        private const string CobblestoneTexturePath = "Assets/WWIIFPS/Textures/WetItalianCobblestone.png";
        private const string CobblestoneNormalPath = "Assets/WWIIFPS/Textures/WetItalianCobblestone_Normal.png";
        private const string StoneNormalPath = "Assets/WWIIFPS/Textures/ItalianLimestonePlaster_Normal.png";
        private const string ArmorNormalPath = "Assets/WWIIFPS/Textures/WeatheredArmorSteel_Normal.png";
        private const string ShermanPaintNormalPath = "Assets/WWIIFPS/Textures/ShermanOliveDrab_Normal.png";
        private const string PanzerNormalPath = "Assets/WWIIFPS/Textures/PanzerThreeToneCamo_Normal.png";
        private const string SmokeSpritePath = "Assets/WWIIFPS/Textures/SoftBattleSmoke.png";
        private const string OliveFoliageTexturePath = "Assets/WWIIFPS/Textures/OliveFoliageCard.png";
        private const string CypressFoliageTexturePath = "Assets/WWIIFPS/Textures/CypressFoliageCard.png";
        private const string WeatheredWoodTexturePath = "Assets/WWIIFPS/Textures/WeatheredShutterWood.png";
        private const string WeatheredWoodNormalPath = "Assets/WWIIFPS/Textures/WeatheredShutterWood_Normal.png";
        private const string FieldGreyWoolTexturePath = "Assets/WWIIFPS/Textures/GermanFieldGreyWool.png";
        private const string FieldGreyWoolNormalPath = "Assets/WWIIFPS/Textures/GermanFieldGreyWool_Normal.png";
        private const string SoldierSkinTexturePath = "Assets/WWIIFPS/Textures/WeatheredSoldierSkin.png";
        private const string SoldierSkinNormalPath = "Assets/WWIIFPS/Textures/WeatheredSoldierSkin_Normal.png";
        private const string DarkLeatherTexturePath = "Assets/WWIIFPS/Textures/WornMilitaryLeather.png";
        private const string DarkLeatherNormalPath = "Assets/WWIIFPS/Textures/WornMilitaryLeather_Normal.png";
        private const string ApennineGroundTexturePath = "Assets/WWIIFPS/Textures/RainDarkenedApennineGround.png";
        private const string ApennineGroundNormalPath = "Assets/WWIIFPS/Textures/RainDarkenedApennineGround_Normal.png";
        private const string SkyPanoramaTexturePath = "Assets/WWIIFPS/Textures/PredawnStormPanorama.png";
        private const string ModelFolder = "Assets/WWIIFPS/Models/Realism";
        private const string LatestRevisionBuildKey = "WWIIFPS.ABD.ClearWeightedCollapse.v27";

        private sealed class TankBuild
        {
            public TankActor Actor;
            public GameObject Root;
            public GameObject RearArmorZone;
        }

        static AshesBeforeDawnBuilder()
        {
            EditorApplication.delayCall += BuildAutomaticallyOnce;
            EditorApplication.delayCall += BuildLatestRevisionOnce;
        }

        private static void BuildLatestRevisionOnce()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode ||
                SessionState.GetBool(LatestRevisionBuildKey, false))
            {
                return;
            }

            BuildCampaignOpening();
            SessionState.SetBool(LatestRevisionBuildKey, true);
        }

        private static void BuildAutomaticallyOnce()
        {
            if (!EditorApplication.isPlayingOrWillChangePlaymode &&
                (AssetDatabase.LoadAssetAtPath<SceneAsset>(FrontendScenePath) == null ||
                 AssetDatabase.LoadAssetAtPath<SceneAsset>(LevelScenePath) == null))
            {
                BuildCampaignOpening();
            }
        }

        [MenuItem("WWII FPS/Build Ashes Before Dawn Level 1")]
        public static void BuildCampaignOpening()
        {
            EnsureFolder("Assets/WWIIFPS", "Materials");
            EnsureFolder("Assets/WWIIFPS", "Settings");
            ConfigureModelImporters();
            ConfigureNormalTextureImporters();
            ConfigureSurfaceTextureImporters();
            MaterialSet materials = CreateMaterials();

            BuildFrontendScene();
            BuildLevelOneScene(materials);

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(FrontendScenePath, true),
                new EditorBuildSettingsScene(LevelScenePath, true),
                new EditorBuildSettingsScene("Assets/Scenes/TrainingGround.unity", false)
            };

            PlayerSettings.productName = "Ashes Before Dawn";
            PlayerSettings.companyName = "Emberline Interactive";
            PlayerSettings.defaultScreenWidth = 1600;
            PlayerSettings.defaultScreenHeight = 900;
            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene(FrontendScenePath, OpenSceneMode.Single);
            Debug.Log("Ashes Before Dawn frontend and Level 1 created successfully.");
        }

        private static void BuildFrontendScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            scene.name = "Frontend";

            GameObject cameraObject = new GameObject("Frontend Camera");
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            cameraObject.AddComponent<AudioListener>();

            GameObject controller = new GameObject("Ashes Before Dawn — Frontend");
            controller.AddComponent<FrontEndController>();

            EditorSceneManager.SaveScene(scene, FrontendScenePath);
        }

        private static void BuildLevelOneScene(MaterialSet materials)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            scene.name = "Level1_SilentBell";

            CreateLevelLighting(materials);
            CreateRainWeather(materials);
            new GameObject("Predawn Wind and Distant Artillery").AddComponent<AmbientBattleAudio>();
            GameObject environment = CreateVillageEnvironment(materials);
            PlayerBuild player = CreateMissionPlayer(materials);
            CreateLucia(player.Root.transform, materials);

            GameObject radio = CreateFieldRadio(materials);
            GameObject piatCache = CreatePiatCache(materials);
            CreateEnemyPatrols(player.Root.transform, player.Vitals, materials);

            TankBuild sherman = CreateSherman(materials, player);
            TankBuild panzer = CreatePanzerIV(materials);
            CreateTankEncounterSetPiece(materials, environment.transform);

            GameObject directorObject = new GameObject("Mission Director");
            Level1Director director = directorObject.AddComponent<Level1Director>();

            GameObject duelObject = new GameObject("Sherman vs Panzer IV — Duel Director");
            TankDuelController duel = duelObject.AddComponent<TankDuelController>();
            duel.Configure(sherman.Actor, panzer.Actor, director,
                new Vector3(-4.35f, 0f, 69.5f), new Vector3(4.15f, 0f, 79.5f));

            panzer.Root.AddComponent<TankDamageZone>().Configure(duel, false);
            panzer.RearArmorZone.GetComponent<TankDamageZone>().Configure(duel, true);
            director.Configure(player.Root.transform, player.Weapon, player.Vitals, radio, piatCache, duel);

            GameObject boundary = new GameObject("Mission Boundaries");
            CreateBoundary(new Vector3(-30f, 2f, 18f), new Vector3(1f, 4f, 250f), boundary.transform);
            CreateBoundary(new Vector3(30f, 2f, 18f), new Vector3(1f, 4f, 250f), boundary.transform);
            CreateBoundary(new Vector3(0f, 2f, -104f), new Vector3(60f, 4f, 1f), boundary.transform);
            CreateBoundary(new Vector3(0f, 2f, 142f), new Vector3(60f, 4f, 1f), boundary.transform);

            ConfigureEnvironmentStaticFlags(environment);
            EditorSceneManager.SaveScene(scene, LevelScenePath);
        }

        private static void ConfigureEnvironmentStaticFlags(GameObject environment)
        {
            StaticEditorFlags flags = StaticEditorFlags.BatchingStatic |
                                      StaticEditorFlags.OccludeeStatic |
                                      StaticEditorFlags.ReflectionProbeStatic;
            foreach (Renderer renderer in environment.GetComponentsInChildren<Renderer>(true))
            {
                if (renderer is ParticleSystemRenderer ||
                    renderer.GetComponentInParent<FoliageWindField>() != null)
                {
                    continue;
                }
                GameObjectUtility.SetStaticEditorFlags(renderer.gameObject, flags);
            }
        }

        private static void CreateLevelLighting(MaterialSet materials)
        {
            GameObject moonObject = new GameObject("Predawn Key Light");
            Light moon = moonObject.AddComponent<Light>();
            moon.type = LightType.Directional;
            moon.intensity = 1.12f;
            moon.color = new Color(0.72f, 0.79f, 0.90f);
            moon.shadows = LightShadows.Soft;
            moonObject.transform.rotation = Quaternion.Euler(39f, -34f, 0f);

            GameObject fillObject = new GameObject("Cold Horizon Fill");
            Light fill = fillObject.AddComponent<Light>();
            fill.type = LightType.Directional;
            fill.intensity = 0.24f;
            fill.color = new Color(0.54f, 0.54f, 0.56f);
            fill.shadows = LightShadows.None;
            fillObject.transform.rotation = Quaternion.Euler(18f, 145f, 0f);

            GameObject dawnRimObject = new GameObject("Distant Dawn Rim");
            Light dawnRim = dawnRimObject.AddComponent<Light>();
            dawnRim.type = LightType.Directional;
            dawnRim.intensity = 0.22f;
            dawnRim.color = new Color(1f, 0.58f, 0.34f);
            dawnRim.shadows = LightShadows.None;
            dawnRimObject.transform.rotation = Quaternion.Euler(9f, 205f, 0f);

            RenderSettings.skybox = materials.Skybox;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.18f, 0.22f, 0.29f);
            RenderSettings.ambientEquatorColor = new Color(0.11f, 0.12f, 0.13f);
            RenderSettings.ambientGroundColor = new Color(0.04f, 0.045f, 0.042f);
            RenderSettings.ambientIntensity = 0.86f;
            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(0.13f, 0.17f, 0.22f);
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.0054f;

            CreateCinematicPostProcessing();
        }

        private static void CreateCinematicPostProcessing()
        {
            const string profilePath = "Assets/WWIIFPS/Settings/ABD_Level1_Cinematic.asset";
            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(profilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, profilePath);
            }

            profile.components.Clear();

            Tonemapping tonemapping = profile.Add<Tonemapping>(true);
            tonemapping.mode.Override(TonemappingMode.ACES);

            ColorAdjustments grade = profile.Add<ColorAdjustments>(true);
            grade.postExposure.Override(0.08f);
            grade.contrast.Override(14f);
            grade.saturation.Override(-8f);
            grade.colorFilter.Override(new Color(0.96f, 0.975f, 1f));

            Bloom bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(1.05f);
            bloom.intensity.Override(0.18f);
            bloom.scatter.Override(0.55f);

            Vignette vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(0.18f);
            vignette.smoothness.Override(0.72f);

            FilmGrain grain = profile.Add<FilmGrain>(true);
            grain.type.Override(FilmGrainLookup.Thin1);
            grain.intensity.Override(0.11f);
            grain.response.Override(0.72f);

            WhiteBalance whiteBalance = profile.Add<WhiteBalance>(true);
            whiteBalance.temperature.Override(-4f);
            whiteBalance.tint.Override(-1f);

            EditorUtility.SetDirty(profile);

            GameObject volumeObject = new GameObject("Global Cinematic Grade");
            Volume volume = volumeObject.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 10f;
            volume.sharedProfile = profile;
        }

        private static void CreateRainWeather(MaterialSet materials)
        {
            GameObject rainObject = new GameObject("Fine Predawn Rain");
            rainObject.transform.position = new Vector3(0f, 24f, 18f);
            ParticleSystem rain = rainObject.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = rain.main;
            main.playOnAwake = true;
            main.loop = true;
            main.maxParticles = 2600;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.25f, 2.1f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.018f, 0.035f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.72f, 0.80f, 0.88f, 0.22f), new Color(0.55f, 0.64f, 0.74f, 0.10f));
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            ParticleSystem.EmissionModule emission = rain.emission;
            emission.rateOverTime = 520f;
            ParticleSystem.ShapeModule shape = rain.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(58f, 1f, 238f);
            ParticleSystem.VelocityOverLifetimeModule velocity = rain.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = new ParticleSystem.MinMaxCurve(0.65f, 1.1f);
            velocity.y = new ParticleSystem.MinMaxCurve(-20f, -15f);
            velocity.z = new ParticleSystem.MinMaxCurve(-0.35f, 0.15f);

            ParticleSystemRenderer renderer = rainObject.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.velocityScale = 0.08f;
            renderer.lengthScale = 4.8f;
            renderer.sharedMaterial = materials.RainParticle;
        }

        private static GameObject CreateVillageEnvironment(MaterialSet m)
        {
            GameObject world = new GameObject("San Celeste");

            Primitive(PrimitiveType.Cube, "Mountain Ground", new Vector3(0f, -0.55f, 24f),
                new Vector3(180f, 1.1f, 330f), m.Ground, world.transform);
            Primitive(PrimitiveType.Cube, "Wet Stone Road", new Vector3(0f, 0.015f, 14f),
                new Vector3(8.5f, 0.03f, 236f), m.Road, world.transform);

            CreateValleyBackdrop(m, world.transform);

            for (int i = 0; i < 20; i++)
            {
                GameObject cobbles = Model($"{ModelFolder}/Wet_Cobblestone_Road_Segment.fbx",
                    $"Authored Cobblestone Segment {i + 1}", world.transform);
                cobbles.transform.localPosition = new Vector3(0f, 0.035f, -94f + i * 12f);
                ApplyModelMaterials(cobbles, m, m.WindowDark);
            }

            for (int i = 0; i < 18; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;
                float z = -86f + (i / 2) * 6.1f;
                float x = side * (7.8f + (i % 3) * 2.1f);
                CreateOliveTree(new Vector3(x, 0f, z), 0.85f + (i % 4) * 0.08f, m, world.transform);
            }

            for (int i = 0; i < 16; i++)
            {
                float z = -88f + i * 4.1f;
                Primitive(PrimitiveType.Cube, $"Dry Stone Wall Left {i + 1}", new Vector3(-5.7f, 0.42f, z),
                    new Vector3(0.55f, 0.84f, 3.5f), m.StoneDark, world.transform);
                Primitive(PrimitiveType.Cube, $"Dry Stone Wall Right {i + 1}", new Vector3(5.7f, 0.42f, z),
                    new Vector3(0.55f, 0.84f, 3.5f), m.StoneDark, world.transform);
            }

            CreateSouthGate(m, world.transform);

            for (int i = 0; i < 6; i++)
            {
                float z = -16f + i * 14f;
                CreateHouse(new Vector3(-10.5f - (i % 2) * 0.8f, 0f, z),
                    new Vector3(8f, 5.5f + (i % 3), 9f), i % 2 == 0, m, world.transform);
                CreateHouse(new Vector3(10.5f + (i % 2) * 0.8f, 0f, z + 5f),
                    new Vector3(8.5f, 5.2f + ((i + 1) % 3), 8f), i % 2 != 0, m, world.transform);
            }

            CreateChurchAndBellTower(m, world.transform);
            CreateVillageSquare(m, world.transform);

            for (int i = 0; i < 8; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;
                CreateCypress(new Vector3(side * (23f + (i % 3)), 0f, -8f + i * 18f),
                    1f + (i % 2) * 0.12f, m, world.transform);
            }

            for (int i = 0; i < 6; i++)
            {
                CreateWarmLamp(new Vector3(i % 2 == 0 ? -8.5f : 8.5f, 3.4f, -12f + i * 19f),
                    m, world.transform);
            }

            CreateStreetDressing(m, world.transform);
            CreateHeroDetailing(m, world.transform);
            CreateFoliagePass(m, world.transform);

            return world;
        }

        private static void CreateValleyBackdrop(MaterialSet m, Transform parent)
        {
            GameObject valley = new GameObject("Layered Apennine Valley Backdrop");
            valley.transform.SetParent(parent, false);

            CreateValleyTerrainSurface(m.Ground, valley.transform);

            // Sparse silhouettes break up the ridge line without flooding the playable
            // streets with geometry.  Fog naturally softens these into distance layers.
            for (int i = 0; i < 18; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;
                float x = side * (31f + (i % 5) * 5.8f);
                float z = -34f + i * 12.8f;
                CreateCypress(new Vector3(x, 0.15f + (i % 3) * 0.12f, z),
                    0.72f + (i % 4) * 0.08f, m, valley.transform);
            }

            for (int i = 0; i < 12; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;
                CreateOliveTree(new Vector3(side * (27f + (i % 4) * 6.2f), 0.05f,
                    -42f + i * 17.2f), 0.58f + (i % 3) * 0.08f, m, valley.transform);
            }
        }

        private static void CreateValleyTerrainSurface(Material material, Transform parent)
        {
            const int columns = 41;
            const int rows = 53;
            const float halfWidth = 104f;
            const float minimumZ = -112f;
            const float maximumZ = 252f;
            Vector3[] vertices = new Vector3[columns * rows];
            Vector2[] uv = new Vector2[vertices.Length];

            for (int row = 0; row < rows; row++)
            {
                float rowT = row / (float)(rows - 1);
                float z = Mathf.Lerp(minimumZ, maximumZ, rowT);
                float rearWeight = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(122f, 242f, z));
                for (int column = 0; column < columns; column++)
                {
                    float columnT = column / (float)(columns - 1);
                    float x = Mathf.Lerp(-halfWidth, halfWidth, columnT);
                    float sideWeight = Mathf.SmoothStep(0f, 1f,
                        Mathf.InverseLerp(23f, halfWidth, Mathf.Abs(x)));
                    float shoulder = Mathf.Pow(sideWeight, 1.22f) * 23f;
                    float distantRise = Mathf.Pow(rearWeight, 1.45f) * 20f;
                    float broadUndulation = Mathf.Sin(x * 0.095f + z * 0.031f) * 1.35f +
                                             Mathf.Sin(x * 0.043f - z * 0.067f + 1.7f) * 0.82f +
                                             Mathf.Sin(x * 0.181f + z * 0.019f + 0.6f) * 0.38f;
                    float noiseInfluence = Mathf.Clamp01(sideWeight * 0.95f + rearWeight * 0.72f);
                    float y = -0.42f + shoulder + distantRise + broadUndulation * noiseInfluence;
                    if (Mathf.Abs(x) < 22f && z < 128f) y = -0.42f;

                    int index = row * columns + column;
                    vertices[index] = new Vector3(x, y, z);
                    uv[index] = new Vector2(columnT, rowT);
                }
            }

            int[] triangles = new int[(columns - 1) * (rows - 1) * 6];
            int triangle = 0;
            for (int row = 0; row < rows - 1; row++)
            {
                for (int column = 0; column < columns - 1; column++)
                {
                    int lowerLeft = row * columns + column;
                    int upperLeft = lowerLeft + columns;
                    triangles[triangle++] = lowerLeft;
                    triangles[triangle++] = upperLeft;
                    triangles[triangle++] = lowerLeft + 1;
                    triangles[triangle++] = lowerLeft + 1;
                    triangles[triangle++] = upperLeft;
                    triangles[triangle++] = upperLeft + 1;
                }
            }

            Mesh mesh = new Mesh { name = "Continuous Apennine Valley Terrain Mesh" };
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.uv = uv;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            GameObject terrain = new GameObject("Continuous Rain Darkened Apennine Terrain");
            terrain.transform.SetParent(parent, false);
            terrain.AddComponent<MeshFilter>().sharedMesh = mesh;
            terrain.AddComponent<MeshRenderer>().sharedMaterial = material;
        }

        private static void CreateSouthGate(MaterialSet m, Transform parent)
        {
            GameObject gate = new GameObject("Damaged South Gate");
            gate.transform.SetParent(parent, false);
            gate.transform.localPosition = new Vector3(0f, 0f, -28f);

            GameObject authoredGate = Model($"{ModelFolder}/Damaged_South_Gate.fbx",
                "Authored Battered South Gate", gate.transform);
            ApplyModelMaterials(authoredGate, m, m.WindowDark);
            AddBoxCollider(gate, new Vector3(-4.05f, 2.08f, 0f), new Vector3(2.15f, 4.16f, 2.78f));
            AddBoxCollider(gate, new Vector3(4.05f, 2.08f, 0f), new Vector3(2.15f, 4.16f, 2.78f));

#if false // Retained only as a blockout reference; the Blender-authored gate is used above.
            const float pierX = 4.05f;
            const float pierWidth = 2.15f;
            const float pierHeight = 4.15f;
            Primitive(PrimitiveType.Cube, "Left Gate Pier Core", new Vector3(-pierX, pierHeight * 0.5f, 0f),
                new Vector3(pierWidth, pierHeight, 2.75f), m.StoneDark, gate.transform, true);
            Primitive(PrimitiveType.Cube, "Right Gate Pier Core", new Vector3(pierX, pierHeight * 0.5f, 0f),
                new Vector3(pierWidth, pierHeight, 2.75f), m.StoneDark, gate.transform, true);

            // A ring of tapered voussoirs reads as load-bearing masonry rather than
            // a row of rotated rectangular blocks. The absent crown stones sell shell damage.
            const int voussoirCount = 21;
            const float archCenterY = 3.78f;
            const float segmentAngle = 180f / voussoirCount;
            for (int block = 0; block < voussoirCount; block++)
            {
                if (block == 9 || block == 10) continue;
                float gap = 0.72f + (block % 3) * 0.08f;
                float startAngle = block * segmentAngle + gap;
                float endAngle = (block + 1) * segmentAngle - gap;
                float radiusVariation = ((block * 17) % 5 - 2) * 0.025f;
                CreateArchVoussoir($"Tapered Weathered Voussoir {block + 1}",
                    new Vector3(0f, archCenterY, 0f),
                    2.92f + radiusVariation, 3.73f + radiusVariation,
                    startAngle, endAngle, 2.94f + (block % 2) * 0.035f,
                    block % 4 == 0 ? m.StoneDark : m.Stone, gate.transform);
            }

            // Offset ashlar leaves fine mortar joints and breaks the former ribbed silhouette.
            for (int course = 0; course < 9; course++)
            {
                float y = 0.24f + course * 0.45f;
                for (int sideIndex = 0; sideIndex < 2; sideIndex++)
                {
                    int pieces = course % 2 == 0 ? 3 : 2;
                    float pieceWidth = (pierWidth - 0.11f) / pieces;
                    for (int piece = 0; piece < pieces; piece++)
                    {
                        float localX = -pierWidth * 0.5f + pieceWidth * (piece + 0.5f);
                        float chip = ((course * 11 + piece * 7 + sideIndex) % 5 - 2) * 0.018f;
                        Primitive(PrimitiveType.Cube,
                            $"Pier Ashlar {sideIndex + 1}-{course + 1}-{piece + 1}",
                            new Vector3((sideIndex == 0 ? -pierX : pierX) + localX,
                                y + chip, -1.45f),
                            new Vector3(pieceWidth - 0.055f, 0.39f + chip, 0.17f),
                            (course + piece + sideIndex) % 4 == 0 ? m.StoneDark : m.Stone,
                            gate.transform, true, false,
                            Quaternion.Euler(0f, ((course + piece) % 3 - 1) * 1.1f, chip * 18f));
                    }
                }
            }

            for (int remnant = 0; remnant < 5; remnant++)
            {
                float width = remnant % 2 == 0 ? 0.86f : 0.68f;
                Primitive(PrimitiveType.Cube, $"Broken Left Spandrel Stone {remnant + 1}",
                    new Vector3(-4.42f + (remnant % 2) * 0.82f,
                        4.32f + (remnant / 2) * 0.48f, -0.08f),
                    new Vector3(width, 0.39f, 2.82f), remnant % 3 == 0 ? m.StoneDark : m.Stone,
                    gate.transform, true, false,
                    Quaternion.Euler(remnant * 0.8f, 0f, -2.5f + remnant * 1.1f));
            }

            for (int remnant = 0; remnant < 3; remnant++)
            {
                Primitive(PrimitiveType.Cube, $"Broken Right Spandrel Stone {remnant + 1}",
                    new Vector3(3.62f + (remnant % 2) * 0.78f,
                        4.28f + (remnant / 2) * 0.46f, -0.07f),
                    new Vector3(0.72f, 0.38f, 2.80f), remnant == 1 ? m.StoneDark : m.Stone,
                    gate.transform, true, false,
                    Quaternion.Euler(0f, remnant * 0.7f, 3.5f - remnant * 2.2f));
            }

            for (int rubble = 0; rubble < 28; rubble++)
            {
                float side = rubble % 2 == 0 ? -1f : 1f;
                float x = side * (2.65f + (rubble % 7) * 0.34f);
                float z = -1.25f + (rubble * 0.73f) % 2.5f;
                Vector3 size = new Vector3(0.30f + (rubble % 4) * 0.13f,
                    0.22f + (rubble % 3) * 0.11f, 0.34f + (rubble % 5) * 0.10f);
                Primitive(PrimitiveType.Cube, $"Gate Collapse Stone {rubble + 1}",
                    new Vector3(x, size.y * 0.48f, z), size,
                    rubble % 3 == 0 ? m.Roof : m.StoneDark, gate.transform, true, false,
                    Quaternion.Euler(rubble * 13f, rubble * 31f, rubble * 19f));
            }

            GameObject ironRemains = new GameObject("Bent Iron Gate Remains");
            ironRemains.transform.SetParent(gate.transform, false);
            ironRemains.transform.localPosition = new Vector3(-3.1f, 1.45f, -0.20f);
            ironRemains.transform.localRotation = Quaternion.Euler(0f, -12f, 8f);
            Primitive(PrimitiveType.Cube, "Gate Hinge Post", Vector3.zero,
                new Vector3(0.16f, 2.85f, 0.16f), m.DarkMetal, ironRemains.transform, true, false);
            for (int bar = 0; bar < 5; bar++)
            {
                Primitive(PrimitiveType.Cube, $"Bent Gate Bar {bar + 1}",
                    new Vector3(0.48f + bar * 0.38f, 0.12f + (bar % 2) * 0.18f, 0f),
                    new Vector3(0.09f, 2.25f - bar * 0.12f, 0.09f), m.DarkMetal,
                    ironRemains.transform, true, false,
                    Quaternion.Euler(0f, 0f, -18f - bar * 7f));
            }
            Primitive(PrimitiveType.Cube, "Twisted Gate Crossrail", new Vector3(1.05f, 0.62f, 0f),
                new Vector3(2.35f, 0.11f, 0.11f), m.DarkMetal, ironRemains.transform, true, false,
                Quaternion.Euler(0f, 0f, -12f));
#endif

            for (int weed = 0; weed < 6; weed++)
            {
                float side = weed % 2 == 0 ? -1f : 1f;
                GameObject plant = Model($"{ModelFolder}/Mediterranean_Shrub.fbx",
                    $"Gate Rubble Weed {weed + 1}", gate.transform);
                plant.transform.localPosition = new Vector3(side * (3.15f + weed % 3 * 0.52f),
                    0.02f, -1.05f + weed * 0.38f);
                plant.transform.localRotation = Quaternion.Euler(0f, weed * 97f, side * 7f);
                float scale = 0.38f + (weed % 3) * 0.08f;
                plant.transform.localScale = new Vector3(scale * 1.15f, scale, scale);
                ApplyModelMaterials(plant, m, m.WindowDark);
            }
        }

        private static void CreateHouse(Vector3 position, Vector3 size, bool warmWindows,
            MaterialSet m, Transform parent)
        {
            GameObject house = new GameObject($"Stone House {position.z:0}");
            house.transform.SetParent(parent, false);
            house.transform.localPosition = position;
            house.transform.localRotation = Quaternion.Euler(0f, position.x < 0f ? -90f : 90f, 0f);

            int variant = Mathf.Abs(Mathf.RoundToInt(position.x + position.z)) % 3;
            GameObject model = Model($"{ModelFolder}/Italian_House_{(char)('A' + variant)}.fbx",
                "Authored Italian House", house.transform);
            model.transform.localScale = new Vector3(size.x / 8f, size.y / (5.7f + variant * 0.45f),
                size.z / (7.5f + variant * 0.35f));
            ApplyModelMaterials(model, m, warmWindows ? m.WindowWarm : m.WindowDark);

            BoxCollider collider = house.AddComponent<BoxCollider>();
            collider.center = new Vector3(0f, size.y * 0.5f, 0f);
            collider.size = size;
        }

        private static void AddWindowTrim(Transform house, float x, float y, float z, MaterialSet m)
        {
            Primitive(PrimitiveType.Cube, "Window Frame Left", new Vector3(x - 0.56f, y, z),
                new Vector3(0.10f, 1.48f, 0.10f), m.WoodDark, house, true, false);
            Primitive(PrimitiveType.Cube, "Window Frame Right", new Vector3(x + 0.56f, y, z),
                new Vector3(0.10f, 1.48f, 0.10f), m.WoodDark, house, true, false);
            Primitive(PrimitiveType.Cube, "Window Frame Top", new Vector3(x, y + 0.69f, z),
                new Vector3(1.22f, 0.10f, 0.10f), m.WoodDark, house, true, false);
            Primitive(PrimitiveType.Cube, "Window Frame Bottom", new Vector3(x, y - 0.69f, z),
                new Vector3(1.22f, 0.10f, 0.10f), m.WoodDark, house, true, false);
            Primitive(PrimitiveType.Cube, "Left Shutter", new Vector3(x - 0.83f, y, z + 0.015f),
                new Vector3(0.42f, 1.28f, 0.08f), m.Wood, house, true, false,
                Quaternion.Euler(0f, -14f, 0f));
            Primitive(PrimitiveType.Cube, "Right Shutter", new Vector3(x + 0.83f, y, z + 0.015f),
                new Vector3(0.42f, 1.28f, 0.08f), m.Wood, house, true, false,
                Quaternion.Euler(0f, 14f, 0f));
        }

        private static void CreateChurchAndBellTower(MaterialSet m, Transform parent)
        {
            GameObject church = new GameObject("Church of San Celeste");
            church.transform.SetParent(parent, false);
            church.transform.localPosition = new Vector3(-16f, 0f, 18f);

            GameObject model = Model($"{ModelFolder}/San_Celeste_Church.fbx",
                "Authored Church and Open Belfry", church.transform);
            ApplyModelMaterials(model, m, m.WindowDark);

            AddBoxCollider(church, new Vector3(0f, 3.75f, 0f), new Vector3(10.5f, 7.5f, 17f));
            AddBoxCollider(church, new Vector3(-7.15f, 5f, 2.8f), new Vector3(4.3f, 10f, 4.3f));
        }

        private static void CreateVillageSquare(MaterialSet m, Transform parent)
        {
            GameObject square = new GameObject("Piazza della Campana");
            square.transform.SetParent(parent, false);
            Primitive(PrimitiveType.Cube, "Square Paving", new Vector3(0f, 0.025f, 90f),
                new Vector3(28f, 0.05f, 38f), m.Cobblestone, square.transform);

            Primitive(PrimitiveType.Cylinder, "Well Base", new Vector3(-10f, 0.6f, 91f),
                new Vector3(2.2f, 0.6f, 2.2f), m.StoneDark, square.transform);
            Primitive(PrimitiveType.Cylinder, "Well Opening", new Vector3(-10f, 1.2f, 91f),
                new Vector3(1.45f, 0.08f, 1.45f), m.WindowDark, square.transform, false, false);

            CreateHouse(new Vector3(-19f, 0f, 88f), new Vector3(9f, 7f, 20f), true, m, parent);
            CreateHouse(new Vector3(19f, 0f, 91f), new Vector3(9f, 8f, 21f), false, m, parent);
            CreateHouse(new Vector3(-10f, 0f, 119f), new Vector3(12f, 7f, 9f), true, m, parent);
            CreateHouse(new Vector3(12f, 0f, 121f), new Vector3(13f, 6.5f, 9f), false, m, parent);
        }

        private static void CreateOliveTree(Vector3 position, float scale, MaterialSet m, Transform parent)
        {
            GameObject tree = new GameObject("Olive Tree");
            tree.transform.SetParent(parent, false);
            tree.transform.localPosition = position;
            tree.transform.localRotation = Quaternion.Euler(0f, Mathf.Abs(position.GetHashCode()) % 360, 0f);
            GameObject model = Model($"{ModelFolder}/Ancient_Olive_Tree.fbx", "Authored Olive Tree", tree.transform);
            model.transform.localScale = Vector3.one * scale;
            ApplyModelMaterials(model, m, m.WindowDark);
        }

        private static void CreateCypress(Vector3 position, float scale, MaterialSet m, Transform parent)
        {
            GameObject tree = new GameObject("Cypress");
            tree.transform.SetParent(parent, false);
            tree.transform.localPosition = position;
            GameObject model = Model($"{ModelFolder}/Italian_Cypress.fbx", "Authored Cypress", tree.transform);
            model.transform.localScale = Vector3.one * scale;
            ApplyModelMaterials(model, m, m.WindowDark);
        }

        private static void CreateFoliagePass(MaterialSet m, Transform parent)
        {
            GameObject foliage = new GameObject("Mediterranean Foliage and Overgrowth");
            foliage.transform.SetParent(parent, false);

            for (int i = 0; i < 48; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;
                float z = -91f + i * 4.55f;
                float x = side * (5.15f + (i % 6) * 0.47f);
                GameObject shrub = Model($"{ModelFolder}/Mediterranean_Shrub.fbx",
                    $"Wild Rosemary and Myrtle {i + 1}", foliage.transform);
                shrub.transform.localPosition = new Vector3(x, 0.02f, z);
                shrub.transform.localRotation = Quaternion.Euler(0f, i * 73f % 360f, 0f);
                float scale = 0.46f + (i % 7) * 0.085f;
                shrub.transform.localScale = new Vector3(scale * (0.82f + (i % 3) * 0.11f),
                    scale, scale);
                ApplyModelMaterials(shrub, m, m.WindowDark);
            }

            for (int cluster = 0; cluster < 14; cluster++)
            {
                float z = -14f + cluster * 9.2f;
                for (int sideIndex = 0; sideIndex < 2; sideIndex++)
                {
                    float side = sideIndex == 0 ? -1f : 1f;
                    for (int plant = 0; plant < 2; plant++)
                    {
                        GameObject shrub = Model($"{ModelFolder}/Mediterranean_Shrub.fbx",
                            $"Village Wall Overgrowth {cluster + 1}-{sideIndex + 1}-{plant + 1}",
                            foliage.transform);
                        shrub.transform.localPosition = new Vector3(
                            side * (6.55f + plant * 0.62f), 0.01f,
                            z + (plant == 0 ? -0.55f : 0.62f));
                        shrub.transform.localRotation = Quaternion.Euler(0f,
                            (cluster * 67f + sideIndex * 111f + plant * 43f) % 360f, 0f);
                        float scale = 0.68f + ((cluster + plant) % 5) * 0.09f;
                        shrub.transform.localScale = new Vector3(scale * 1.18f, scale, scale);
                        ApplyModelMaterials(shrub, m, m.WindowDark);
                    }
                }
            }

            for (int i = 0; i < 18; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;
                float z = -88f + (i / 2) * 8.1f;
                float x = side * (10.8f + (i % 4) * 2.15f);
                GameObject shrub = Model($"{ModelFolder}/Mediterranean_Shrub.fbx",
                    $"Olive Grove Underbrush {i + 1}", foliage.transform);
                shrub.transform.localPosition = new Vector3(x, 0.01f, z);
                shrub.transform.localRotation = Quaternion.Euler(0f, (i * 101f + 19f) % 360f, 0f);
                float scale = 0.62f + (i % 5) * 0.10f;
                shrub.transform.localScale = new Vector3(scale * 1.25f, scale, scale);
                ApplyModelMaterials(shrub, m, m.WindowDark);
            }

            for (int i = 0; i < 8; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;
                CreateOliveTree(new Vector3(side * (14.2f + (i % 3) * 2.8f), 0f,
                    -76f + i * 9.4f), 0.72f + (i % 4) * 0.08f, m, foliage.transform);
            }

            for (int planter = 0; planter < 18; planter++)
            {
                float side = planter % 2 == 0 ? -1f : 1f;
                float z = -18f + planter * 7.15f;
                float y = 2.25f + (planter % 3) * 0.72f;
                float streetX = side * (6.52f + (planter % 4) * 0.16f);
                Primitive(PrimitiveType.Cube, $"Balcony Window Box {planter + 1}",
                    new Vector3(streetX, y - 0.18f, z), new Vector3(0.38f, 0.30f, 1.05f),
                    m.WoodDark, foliage.transform, true, false,
                    Quaternion.Euler(0f, side < 0f ? 2f : -2f, 0f));
                GameObject plant = Model($"{ModelFolder}/Mediterranean_Shrub.fbx",
                    $"Trailing Balcony Rosemary {planter + 1}", foliage.transform);
                plant.transform.localPosition = new Vector3(streetX - side * 0.10f, y, z);
                plant.transform.localRotation = Quaternion.Euler(0f, planter * 79f % 360f,
                    side * (8f + planter % 4 * 3f));
                float scale = 0.28f + (planter % 5) * 0.035f;
                plant.transform.localScale = new Vector3(scale * 1.25f, scale * 0.85f, scale);
                ApplyModelMaterials(plant, m, m.WindowDark);
            }

            for (int pot = 0; pot < 12; pot++)
            {
                float side = pot % 2 == 0 ? -1f : 1f;
                float z = -12f + pot * 10.4f;
                float x = side * (6.35f + (pot % 3) * 0.24f);
                Primitive(PrimitiveType.Cylinder, $"Terracotta Street Pot {pot + 1}",
                    new Vector3(x, 0.25f, z), new Vector3(0.30f, 0.25f, 0.30f),
                    m.Roof, foliage.transform, true, false);
                GameObject plant = Model($"{ModelFolder}/Mediterranean_Shrub.fbx",
                    $"Doorway Myrtle {pot + 1}", foliage.transform);
                plant.transform.localPosition = new Vector3(x, 0.48f, z);
                plant.transform.localRotation = Quaternion.Euler(0f, pot * 113f % 360f, 0f);
                float scale = 0.34f + (pot % 4) * 0.045f;
                plant.transform.localScale = Vector3.one * scale;
                ApplyModelMaterials(plant, m, m.WindowDark);
            }

            // Larger wall-clinging growth and mature trees keep the piazza from turning into
            // a bare vehicle arena once the camera rises behind the Sherman.
            for (int ivy = 0; ivy < 16; ivy++)
            {
                float side = ivy % 2 == 0 ? -1f : 1f;
                float z = 4f + ivy * 6.35f;
                GameObject plant = Model($"{ModelFolder}/Mediterranean_Shrub.fbx",
                    $"Climbing Fig and Ivy {ivy + 1}", foliage.transform);
                plant.transform.localPosition = new Vector3(side * (6.60f + (ivy % 3) * 0.08f),
                    0.20f + (ivy % 2) * 0.16f, z);
                plant.transform.localRotation = Quaternion.Euler(0f,
                    side < 0f ? 82f + ivy % 4 * 3f : 278f - ivy % 4 * 3f,
                    side * (7f + ivy % 3 * 4f));
                float scale = 0.84f + (ivy % 5) * 0.105f;
                plant.transform.localScale = new Vector3(scale * 0.70f, scale * 1.45f, scale);
                ApplyModelMaterials(plant, m, m.WindowDark);
            }

            Vector3[] piazzaTrees =
            {
                new Vector3(-12.7f, 0f, 72f), new Vector3(13.4f, 0f, 76f),
                new Vector3(-13.6f, 0f, 99f), new Vector3(13.1f, 0f, 104f)
            };
            for (int tree = 0; tree < piazzaTrees.Length; tree++)
            {
                CreateOliveTree(piazzaTrees[tree], 0.78f + tree % 2 * 0.10f,
                    m, foliage.transform);
            }

            for (int skylineTree = 0; skylineTree < 6; skylineTree++)
            {
                float side = skylineTree % 2 == 0 ? -1f : 1f;
                CreateCypress(new Vector3(side * (7.8f + skylineTree * 1.65f), 0f,
                    125f + skylineTree % 3 * 2.4f), 0.92f + skylineTree % 2 * 0.10f,
                    m, foliage.transform);
            }

            foliage.AddComponent<FoliageWindField>();
        }

        private static void CreateStreetDressing(MaterialSet m, Transform parent)
        {
            Vector3[] cratePositions =
            {
                new Vector3(-7.2f, 0.42f, 4f), new Vector3(7.6f, 0.42f, 33f),
                new Vector3(-8.0f, 0.42f, 67f), new Vector3(10.5f, 0.42f, 104f)
            };
            for (int i = 0; i < cratePositions.Length; i++)
            {
                Primitive(PrimitiveType.Cube, $"Supply Crate {i + 1}", cratePositions[i],
                    new Vector3(1.05f, 0.84f, 0.92f), m.Wood, parent, true, true,
                    Quaternion.Euler(0f, 17f + i * 19f, 0f));
                Primitive(PrimitiveType.Cube, $"Crate Strap {i + 1}", cratePositions[i] + new Vector3(0f, 0.02f, 0f),
                    new Vector3(0.08f, 0.88f, 0.96f), m.DarkMetal, parent, true, false,
                    Quaternion.Euler(0f, 17f + i * 19f, 0f));
            }

            for (int i = 0; i < 5; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;
                Primitive(PrimitiveType.Cylinder, $"Fuel Drum {i + 1}",
                    new Vector3(side * (7.4f + i * 0.55f), 0.58f, 19f + i * 18f),
                    new Vector3(0.42f, 0.58f, 0.42f), m.MilitaryGreen, parent, true, true,
                    Quaternion.Euler(0f, i * 24f, 0f));
            }

            for (int i = 0; i < 24; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;
                float z = -22f + i * 6.1f;
                float x = side * (5.0f + (i % 4) * 0.72f);
                Primitive(PrimitiveType.Cube, $"Rubble Stone {i + 1}", new Vector3(x, 0.14f, z),
                    new Vector3(0.32f + (i % 3) * 0.12f, 0.24f, 0.38f + (i % 2) * 0.16f),
                    i % 3 == 0 ? m.Roof : m.StoneDark, parent, true, true,
                    Quaternion.Euler(i * 11f, i * 29f, i * 7f));
            }
        }

        private static void CreateHeroDetailing(MaterialSet m, Transform parent)
        {
            GameObject detail = new GameObject("Cinematic Street Detail");
            detail.transform.SetParent(parent, false);

            for (int i = 0; i < 18; i++)
            {
                float z = -22f + i * 8.1f;
                for (int side = -1; side <= 1; side += 2)
                {
                    Primitive(PrimitiveType.Cube, $"Stone Curb {side} {i}",
                        new Vector3(side * 4.48f, 0.14f, z), new Vector3(0.34f, 0.28f, 7.65f),
                        m.StoneDark, detail.transform, true, true);
                }
            }

            for (int i = 0; i < 22; i++)
            {
                float x = -2.8f + (i * 1.73f) % 5.6f;
                float z = -18f + i * 6.25f;
                CreateIrregularPuddle($"Rain Puddle {i + 1}", new Vector3(x, 0.064f, z),
                    0.70f + (i % 4) * 0.22f, 1.15f + (i % 3) * 0.34f, i * 31f,
                    m.Puddle, detail.transform, i);
            }

            float[] wirePositions = { -9f, 11f, 31f, 51f, 72f, 91f, 111f };
            for (int i = 0; i < wirePositions.Length; i++)
            {
                GameObject wireObject = new GameObject($"Sagging Utility Wire {i + 1}");
                wireObject.transform.SetParent(detail.transform, false);
                LineRenderer wire = wireObject.AddComponent<LineRenderer>();
                wire.useWorldSpace = false;
                wire.positionCount = 5;
                wire.startWidth = 0.022f;
                wire.endWidth = 0.018f;
                wire.sharedMaterial = m.DarkMetal;
                float z = wirePositions[i];
                float height = 5.1f + (i % 3) * 0.45f;
                wire.SetPositions(new[]
                {
                    new Vector3(-10f, height, z), new Vector3(-5f, height - 0.28f, z + 0.12f),
                    new Vector3(0f, height - 0.48f, z + 0.18f),
                    new Vector3(5f, height - 0.28f, z + 0.12f), new Vector3(10f, height, z)
                });
            }

            CreateSandbagBarricade(new Vector3(-5.4f, 0f, 72f), 12f, m, detail.transform);
            CreateSandbagBarricade(new Vector3(6.3f, 0f, 95f), -18f, m, detail.transform);

            GameObject cart = new GameObject("Abandoned Hand Cart");
            cart.transform.SetParent(detail.transform, false);
            cart.transform.localPosition = new Vector3(6.8f, 0f, 63f);
            cart.transform.localRotation = Quaternion.Euler(0f, -28f, 0f);
            Primitive(PrimitiveType.Cube, "Cart Bed", new Vector3(0f, 0.72f, 0f),
                new Vector3(1.65f, 0.18f, 2.45f), m.Wood, cart.transform, true, true);
            Primitive(PrimitiveType.Cube, "Broken Cart Side", new Vector3(-0.78f, 1.12f, 0f),
                new Vector3(0.12f, 0.72f, 2.30f), m.WoodDark, cart.transform, true, false,
                Quaternion.Euler(0f, 0f, -7f));
            for (int side = -1; side <= 1; side += 2)
            {
                Primitive(PrimitiveType.Cylinder, $"Cart Wheel {side}", new Vector3(side * 0.92f, 0.62f, 0f),
                    new Vector3(0.72f, 0.10f, 0.72f), m.WoodDark, cart.transform, true, false,
                    Quaternion.Euler(0f, 0f, 90f));
            }
            Primitive(PrimitiveType.Cube, "Cart Tow Bar", new Vector3(0f, 0.56f, 2.10f),
                new Vector3(0.14f, 0.14f, 2.65f), m.WoodDark, cart.transform, true, false,
                Quaternion.Euler(-5f, 0f, 0f));

            CreateAmbientSmoke(new Vector3(-7f, 0f, 52f), 5f, m, detail.transform);
            CreateAmbientSmoke(new Vector3(8f, 0f, 86f), 7f, m, detail.transform);
            CreateAmbientSmoke(new Vector3(-5f, 0f, 116f), 8f, m, detail.transform);
        }

        private static void CreateTankEncounterSetPiece(MaterialSet m, Transform parent)
        {
            GameObject encounter = new GameObject("Tank Encounter — Hero Set Dressing");
            encounter.transform.SetParent(parent, false);

            for (int crater = 0; crater < 4; crater++)
            {
                float side = crater % 2 == 0 ? -1f : 1f;
                Primitive(PrimitiveType.Cylinder, $"Shell Crater {crater + 1}",
                    new Vector3(side * (3.15f + crater * 0.28f), 0.065f, 66f + crater * 6.8f),
                    new Vector3(1.15f + crater * 0.12f, 0.025f, 0.82f + crater * 0.08f),
                    m.StoneDark, encounter.transform, true, false,
                    Quaternion.Euler(0f, crater * 27f, 0f));
            }

            for (int i = 0; i < 70; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;
                float z = 58f + (i * 2.37f) % 34f;
                float x = side * (4.85f + (i % 7) * 0.42f);
                Vector3 size = new Vector3(0.18f + (i % 5) * 0.075f,
                    0.12f + (i % 3) * 0.07f, 0.22f + (i % 4) * 0.09f);
                Primitive(PrimitiveType.Cube, $"Battle Rubble {i + 1}",
                    new Vector3(x, size.y * 0.5f, z), size,
                    i % 4 == 0 ? m.Roof : m.StoneDark, encounter.transform, true, false,
                    Quaternion.Euler(i * 17f, i * 31f, i * 11f));
            }

            for (int i = 0; i < 8; i++)
            {
                Primitive(PrimitiveType.Cube, $"Splintered Roof Beam {i + 1}",
                    new Vector3((i % 2 == 0 ? -1f : 1f) * (5.1f + i * 0.17f),
                        0.18f + (i % 3) * 0.09f, 60f + i * 4.2f),
                    new Vector3(0.14f, 0.13f, 1.7f + (i % 3) * 0.35f), m.WoodDark,
                    encounter.transform, true, false,
                    Quaternion.Euler(i * 5f, 18f + i * 23f, 78f + i * 7f));
            }

            CreateCzechHedgehog(new Vector3(-6.2f, 0.82f, 77f), 18f, m, encounter.transform);
            CreateCzechHedgehog(new Vector3(6.5f, 0.82f, 80f), -23f, m, encounter.transform);
            CreateAmbientSmoke(new Vector3(-6.8f, 0f, 78f), 4.5f, m, encounter.transform);
        }

        private static void CreateCzechHedgehog(Vector3 position, float yaw, MaterialSet m, Transform parent)
        {
            GameObject obstacle = new GameObject("Czech Hedgehog");
            obstacle.transform.SetParent(parent, false);
            obstacle.transform.localPosition = position;
            obstacle.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            Primitive(PrimitiveType.Cube, "Steel Beam A", Vector3.zero, new Vector3(0.20f, 0.20f, 2.25f),
                m.DarkMetal, obstacle.transform, true, false, Quaternion.Euler(0f, 0f, 45f));
            Primitive(PrimitiveType.Cube, "Steel Beam B", Vector3.zero, new Vector3(0.20f, 0.20f, 2.25f),
                m.DarkMetal, obstacle.transform, true, false, Quaternion.Euler(45f, 90f, 0f));
            Primitive(PrimitiveType.Cube, "Steel Beam C", Vector3.zero, new Vector3(0.20f, 0.20f, 2.25f),
                m.DarkMetal, obstacle.transform, true, false, Quaternion.Euler(-45f, 0f, 90f));
        }

        private static void CreateSandbagBarricade(Vector3 position, float rotation, MaterialSet m,
            Transform parent)
        {
            GameObject wall = new GameObject("Layered Sandbag Barricade");
            wall.transform.SetParent(parent, false);
            wall.transform.localPosition = position;
            wall.transform.localRotation = Quaternion.Euler(0f, rotation, 0f);
            GameObject model = Model($"{ModelFolder}/Layered_Sandbag_Barricade.fbx",
                "Authored Sandbag Wall", wall.transform);
            ApplyModelMaterials(model, m, m.WindowDark);
            BoxCollider collider = wall.AddComponent<BoxCollider>();
            collider.center = new Vector3(0f, 0.45f, 0f);
            collider.size = new Vector3(4.4f, 0.95f, 0.75f);
        }

        private static void CreateAmbientSmoke(Vector3 position, float radius, MaterialSet m, Transform parent)
        {
            ParticleSystem smoke = CreateTankParticles(parent, "Layered Battle Smoke", position, false,
                m.SmokeParticle);
            ParticleSystem.MainModule main = smoke.main;
            main.playOnAwake = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(7f, 12f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.18f, 0.55f);
            main.startSize = new ParticleSystem.MinMaxCurve(radius * 0.55f, radius);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.10f, 0.11f, 0.12f, 0.28f),
                new Color(0.25f, 0.25f, 0.24f, 0.16f));
            ParticleSystem.EmissionModule emission = smoke.emission;
            emission.rateOverTime = 1.15f;
            ParticleSystem.ShapeModule shape = smoke.shape;
            shape.radius = radius * 0.46f;
            shape.angle = 12f;
        }

        private static void CreateWarmLamp(Vector3 position, MaterialSet m, Transform parent)
        {
            GameObject lamp = new GameObject("Warm Village Lamp");
            lamp.transform.SetParent(parent, false);
            lamp.transform.localPosition = position;
            Primitive(PrimitiveType.Cube, "Bracket", Vector3.zero, new Vector3(0.15f, 0.15f, 0.7f),
                m.DarkMetal, lamp.transform, true, false);
            float streetSide = -Mathf.Sign(position.x);
            Vector3 lanternPosition = new Vector3(streetSide * 0.30f, 0f, -0.20f);
            Primitive(PrimitiveType.Sphere, "Warm Lamp Glass", lanternPosition,
                new Vector3(0.23f, 0.23f, 0.27f), m.WindowWarm, lamp.transform, true, false);
            Primitive(PrimitiveType.Cylinder, "Lamp Shade", lanternPosition + Vector3.up * 0.18f,
                new Vector3(0.34f, 0.055f, 0.34f), m.DarkMetal, lamp.transform, true, false);
            Light light = lamp.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = 11f;
            light.intensity = 3.8f;
            light.color = new Color(1f, 0.58f, 0.24f);
            light.shadows = LightShadows.None;
        }

        private sealed class PlayerBuild
        {
            public GameObject Root;
            public Rifle Weapon;
            public PlayerVitals Vitals;
            public FpsPlayerController Movement;
            public PrototypeHud Hud;
            public Camera Camera;
            public Transform WeaponRig;
        }

        private static PlayerBuild CreateMissionPlayer(MaterialSet m)
        {
            GameObject player = new GameObject("Havildar Arjun Rao — Player");
            player.transform.position = new Vector3(0f, 1f, -22f);

            CharacterController characterController = player.AddComponent<CharacterController>();
            characterController.height = 1.85f;
            characterController.radius = 0.34f;
            characterController.center = Vector3.zero;
            characterController.stepOffset = 0.3f;

            GameObject cameraObject = new GameObject("Player Camera");
            cameraObject.tag = "MainCamera";
            cameraObject.transform.SetParent(player.transform, false);
            cameraObject.transform.localPosition = new Vector3(0f, 0.68f, 0f);
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.fieldOfView = 64f;
            camera.nearClipPlane = 0.025f;
            camera.farClipPlane = 420f;
            UniversalAdditionalCameraData cameraData = cameraObject.AddComponent<UniversalAdditionalCameraData>();
            cameraData.renderPostProcessing = true;
            cameraData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            cameraData.antialiasingQuality = AntialiasingQuality.High;
            cameraObject.AddComponent<AudioListener>();

            FpsPlayerController controller = player.AddComponent<FpsPlayerController>();
            controller.Configure(cameraObject.transform);
            PlayerVitals vitals = player.AddComponent<PlayerVitals>();

            GameObject weaponRoot = new GameObject("Weapon Rig");
            weaponRoot.transform.SetParent(cameraObject.transform, false);
            weaponRoot.transform.localPosition = new Vector3(0.25f, -0.31f, 0.58f);

            GameObject rifleVisual = new GameObject("Lee-Enfield No.4 Visual");
            rifleVisual.transform.SetParent(weaponRoot.transform, false);
            GameObject rifleModel = Model($"{ModelFolder}/Lee_Enfield_No4.fbx", "Authored Lee-Enfield No.4",
                rifleVisual.transform);
            rifleModel.transform.localScale = Vector3.one * 0.68f;
            rifleModel.transform.localPosition = new Vector3(0f, -0.04f, -0.22f);
            rifleModel.transform.localRotation *= Quaternion.Euler(3f, -8f, -3f);
            ApplyModelMaterials(rifleModel, m, m.WindowDark);

            GameObject piatVisual = new GameObject("PIAT Visual");
            piatVisual.transform.SetParent(weaponRoot.transform, false);
            piatVisual.transform.localPosition = new Vector3(0.02f, -0.055f, -0.01f);
            GameObject piatModel = Model($"{ModelFolder}/PIAT_MkI.fbx", "Authored PIAT Mk I",
                piatVisual.transform);
            piatModel.transform.localScale = Vector3.one * 0.58f;
            piatModel.transform.localRotation *= Quaternion.Euler(2f, -5f, -2f);
            ApplyModelMaterials(piatModel, m, m.WindowDark);
            piatVisual.SetActive(false);

            GameObject muzzle = new GameObject("Weapon Muzzle");
            muzzle.transform.SetParent(weaponRoot.transform, false);
            muzzle.transform.localPosition = new Vector3(0f, 0.02f, 1.18f);
            Light flash = muzzle.AddComponent<Light>();
            flash.type = LightType.Point;
            flash.range = 4f;
            flash.intensity = 4.5f;
            flash.color = new Color(1f, 0.53f, 0.12f);
            flash.enabled = false;
            ParticleSystem muzzleBlast = CreateInfantryMuzzleBlast(muzzle.transform, m.FireParticle);

            LineRenderer trail = weaponRoot.AddComponent<LineRenderer>();
            trail.useWorldSpace = true;
            trail.startWidth = 0.006f;
            trail.endWidth = 0.0015f;
            trail.material = m.Tracer;
            trail.positionCount = 0;

            Rifle rifle = weaponRoot.AddComponent<Rifle>();
            rifle.Configure(camera, muzzle.transform, flash, muzzleBlast, trail);
            rifle.ConfigureWeaponModels(rifleVisual, piatVisual);
            WeaponPresentation weaponPresentation = weaponRoot.AddComponent<WeaponPresentation>();
            weaponPresentation.Configure(rifleVisual.transform, piatVisual.transform);

            PrototypeHud hud = player.AddComponent<PrototypeHud>();
            hud.Configure(rifle, vitals, false);

            return new PlayerBuild
            {
                Root = player,
                Weapon = rifle,
                Vitals = vitals,
                Movement = controller,
                Hud = hud,
                Camera = camera,
                WeaponRig = weaponRoot.transform
            };
        }

        private static void CreateLucia(Transform player, MaterialSet m)
        {
            GameObject lucia = CreateSoldierVisual("Lucia Bianchi", new Vector3(3.2f, 1f, -10f),
                m.PartisanCoat, m.Wood, m.DarkMetal, null, m);
            lucia.transform.rotation = Quaternion.Euler(0f, 18f, 0f);
            LuciaGuide guide = lucia.AddComponent<LuciaGuide>();
            guide.Configure(player);
        }

        private static GameObject CreateFieldRadio(MaterialSet m)
        {
            GameObject radioPost = new GameObject("Artillery Field Radio");
            radioPost.transform.position = new Vector3(-5.2f, 0f, 17f);
            Primitive(PrimitiveType.Cube, "Radio Table", new Vector3(0f, 0.8f, 0f),
                new Vector3(2.3f, 0.16f, 1.25f), m.WoodDark, radioPost.transform, true);
            Primitive(PrimitiveType.Cube, "Radio Set", new Vector3(0f, 1.25f, 0f),
                new Vector3(1.25f, 0.75f, 0.65f), m.DarkMetal, radioPost.transform, true);
            Primitive(PrimitiveType.Cylinder, "Tuning Dial", new Vector3(-0.3f, 1.28f, -0.35f),
                new Vector3(0.13f, 0.05f, 0.13f), m.Brass, radioPost.transform, true, false,
                Quaternion.Euler(90f, 0f, 0f));
            Primitive(PrimitiveType.Cylinder, "Antenna", new Vector3(0.45f, 2.15f, 0f),
                new Vector3(0.025f, 0.85f, 0.025f), m.DarkMetal, radioPost.transform, true, false);
            Light status = radioPost.AddComponent<Light>();
            status.type = LightType.Point;
            status.range = 4f;
            status.intensity = 1.8f;
            status.color = new Color(0.85f, 0.12f, 0.06f);
            return radioPost;
        }

        private static GameObject CreatePiatCache(MaterialSet m)
        {
            GameObject cache = new GameObject("Partisan PIAT Cache");
            cache.transform.position = new Vector3(11.5f, 0f, 42f);
            Primitive(PrimitiveType.Cube, "Crate", new Vector3(0f, 0.55f, 0f),
                new Vector3(2.1f, 1.1f, 1.4f), m.Wood, cache.transform, true);
            GameObject piatModel = Model($"{ModelFolder}/PIAT_MkI.fbx", "Authored Partisan PIAT",
                cache.transform);
            piatModel.transform.localPosition = new Vector3(0f, 1.28f, 0f);
            piatModel.transform.localRotation *= Quaternion.Euler(4f, 74f, 8f);
            piatModel.transform.localScale = Vector3.one * 0.92f;
            ApplyModelMaterials(piatModel, m, m.WindowDark);
            Light marker = cache.AddComponent<Light>();
            marker.type = LightType.Point;
            marker.range = 5f;
            marker.intensity = 1.4f;
            marker.color = new Color(0.88f, 0.62f, 0.20f);
            return cache;
        }

        private static void CreateEnemyPatrols(Transform player, PlayerVitals vitals, MaterialSet m)
        {
            Vector3[] positions =
            {
                new Vector3(-2.8f, 1f, 10f),
                new Vector3(3.2f, 1f, 25f),
                new Vector3(-4.8f, 1f, 37f),
                new Vector3(4.2f, 1f, 47f),
                new Vector3(-5.2f, 1f, 55f)
            };

            GameObject coverNetwork = new GameObject("German Tactical Cover Positions");
            for (int i = 0; i < positions.Length; i++)
            {
                float side = positions[i].x < 0f ? -1f : 1f;
                if (i % 2 == 0)
                {
                    CreateSandbagBarricade(new Vector3(side * 5.45f, 0f, positions[i].z + 1.4f),
                        90f, m, coverNetwork.transform);
                }
                else
                {
                    Vector3 coverPosition = new Vector3(side * 5.35f, 0.55f, positions[i].z + 1.2f);
                    Primitive(PrimitiveType.Cube, $"Requisitioned Cover Crate {i + 1}", coverPosition,
                        new Vector3(1.15f, 1.1f, 1.35f), m.Wood, coverNetwork.transform, true, true,
                        Quaternion.Euler(0f, 12f + i * 19f, 0f));
                    Primitive(PrimitiveType.Cube, $"Cover Crate Iron Band {i + 1}", coverPosition,
                        new Vector3(1.19f, 0.10f, 1.39f), m.DarkMetal, coverNetwork.transform, true, false,
                        Quaternion.Euler(0f, 12f + i * 19f, 0f));
                }
            }

            for (int i = 0; i < positions.Length; i++)
            {
                GameObject root = new GameObject($"German Guard {i + 1}");
                root.transform.position = positions[i];
                root.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
                CharacterController controller = root.AddComponent<CharacterController>();
                controller.height = 1.82f;
                controller.radius = 0.32f;
                controller.center = Vector3.zero;

                GameObject visual = CreateSoldierVisual("Guard Visual", Vector3.zero,
                    m.EnemyUniform, m.EnemyHelmet, m.DarkMetal, root.transform, m);
                visual.transform.localPosition = Vector3.zero;

                Transform authoredMuzzle = FindDescendant(visual.transform, "Soldier_Muzzle");
                GameObject muzzle = new GameObject("Rifle Muzzle Effects");
                muzzle.transform.SetParent(authoredMuzzle != null ? authoredMuzzle : root.transform, false);
                muzzle.transform.localPosition = authoredMuzzle != null ? Vector3.zero : new Vector3(0.22f, 0.25f, 0.85f);
                Light flash = muzzle.AddComponent<Light>();
                flash.type = LightType.Point;
                flash.range = 2.8f;
                flash.intensity = 3.0f;
                flash.color = new Color(1f, 0.48f, 0.10f);
                flash.enabled = false;
                ParticleSystem muzzleBlast = CreateInfantryMuzzleBlast(muzzle.transform, m.FireParticle);

                LineRenderer tracer = root.AddComponent<LineRenderer>();
                tracer.useWorldSpace = true;
                tracer.startWidth = 0.004f;
                tracer.endWidth = 0.001f;
                tracer.material = m.Tracer;
                tracer.positionCount = 0;

                EnemyGuard guard = root.AddComponent<EnemyGuard>();
                guard.Configure(player, vitals, muzzle.transform, flash, muzzleBlast, tracer, visual.transform);
            }
        }

        private static GameObject CreateSoldierVisual(string name, Vector3 position, Material coat,
            Material helmet, Material metal, Transform parent, MaterialSet m)
        {
            GameObject root = new GameObject(name);
            if (parent != null)
            {
                root.transform.SetParent(parent, false);
                root.transform.localPosition = position;
            }
            else
            {
                root.transform.position = position;
            }

            bool isPartisan = name.Contains("Lucia") || name.Contains("Partisan");
            string modelPath = isPartisan ? $"{ModelFolder}/Partisan_Scout.fbx" :
                $"{ModelFolder}/German_Rifleman.fbx";
            GameObject model = Model(modelPath, isPartisan ? "Authored Partisan" : "Authored German Rifleman",
                root.transform);
            model.transform.localScale = Vector3.one * 0.68f;
            model.transform.localPosition = new Vector3(0f, 0.075f, 0f);
            model.transform.localRotation = Quaternion.Euler(0f, 180f, 0f) * model.transform.localRotation;
            ApplyCharacterMaterials(model, coat, helmet, metal, m, isPartisan);
            return root;
        }

        private static TankBuild CreateSherman(MaterialSet m, PlayerBuild player)
        {
            GameObject tank = new GameObject("M4A2 Sherman III — Briar Rose");
            tank.transform.position = new Vector3(-2.3f, 0f, 55f);
            GameObject model = Model($"{ModelFolder}/M4A2_Sherman_III.fbx", "Authored M4A2 Sherman",
                tank.transform);
            model.transform.localRotation = Quaternion.Euler(0f, 180f, 0f) * model.transform.localRotation;
            ApplyModelMaterials(model, m, m.WindowDark);
            Transform turret = RequireDescendant(model.transform, "Sherman_TurretPivot");
            Transform barrel = RequireDescendant(model.transform, "Sherman_GunPivot");
            Transform authoredMuzzle = RequireDescendant(model.transform, "Sherman_Muzzle");

            GameObject muzzle = CreateTankMuzzle(barrel, authoredMuzzle.localPosition, m, out Light flash,
                out ParticleSystem cannonBlast, out LineRenderer tracer);
            ParticleSystem smoke = CreateTankParticles(tank.transform, "Sherman Engine Smoke",
                new Vector3(0f, 2.0f, -2.15f), false, m.SmokeParticle);
            ParticleSystem explosion = CreateTankParticles(tank.transform, "Sherman Explosion",
                new Vector3(0f, 1.8f, 0f), true, m.FireParticle);

            BoxCollider collider = tank.AddComponent<BoxCollider>();
            collider.center = new Vector3(0f, 1.25f, 0f);
            collider.size = new Vector3(2.75f, 2.5f, 5.9f);
            TankActor actor = tank.AddComponent<TankActor>();
            actor.Configure(turret, barrel, muzzle.transform, flash, cannonBlast, tracer, smoke, explosion,
                false);

            GameObject cameraMount = new GameObject("Open Commander Hatch Camera");
            cameraMount.transform.SetParent(tank.transform, false);
            cameraMount.transform.localPosition = new Vector3(0f, 2.75f, -6.35f);
            PlayerTankController takeover = tank.AddComponent<PlayerTankController>();
            takeover.Configure(player.Root.transform, player.Movement, player.Weapon, player.Hud,
                player.Camera, player.WeaponRig, cameraMount.transform, actor, turret, barrel,
                muzzle.transform, flash, cannonBlast, tracer, smoke);

            return new TankBuild { Actor = actor, Root = tank };
        }

        private static TankBuild CreatePanzerIV(MaterialSet m)
        {
            GameObject tank = new GameObject("Panzer IV Ausf. H");
            tank.transform.position = new Vector3(3.4f, 0f, 92f);
            tank.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            GameObject model = Model($"{ModelFolder}/Panzer_IV_Ausf_H.fbx", "Authored Panzer IV",
                tank.transform);
            model.transform.localRotation = Quaternion.Euler(0f, 180f, 0f) * model.transform.localRotation;
            ApplyModelMaterials(model, m, m.WindowDark);
            Transform turret = RequireDescendant(model.transform, "Panzer_TurretPivot");
            Transform barrel = RequireDescendant(model.transform, "Panzer_GunPivot");
            Transform authoredMuzzle = RequireDescendant(model.transform, "Panzer_Muzzle");

            GameObject muzzle = CreateTankMuzzle(barrel, authoredMuzzle.localPosition, m,
                out Light flash, out ParticleSystem cannonBlast, out LineRenderer tracer);
            ParticleSystem smoke = CreateTankParticles(tank.transform, "Panzer Engine Smoke",
                new Vector3(0f, 1.95f, -2.15f), false, m.SmokeParticle);
            ParticleSystem explosion = CreateTankParticles(tank.transform, "Panzer Destruction",
                new Vector3(0f, 1.75f, 0f), true, m.FireParticle);

            BoxCollider collider = tank.AddComponent<BoxCollider>();
            collider.center = new Vector3(0f, 1.25f, 0f);
            collider.size = new Vector3(3.0f, 2.5f, 6.0f);
            TankActor actor = tank.AddComponent<TankActor>();
            actor.Configure(turret, barrel, muzzle.transform, flash, cannonBlast, tracer, smoke, explosion,
                true);

            GameObject rearZone = new GameObject("Rear Engine Plate — PIAT Weak Point");
            rearZone.transform.SetParent(tank.transform, false);
            rearZone.transform.localPosition = new Vector3(0f, 1.35f, -3.16f);
            BoxCollider rearCollider = rearZone.AddComponent<BoxCollider>();
            rearCollider.size = new Vector3(2.65f, 1.6f, 0.22f);
            rearZone.AddComponent<TankDamageZone>();

            return new TankBuild { Actor = actor, Root = tank, RearArmorZone = rearZone };
        }

        private static void AddShermanDetails(Transform tank, Transform turret, MaterialSet m)
        {
            for (int sideIndex = 0; sideIndex < 2; sideIndex++)
            {
                float side = sideIndex == 0 ? -1f : 1f;
                Primitive(PrimitiveType.Cube, $"{(side < 0 ? "Left" : "Right")} Track Fender",
                    new Vector3(side * 1.43f, 1.10f, 0f), new Vector3(0.42f, 0.09f, 5.65f),
                    m.AlliedArmorDark, tank, true, false);

                Primitive(PrimitiveType.Cylinder, $"{(side < 0 ? "Left" : "Right")} Drive Sprocket",
                    new Vector3(side * 1.68f, 0.59f, 2.34f), new Vector3(0.52f, 0.14f, 0.52f),
                    m.DarkMetal, tank, true, false, Quaternion.Euler(0f, 0f, 90f));
                Primitive(PrimitiveType.Cylinder, $"{(side < 0 ? "Left" : "Right")} Rear Idler",
                    new Vector3(side * 1.68f, 0.59f, -2.34f), new Vector3(0.48f, 0.14f, 0.48f),
                    m.Wheel, tank, true, false, Quaternion.Euler(0f, 0f, 90f));

                for (int bogie = 0; bogie < 3; bogie++)
                {
                    Primitive(PrimitiveType.Cube, $"{(side < 0 ? "L" : "R")} VVSS Bogie {bogie + 1}",
                        new Vector3(side * 1.61f, 0.80f, -1.52f + bogie * 1.52f),
                        new Vector3(0.26f, 0.50f, 0.82f), m.AlliedArmorDark, tank, true, false);
                    Primitive(PrimitiveType.Cylinder, $"{(side < 0 ? "L" : "R")} Return Roller {bogie + 1}",
                        new Vector3(side * 1.70f, 1.08f, -1.52f + bogie * 1.52f),
                        new Vector3(0.18f, 0.10f, 0.18f), m.Wheel, tank, true, false,
                        Quaternion.Euler(0f, 0f, 90f));
                }
            }

            for (int side = -1; side <= 1; side += 2)
            {
                Primitive(PrimitiveType.Cube, side < 0 ? "Driver Hood" : "Co-driver Hood",
                    new Vector3(side * 0.58f, 1.78f, 1.18f), new Vector3(0.50f, 0.27f, 0.68f),
                    m.AlliedArmor, tank, true, false, Quaternion.Euler(-9f, 0f, 0f));
                Primitive(PrimitiveType.Cube, side < 0 ? "Driver Periscope" : "Co-driver Periscope",
                    new Vector3(side * 0.58f, 1.98f, 1.34f), new Vector3(0.18f, 0.16f, 0.18f),
                    m.WindowDark, tank, true, false);
                Primitive(PrimitiveType.Sphere, side < 0 ? "Left Headlamp" : "Right Headlamp",
                    new Vector3(side * 0.85f, 1.50f, 2.78f), new Vector3(0.18f, 0.18f, 0.13f),
                    m.Brass, tank, true, false);
                Primitive(PrimitiveType.Cylinder, side < 0 ? "Left Exhaust" : "Right Exhaust",
                    new Vector3(side * 0.72f, 0.92f, -2.98f), new Vector3(0.13f, 0.30f, 0.13f),
                    m.DarkMetal, tank, true, false, Quaternion.Euler(90f, 0f, 0f));
            }

            Primitive(PrimitiveType.Sphere, "Bow Machine-gun Ball", new Vector3(-0.76f, 1.30f, 2.78f),
                new Vector3(0.27f, 0.27f, 0.17f), m.AlliedArmorDark, tank, true, false);
            Primitive(PrimitiveType.Cylinder, "Bow Machine Gun", new Vector3(-0.76f, 1.30f, 3.05f),
                new Vector3(0.035f, 0.25f, 0.035f), m.GunMetal, tank, true, false,
                Quaternion.Euler(90f, 0f, 0f));
            Primitive(PrimitiveType.Cube, "Engine Deck Left Grille", new Vector3(-0.55f, 1.82f, -1.45f),
                new Vector3(0.78f, 0.06f, 1.05f), m.DarkMetal, tank, true, false);
            Primitive(PrimitiveType.Cube, "Engine Deck Right Grille", new Vector3(0.55f, 1.82f, -1.45f),
                new Vector3(0.78f, 0.06f, 1.05f), m.DarkMetal, tank, true, false);

            Primitive(PrimitiveType.Sphere, "75mm Gun Mantlet", new Vector3(0f, 0.05f, 1.50f),
                new Vector3(0.92f, 0.44f, 0.32f), m.AlliedArmorDark, turret, true, false);
            Primitive(PrimitiveType.Cylinder, "Loader Hatch", new Vector3(-0.38f, 0.63f, -0.08f),
                new Vector3(0.36f, 0.05f, 0.36f), m.AlliedArmorDark, turret, true, false);
            Primitive(PrimitiveType.Cube, "Turret Radio Bustle", new Vector3(0f, 0.04f, -1.35f),
                new Vector3(1.12f, 0.55f, 0.48f), m.AlliedArmor, turret, true, false);
            Primitive(PrimitiveType.Cylinder, "Wireless Antenna", new Vector3(0.62f, 1.18f, -0.58f),
                new Vector3(0.018f, 0.88f, 0.018f), m.DarkMetal, turret, true, false);
        }

        private static void AddPanzerDetails(Transform tank, Transform turret, MaterialSet m)
        {
            for (int sideIndex = 0; sideIndex < 2; sideIndex++)
            {
                float side = sideIndex == 0 ? -1f : 1f;
                string sideName = side < 0 ? "Left" : "Right";
                Primitive(PrimitiveType.Cube, $"{sideName} Track Fender", new Vector3(side * 1.50f, 1.10f, 0f),
                    new Vector3(0.42f, 0.08f, 5.78f), m.EnemyArmorDark, tank, true, false);
                Primitive(PrimitiveType.Cylinder, $"{sideName} Drive Sprocket",
                    new Vector3(side * 1.72f, 0.57f, 2.36f), new Vector3(0.50f, 0.13f, 0.50f),
                    m.DarkMetal, tank, true, false, Quaternion.Euler(0f, 0f, 90f));
                Primitive(PrimitiveType.Cylinder, $"{sideName} Rear Idler",
                    new Vector3(side * 1.72f, 0.57f, -2.36f), new Vector3(0.46f, 0.13f, 0.46f),
                    m.Wheel, tank, true, false, Quaternion.Euler(0f, 0f, 90f));

                for (int roller = 0; roller < 4; roller++)
                {
                    Primitive(PrimitiveType.Cylinder, $"{sideName} Return Roller {roller + 1}",
                        new Vector3(side * 1.72f, 1.06f, -1.75f + roller * 1.18f),
                        new Vector3(0.16f, 0.10f, 0.16f), m.Wheel, tank, true, false,
                        Quaternion.Euler(0f, 0f, 90f));
                    Primitive(PrimitiveType.Cube, $"{sideName} Schurzen Bracket {roller + 1}",
                        new Vector3(side * 1.58f, 1.80f, -1.75f + roller * 1.18f),
                        new Vector3(0.30f, 0.07f, 0.07f), m.DarkMetal, tank, true, false);
                }
            }

            for (int side = -1; side <= 1; side += 2)
            {
                Primitive(PrimitiveType.Cube, side < 0 ? "Driver Visor" : "Radio Operator Visor",
                    new Vector3(side * 0.62f, 1.48f, 2.66f), new Vector3(0.48f, 0.22f, 0.10f),
                    m.WindowDark, tank, true, false);
                Primitive(PrimitiveType.Sphere, side < 0 ? "Left Bosch Headlamp" : "Right Bosch Headlamp",
                    new Vector3(side * 0.98f, 1.52f, 2.82f), new Vector3(0.17f, 0.17f, 0.13f),
                    m.Brass, tank, true, false);
                Primitive(PrimitiveType.Cylinder, side < 0 ? "Left Exhaust Silencer" : "Right Exhaust Silencer",
                    new Vector3(side * 0.72f, 0.72f, -3.05f), new Vector3(0.27f, 0.55f, 0.27f),
                    m.DarkMetal, tank, true, false, Quaternion.Euler(90f, 0f, 0f));
            }

            Primitive(PrimitiveType.Sphere, "Hull MG Ball Mount", new Vector3(0.82f, 1.37f, 2.70f),
                new Vector3(0.24f, 0.24f, 0.16f), m.EnemyArmorDark, tank, true, false);
            Primitive(PrimitiveType.Cylinder, "Hull MG34", new Vector3(0.82f, 1.37f, 2.98f),
                new Vector3(0.03f, 0.25f, 0.03f), m.GunMetal, tank, true, false,
                Quaternion.Euler(90f, 0f, 0f));
            Primitive(PrimitiveType.Cube, "Spare Track Links", new Vector3(0f, 1.45f, 2.78f),
                new Vector3(0.95f, 0.34f, 0.12f), m.Track, tank, true, false);

            Primitive(PrimitiveType.Cube, "KwK 40 Mantlet", new Vector3(0f, 0f, 1.20f),
                new Vector3(1.02f, 0.50f, 0.32f), m.EnemyArmorDark, turret, true, false);
            Primitive(PrimitiveType.Cube, "Left Turret Schurzen", new Vector3(-1.18f, 0.02f, -0.05f),
                new Vector3(0.08f, 1.05f, 2.70f), m.EnemyArmorDark, turret, true, false);
            Primitive(PrimitiveType.Cube, "Right Turret Schurzen", new Vector3(1.18f, 0.02f, -0.05f),
                new Vector3(0.08f, 1.05f, 2.70f), m.EnemyArmorDark, turret, true, false);
            Primitive(PrimitiveType.Cube, "Rear Turret Schurzen", new Vector3(0f, 0.02f, -1.36f),
                new Vector3(2.42f, 1.05f, 0.08f), m.EnemyArmorDark, turret, true, false);
            Primitive(PrimitiveType.Cube, "Left Turret Side Hatch", new Vector3(-1.23f, 0.03f, 0.16f),
                new Vector3(0.08f, 0.58f, 0.62f), m.DarkMetal, turret, true, false);
            Primitive(PrimitiveType.Cube, "Right Turret Side Hatch", new Vector3(1.23f, 0.03f, 0.16f),
                new Vector3(0.08f, 0.58f, 0.62f), m.DarkMetal, turret, true, false);
            Primitive(PrimitiveType.Cylinder, "Turret Antenna", new Vector3(-0.72f, 1.12f, -0.78f),
                new Vector3(0.018f, 0.88f, 0.018f), m.DarkMetal, turret, true, false);
        }

        private static void AddTrackAssembly(Transform tank, float sideX, float wheelY, float trackLength,
            int wheelCount, float wheelRadius, MaterialSet m)
        {
            for (int sideIndex = 0; sideIndex < 2; sideIndex++)
            {
                float side = sideIndex == 0 ? -1f : 1f;
                Primitive(PrimitiveType.Cube, side < 0 ? "Left Track" : "Right Track",
                    new Vector3(side * sideX, wheelY, 0f), new Vector3(0.36f, 0.86f, trackLength),
                    m.Track, tank, true, false);

                for (int i = 0; i < wheelCount; i++)
                {
                    float z = Mathf.Lerp(-trackLength * 0.40f, trackLength * 0.40f,
                        wheelCount == 1 ? 0.5f : i / (float)(wheelCount - 1));
                    Primitive(PrimitiveType.Cylinder, $"{(side < 0 ? "L" : "R")} Road Wheel {i + 1}",
                        new Vector3(side * (sideX + 0.21f), wheelY, z),
                        new Vector3(wheelRadius, 0.12f, wheelRadius), m.Wheel, tank, true, false,
                        Quaternion.Euler(0f, 0f, 90f));
                }
            }
        }

        private static GameObject CreateTankMuzzle(Transform parent, Vector3 localPosition, MaterialSet m,
            out Light flash, out ParticleSystem blast, out LineRenderer tracer)
        {
            GameObject muzzle = new GameObject("Cannon Muzzle");
            muzzle.transform.SetParent(parent, false);
            muzzle.transform.localPosition = localPosition;
            flash = muzzle.AddComponent<Light>();
            flash.type = LightType.Point;
            flash.range = 16f;
            flash.intensity = 9f;
            flash.color = new Color(1f, 0.48f, 0.10f);
            flash.enabled = false;

            tracer = parent.gameObject.AddComponent<LineRenderer>();
            tracer.useWorldSpace = true;
            tracer.startWidth = 0.035f;
            tracer.endWidth = 0.007f;
            tracer.material = m.Tracer;
            tracer.positionCount = 0;
            blast = CreateCannonMuzzleBlast(muzzle.transform, m.FireParticle);
            return muzzle;
        }

        private static ParticleSystem CreateCannonMuzzleBlast(Transform parent, Material material)
        {
            GameObject blastObject = new GameObject("Cannon Flame and Propellant Gas");
            blastObject.transform.SetParent(parent, false);
            ParticleSystem blast = blastObject.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = blast.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 0.16f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.07f, 0.24f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(3.8f, 9.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.16f, 0.54f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(1f, 0.76f, 0.20f, 0.95f), new Color(0.35f, 0.31f, 0.27f, 0.48f));
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            ParticleSystem.EmissionModule emission = blast.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 13) });
            ParticleSystem.ShapeModule shape = blast.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 16f;
            shape.radius = 0.08f;
            shape.length = 0.34f;

            ParticleSystem.SizeOverLifetimeModule size = blast.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f,
                AnimationCurve.EaseInOut(0f, 0.35f, 1f, 1f));
            ParticleSystem.ColorOverLifetimeModule color = blast.colorOverLifetime;
            color.enabled = true;
            Gradient gradient = new Gradient();
            gradient.SetKeys(
                new[]
                {
                    new GradientColorKey(new Color(1f, 0.75f, 0.22f), 0f),
                    new GradientColorKey(new Color(0.42f, 0.38f, 0.32f), 0.42f),
                    new GradientColorKey(new Color(0.16f, 0.17f, 0.17f), 1f)
                },
                new[] { new GradientAlphaKey(0.95f, 0f), new GradientAlphaKey(0f, 1f) });
            color.color = gradient;

            ParticleSystemRenderer renderer = blastObject.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            blast.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            return blast;
        }

        private static ParticleSystem CreateInfantryMuzzleBlast(Transform parent, Material material)
        {
            GameObject blastObject = new GameObject("Brief Muzzle Gas");
            blastObject.transform.SetParent(parent, false);
            blastObject.transform.localPosition = Vector3.zero;
            blastObject.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            ParticleSystem blast = blastObject.AddComponent<ParticleSystem>();

            ParticleSystem.MainModule main = blast.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 0.08f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.035f, 0.11f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.4f, 3.8f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.025f, 0.085f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(1f, 0.86f, 0.55f, 0.92f), new Color(0.42f, 0.39f, 0.34f, 0.30f));
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            ParticleSystem.EmissionModule emission = blast.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 4) });

            ParticleSystem.ShapeModule shape = blast.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 11f;
            shape.radius = 0.008f;
            shape.length = 0.12f;

            ParticleSystem.SizeOverLifetimeModule size = blast.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0f));

            ParticleSystem.ColorOverLifetimeModule color = blast.colorOverLifetime;
            color.enabled = true;
            Gradient gasFade = new Gradient();
            gasFade.SetKeys(
                new[]
                {
                    new GradientColorKey(new Color(1f, 0.85f, 0.54f), 0f),
                    new GradientColorKey(new Color(0.46f, 0.43f, 0.39f), 0.28f),
                    new GradientColorKey(new Color(0.20f, 0.22f, 0.23f), 1f)
                },
                new[] { new GradientAlphaKey(0.88f, 0f), new GradientAlphaKey(0.26f, 0.45f),
                    new GradientAlphaKey(0f, 1f) });
            color.color = gasFade;

            ParticleSystemRenderer renderer = blastObject.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            blast.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            return blast;
        }

        private static ParticleSystem CreateTankParticles(Transform parent, string name, Vector3 localPosition,
            bool explosion, Material material)
        {
            GameObject particleObject = new GameObject(name);
            particleObject.transform.SetParent(parent, false);
            particleObject.transform.localPosition = localPosition;
            ParticleSystem particleSystem = particleObject.AddComponent<ParticleSystem>();

            ParticleSystem.MainModule main = particleSystem.main;
            main.playOnAwake = false;
            main.loop = !explosion;
            main.duration = explosion ? 1.2f : 4f;
            main.startLifetime = explosion ? new ParticleSystem.MinMaxCurve(0.45f, 1.10f) :
                new ParticleSystem.MinMaxCurve(2.8f, 5.0f);
            main.startSpeed = explosion ? new ParticleSystem.MinMaxCurve(3.5f, 7.5f) :
                new ParticleSystem.MinMaxCurve(0.35f, 1.05f);
            main.startSize = explosion ? new ParticleSystem.MinMaxCurve(0.28f, 0.95f) :
                new ParticleSystem.MinMaxCurve(0.75f, 1.55f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = explosion
                ? new ParticleSystem.MinMaxGradient(new Color(0.95f, 0.18f, 0.015f, 0.90f),
                    new Color(1f, 0.58f, 0.08f, 0.82f))
                : new ParticleSystem.MinMaxGradient(new Color(0.08f, 0.08f, 0.08f, 0.72f),
                    new Color(0.24f, 0.24f, 0.22f, 0.48f));
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = explosion ? 0.15f : -0.05f;

            ParticleSystem.EmissionModule emission = particleSystem.emission;
            if (explosion)
            {
                emission.rateOverTime = 0f;
                emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 24) });
            }
            else
            {
                emission.rateOverTime = 3.6f;
            }

            ParticleSystem.ShapeModule shape = particleSystem.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = explosion ? 38f : 18f;
            shape.radius = explosion ? 0.65f : 0.35f;

            ParticleSystem.ColorOverLifetimeModule colorOverLifetime = particleSystem.colorOverLifetime;
            colorOverLifetime.enabled = true;
            Gradient fadeGradient = new Gradient();
            fadeGradient.SetKeys(
                new[]
                {
                    new GradientColorKey(Color.white, 0f),
                    new GradientColorKey(Color.white, 1f)
                },
                new[]
                {
                    new GradientAlphaKey(0f, 0f),
                    new GradientAlphaKey(0.82f, 0.16f),
                    new GradientAlphaKey(0.50f, 0.72f),
                    new GradientAlphaKey(0f, 1f)
                });
            colorOverLifetime.color = fadeGradient;

            ParticleSystem.RotationOverLifetimeModule rotation = particleSystem.rotationOverLifetime;
            rotation.enabled = true;
            rotation.z = new ParticleSystem.MinMaxCurve(-0.24f, 0.24f);

            ParticleSystemRenderer renderer = particleObject.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.sortingFudge = 1f;
            particleSystem.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            return particleSystem;
        }

        private static void CreateBoundary(Vector3 position, Vector3 size, Transform parent)
        {
            GameObject boundary = new GameObject("Invisible Boundary");
            boundary.transform.SetParent(parent, false);
            boundary.transform.localPosition = position;
            BoxCollider collider = boundary.AddComponent<BoxCollider>();
            collider.size = size;
        }

        private sealed class MaterialSet
        {
            public Material Ground;
            public Material Road;
            public Material Cobblestone;
            public Material Puddle;
            public Material Stone;
            public Material StoneDark;
            public Material Roof;
            public Material Wood;
            public Material WoodDark;
            public Material ShutterRed;
            public Material ShutterGreen;
            public Material ShutterBlue;
            public Material DarkMetal;
            public Material GunMetal;
            public Material DarkLeather;
            public Material Brass;
            public Material MilitaryGreen;
            public Material OliveLeaves;
            public Material CypressLeaves;
            public Material OliveFoliage;
            public Material CypressFoliage;
            public Material Sandbag;
            public Material WindowWarm;
            public Material WindowDark;
            public Material PartisanCoat;
            public Material EnemyUniform;
            public Material EnemyHelmet;
            public Material AlliedArmor;
            public Material AlliedArmorDark;
            public Material EnemyArmor;
            public Material EnemyArmorDark;
            public Material Track;
            public Material Wheel;
            public Material Canvas;
            public Material Mud;
            public Material Skin;
            public Material MarkingWhite;
            public Material MarkingBlack;
            public Material Tracer;
            public Material SmokeParticle;
            public Material FireParticle;
            public Material RainParticle;
            public Material Skybox;
        }

        private static MaterialSet CreateMaterials()
        {
            return new MaterialSet
            {
                Ground = Lit("ABD_Ground", new Color(0.42f, 0.47f, 0.38f), 0.05f, 0f,
                    ApennineGroundTexturePath, new Vector2(13f, 20f), ApennineGroundNormalPath, 0.76f),
                Road = Lit("ABD_WetRoad", new Color(0.58f, 0.60f, 0.62f), 0.52f, 0f,
                    CobblestoneTexturePath, new Vector2(4f, 110f), CobblestoneNormalPath, 1.30f),
                Cobblestone = Lit("ABD_Cobblestone", new Color(0.62f, 0.63f, 0.63f), 0.32f, 0f,
                    CobblestoneTexturePath, new Vector2(12f, 16f), CobblestoneNormalPath, 1.20f),
                Puddle = Lit("ABD_RainPuddle", new Color(0.035f, 0.055f, 0.072f), 0.68f, 0.02f),
                Stone = Lit("ABD_WeatheredStone", new Color(0.76f, 0.71f, 0.61f), 0.08f, 0f,
                    StoneTexturePath, new Vector2(1.6f, 1.6f), StoneNormalPath, 0.92f),
                StoneDark = Lit("ABD_DarkStone", new Color(0.48f, 0.46f, 0.40f), 0.10f, 0f,
                    StoneTexturePath, new Vector2(2.2f, 2.2f), StoneNormalPath, 1.05f),
                Roof = Lit("ABD_RoofTile", new Color(0.27f, 0.11f, 0.065f), 0.16f),
                Wood = Lit("ABD_WeatheredWood", new Color(0.74f, 0.64f, 0.50f), 0.12f, 0f,
                    WeatheredWoodTexturePath, new Vector2(1.0f, 2.6f), WeatheredWoodNormalPath, 0.82f),
                WoodDark = Lit("ABD_WeatheredWoodDark", new Color(0.42f, 0.35f, 0.29f), 0.10f, 0f,
                    WeatheredWoodTexturePath, new Vector2(1.15f, 3.0f), WeatheredWoodNormalPath, 0.90f),
                ShutterRed = Lit("ABD_FadedRedShutters", new Color(0.88f, 0.50f, 0.43f), 0.08f, 0f,
                    WeatheredWoodTexturePath, new Vector2(1.0f, 2.8f), WeatheredWoodNormalPath, 1.12f),
                ShutterGreen = Lit("ABD_FadedGreenShutters", new Color(0.53f, 0.70f, 0.51f), 0.08f, 0f,
                    WeatheredWoodTexturePath, new Vector2(1.0f, 2.8f), WeatheredWoodNormalPath, 1.12f),
                ShutterBlue = Lit("ABD_FadedBlueShutters", new Color(0.56f, 0.66f, 0.78f), 0.08f, 0f,
                    WeatheredWoodTexturePath, new Vector2(1.0f, 2.8f), WeatheredWoodNormalPath, 1.12f),
                DarkMetal = Lit("ABD_DarkMetal", new Color(0.055f, 0.065f, 0.065f), 0.62f, 0.72f),
                GunMetal = Lit("ABD_GunMetal", new Color(0.035f, 0.04f, 0.038f), 0.78f, 0.82f),
                DarkLeather = Lit("ABD_DarkLeather", new Color(0.075f, 0.055f, 0.038f), 0.16f, 0.02f,
                    DarkLeatherTexturePath, new Vector2(4.6f, 4.6f), DarkLeatherNormalPath, 0.58f),
                Brass = Lit("ABD_Brass", new Color(0.40f, 0.28f, 0.075f), 0.66f, 0.78f),
                MilitaryGreen = Lit("ABD_MilitaryGreen", new Color(0.13f, 0.18f, 0.09f), 0.18f),
                OliveLeaves = Lit("ABD_OliveLeaves", new Color(0.13f, 0.18f, 0.11f), 0.02f),
                CypressLeaves = Lit("ABD_Cypress", new Color(0.035f, 0.085f, 0.052f), 0.02f),
                OliveFoliage = Foliage("ABD_OliveFoliage", OliveFoliageTexturePath),
                CypressFoliage = Foliage("ABD_CypressFoliage", CypressFoliageTexturePath),
                Sandbag = Lit("ABD_Sandbag", new Color(0.30f, 0.27f, 0.17f), 0.04f),
                WindowWarm = Emissive("ABD_WarmWindow", new Color(0.95f, 0.40f, 0.08f), 3.6f),
                WindowDark = Lit("ABD_DarkWindow", new Color(0.018f, 0.025f, 0.027f), 0.70f),
                PartisanCoat = Lit("ABD_PartisanCoat", new Color(0.34f, 0.26f, 0.18f), 0.055f, 0f,
                    FieldGreyWoolTexturePath, new Vector2(3.0f, 4.5f), FieldGreyWoolNormalPath, 0.66f),
                EnemyUniform = Lit("ABD_FieldGrey", new Color(0.72f, 0.75f, 0.68f), 0.035f, 0f,
                    FieldGreyWoolTexturePath, new Vector2(3.2f, 5.0f), FieldGreyWoolNormalPath, 0.72f),
                EnemyHelmet = Lit("ABD_HelmetGrey", new Color(0.23f, 0.26f, 0.22f), 0.12f, 0.08f,
                    ArmorTexturePath, new Vector2(3.4f, 3.4f), ArmorNormalPath, 0.62f),
                AlliedArmor = Lit("ABD_ShermanOlive", new Color(0.92f, 0.94f, 0.86f), 0.21f, 0.12f,
                    ShermanPaintTexturePath, new Vector2(2.45f, 2.45f), ShermanPaintNormalPath, 0.74f),
                AlliedArmorDark = Lit("ABD_ShermanOliveDark", new Color(0.70f, 0.74f, 0.64f), 0.14f, 0.16f,
                    ShermanPaintTexturePath, new Vector2(2.8f, 2.8f), ShermanPaintNormalPath, 0.88f),
                EnemyArmor = Lit("ABD_Dunkelgelb", new Color(0.72f, 0.66f, 0.49f), 0.22f, 0.14f,
                    PanzerCamoTexturePath, new Vector2(1.45f, 1.45f), PanzerNormalPath, 0.72f),
                EnemyArmorDark = Lit("ABD_DunkelgelbDark", new Color(0.57f, 0.54f, 0.47f), 0.13f, 0.12f,
                    PanzerCamoTexturePath, new Vector2(1.7f, 1.7f), PanzerNormalPath, 0.88f),
                Track = Lit("ABD_Track", new Color(0.095f, 0.10f, 0.092f), 0.25f, 0.78f,
                    ArmorTexturePath, new Vector2(5.2f, 5.2f), ArmorNormalPath, 0.48f),
                Wheel = Lit("ABD_Wheel", new Color(0.075f, 0.075f, 0.06f), 0.20f, 0.54f),
                Canvas = Lit("ABD_Canvas", new Color(0.56f, 0.48f, 0.31f), 0.035f, 0f,
                    FieldGreyWoolTexturePath, new Vector2(4.2f, 4.2f), FieldGreyWoolNormalPath, 0.84f),
                Mud = Lit("ABD_DriedRoadMud", new Color(0.32f, 0.22f, 0.13f), 0.02f, 0f,
                    StoneTexturePath, new Vector2(2.8f, 2.8f), StoneNormalPath, 0.72f),
                Skin = Lit("ABD_Skin", new Color(0.76f, 0.67f, 0.57f), 0.16f, 0f,
                    SoldierSkinTexturePath, new Vector2(2.6f, 2.6f), SoldierSkinNormalPath, 0.28f),
                MarkingWhite = Lit("ABD_MarkingWhite", new Color(0.72f, 0.70f, 0.59f), 0.08f),
                MarkingBlack = Lit("ABD_MarkingBlack", new Color(0.015f, 0.017f, 0.015f), 0.08f),
                Tracer = Unlit("ABD_Tracer", new Color(1f, 0.48f, 0.08f)),
                SmokeParticle = Particle("ABD_SmokeParticle", SmokeSpritePath),
                FireParticle = Particle("ABD_FireParticle", SmokeSpritePath),
                RainParticle = RainMaterial(),
                Skybox = SkyboxMaterial()
            };
        }

        private static GameObject Model(string path, string name, Transform parent)
        {
            GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (asset == null)
            {
                throw new FileNotFoundException($"Required authored model has not been imported: {path}");
            }

            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(asset);
            instance.name = name;
            instance.transform.SetParent(parent, false);
            instance.transform.localPosition = Vector3.zero;
            return instance;
        }

        private static void ConfigureModelImporters()
        {
            string[] guids = AssetDatabase.FindAssets("t:Model", new[] { ModelFolder });
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (AssetImporter.GetAtPath(path) is not ModelImporter importer)
                {
                    continue;
                }

                bool changed = !importer.bakeAxisConversion || importer.importAnimation ||
                    importer.materialImportMode != ModelImporterMaterialImportMode.None ||
                    importer.meshCompression != ModelImporterMeshCompression.Off;
                importer.bakeAxisConversion = true;
                importer.importAnimation = false;
                importer.importBlendShapes = false;
                importer.importCameras = false;
                importer.importLights = false;
                importer.materialImportMode = ModelImporterMaterialImportMode.None;
                importer.meshCompression = ModelImporterMeshCompression.Off;
                if (changed)
                {
                    importer.SaveAndReimport();
                }
            }
        }

        private static void ConfigureNormalTextureImporters()
        {
            string[] paths =
            {
                CobblestoneNormalPath, StoneNormalPath, ArmorNormalPath, ShermanPaintNormalPath, PanzerNormalPath,
                WeatheredWoodNormalPath, FieldGreyWoolNormalPath, DarkLeatherNormalPath,
                ApennineGroundNormalPath, SoldierSkinNormalPath
            };
            foreach (string path in paths)
            {
                if (AssetImporter.GetAtPath(path) is not TextureImporter importer)
                {
                    continue;
                }

                if (importer.textureType != TextureImporterType.NormalMap || importer.sRGBTexture)
                {
                    importer.textureType = TextureImporterType.NormalMap;
                    importer.sRGBTexture = false;
                    importer.alphaSource = TextureImporterAlphaSource.None;
                    importer.SaveAndReimport();
                }
            }
        }

        private static void ConfigureSurfaceTextureImporters()
        {
            string[] paths =
            {
                ArmorTexturePath, ShermanPaintTexturePath, PanzerCamoTexturePath, StoneTexturePath, CobblestoneTexturePath,
                WeatheredWoodTexturePath, FieldGreyWoolTexturePath, SoldierSkinTexturePath,
                DarkLeatherTexturePath, ApennineGroundTexturePath,
                CobblestoneNormalPath, StoneNormalPath, ArmorNormalPath, ShermanPaintNormalPath, PanzerNormalPath,
                WeatheredWoodNormalPath, FieldGreyWoolNormalPath, DarkLeatherNormalPath,
                ApennineGroundNormalPath, SoldierSkinNormalPath
            };
            foreach (string path in paths)
            {
                if (AssetImporter.GetAtPath(path) is not TextureImporter importer)
                {
                    continue;
                }

                bool changed = !importer.mipmapEnabled || importer.filterMode != FilterMode.Trilinear ||
                    importer.anisoLevel < 8 || importer.wrapMode != TextureWrapMode.Repeat ||
                    importer.textureCompression != TextureImporterCompression.CompressedHQ;
                if (!changed)
                {
                    continue;
                }

                importer.mipmapEnabled = true;
                importer.filterMode = FilterMode.Trilinear;
                importer.anisoLevel = 8;
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
                importer.SaveAndReimport();
            }
        }

        private static Transform RequireDescendant(Transform root, string name)
        {
            Transform match = FindDescendant(root, name);
            if (match == null)
            {
                throw new MissingReferenceException($"The authored model is missing its {name} pivot.");
            }
            return match;
        }

        private static Transform FindDescendant(Transform root, string name)
        {
            if (root.name == name || root.name.EndsWith(name))
            {
                return root;
            }

            foreach (Transform child in root)
            {
                Transform match = FindDescendant(child, name);
                if (match != null)
                {
                    return match;
                }
            }
            return null;
        }

        private static void ApplyModelMaterials(GameObject model, MaterialSet m, Material windowMaterial)
        {
            bool cypress = model.name.Contains("Cypress");
            foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>(true))
            {
                string part = renderer.gameObject.name;
                Material material = null;
                if (part.Contains("EnemyArmorDark")) material = m.EnemyArmorDark;
                else if (part.Contains("EnemyArmor")) material = m.EnemyArmor;
                else if (part.Contains("ArmorDark")) material = m.AlliedArmorDark;
                else if (part.Contains("Armor")) material = m.AlliedArmor;
                else if (part.Contains("Military")) material = m.MilitaryGreen;
                else if (part.Contains("Track")) material = m.Track;
                else if (part.Contains("Wheel")) material = m.Wheel;
                else if (part.Contains("Metal")) material = m.DarkMetal;
                else if (part.Contains("Canvas")) material = m.Canvas;
                else if (part.Contains("Mud")) material = m.Mud;
                else if (part.Contains("Sandbag")) material = m.Sandbag;
                else if (part.Contains("MarkingWhite")) material = m.MarkingWhite;
                else if (part.Contains("MarkingBlack")) material = m.MarkingBlack;
                else if (part.Contains("Road")) material = m.Road;
                else if (part.Contains("StoneDark")) material = m.StoneDark;
                else if (part.Contains("Stone")) material = m.Stone;
                else if (part.Contains("Roof")) material = m.Roof;
                else if (part.Contains("WoodPaintRed")) material = m.ShutterRed;
                else if (part.Contains("WoodPaintGreen")) material = m.ShutterGreen;
                else if (part.Contains("WoodPaintBlue")) material = m.ShutterBlue;
                else if (part.Contains("WoodDark")) material = m.WoodDark;
                else if (part.Contains("Wood")) material = m.Wood;
                else if (part.Contains("Glass")) material = windowMaterial;
                else if (part.Contains("Foliage")) material = cypress ? m.CypressFoliage : m.OliveFoliage;
                else if (part.Contains("Uniform")) material = m.EnemyUniform;
                else if (part.Contains("Partisan")) material = m.PartisanCoat;
                else if (part.Contains("Skin")) material = m.Skin;
                else if (part.Contains("Black")) material = m.MarkingBlack;

                if (material != null)
                {
                    Material[] slots = renderer.sharedMaterials;
                    for (int i = 0; i < slots.Length; i++)
                    {
                        slots[i] = material;
                    }
                    renderer.sharedMaterials = slots;
                }
            }
        }

        private static void ApplyCharacterMaterials(GameObject model, Material coat, Material helmet,
            Material metal, MaterialSet m, bool isPartisan)
        {
            foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>(true))
            {
                string part = renderer.gameObject.name;
                Material material = null;
                if (part.Contains("Helmet")) material = helmet;
                else if (part.Contains("Uniform") || part.Contains("Partisan")) material = coat;
                else if (part.Contains("Skin")) material = m.Skin;
                else if (part.Contains("Wood")) material = m.Wood;
                else if (part.Contains("Metal")) material = metal;
                else if (part.Contains("Canvas")) material = m.Canvas;
                else if (part.Contains("Boot") || part.Contains("LeatherGlove")) material = m.DarkLeather;
                else if (part.Contains("MarkingWhite")) material = m.MarkingWhite;
                else if (part.Contains("Black")) material = m.MarkingBlack;

                if (material != null)
                {
                    Material[] slots = renderer.sharedMaterials;
                    for (int i = 0; i < slots.Length; i++) slots[i] = material;
                    renderer.sharedMaterials = slots;
                }
            }
        }

        private static void AddBoxCollider(GameObject parent, Vector3 center, Vector3 size)
        {
            GameObject colliderObject = new GameObject("Architectural Collision");
            colliderObject.transform.SetParent(parent.transform, false);
            BoxCollider collider = colliderObject.AddComponent<BoxCollider>();
            collider.center = center;
            collider.size = size;
        }

        private static void CreateIrregularPuddle(string name, Vector3 position, float width, float length,
            float rotation, Material material, Transform parent, int variation)
        {
            GameObject puddle = new GameObject(name);
            puddle.transform.SetParent(parent, false);
            puddle.transform.localPosition = position;
            puddle.transform.localRotation = Quaternion.Euler(0f, rotation, 0f);

            float wobble = 0.88f + (variation % 5) * 0.025f;
            Vector3[] vertices =
            {
                Vector3.zero,
                new Vector3(-width, 0f, -length * 0.18f),
                new Vector3(-width * 0.62f, 0f, -length * 0.82f),
                new Vector3(width * 0.08f, 0f, -length),
                new Vector3(width * 0.82f, 0f, -length * 0.58f),
                new Vector3(width, 0f, length * 0.12f),
                new Vector3(width * 0.48f, 0f, length * wobble),
                new Vector3(-width * 0.18f, 0f, length),
                new Vector3(-width * 0.92f, 0f, length * 0.48f)
            };
            int[] triangles =
            {
                0, 2, 1, 0, 3, 2, 0, 4, 3, 0, 5, 4,
                0, 6, 5, 0, 7, 6, 0, 8, 7, 0, 1, 8
            };
            Vector2[] uv = new Vector2[vertices.Length];
            for (int i = 0; i < vertices.Length; i++)
            {
                uv[i] = new Vector2(vertices[i].x / (width * 2f) + 0.5f,
                    vertices[i].z / (length * 2f) + 0.5f);
            }

            Mesh mesh = new Mesh { name = name + " Mesh" };
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.uv = uv;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            puddle.AddComponent<MeshFilter>().sharedMesh = mesh;
            puddle.AddComponent<MeshRenderer>().sharedMaterial = material;
        }

        private static void CreateArchVoussoir(string name, Vector3 center, float innerRadius,
            float outerRadius, float startAngleDegrees, float endAngleDegrees, float depth,
            Material material, Transform parent)
        {
            float start = startAngleDegrees * Mathf.Deg2Rad;
            float end = endAngleDegrees * Mathf.Deg2Rad;
            float front = -depth * 0.5f;
            float back = depth * 0.5f;

            Vector3 Inner(float angle, float z) => center +
                new Vector3(Mathf.Cos(angle) * innerRadius, Mathf.Sin(angle) * innerRadius, z);
            Vector3 Outer(float angle, float z) => center +
                new Vector3(Mathf.Cos(angle) * outerRadius, Mathf.Sin(angle) * outerRadius, z);

            Vector3[] vertices =
            {
                Inner(start, front), Outer(start, front), Outer(end, front), Inner(end, front),
                Inner(start, back), Outer(start, back), Outer(end, back), Inner(end, back)
            };
            int[] triangles =
            {
                0, 2, 1, 0, 3, 2,
                4, 5, 6, 4, 6, 7,
                0, 1, 5, 0, 5, 4,
                3, 7, 6, 3, 6, 2,
                1, 2, 6, 1, 6, 5,
                0, 4, 7, 0, 7, 3
            };
            Vector2[] uv = new Vector2[vertices.Length];
            for (int i = 0; i < vertices.Length; i++)
            {
                uv[i] = new Vector2(vertices[i].x * 0.22f, vertices[i].y * 0.22f);
            }

            Mesh mesh = new Mesh { name = name + " Mesh" };
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.uv = uv;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            GameObject stone = new GameObject(name);
            stone.transform.SetParent(parent, false);
            stone.AddComponent<MeshFilter>().sharedMesh = mesh;
            stone.AddComponent<MeshRenderer>().sharedMaterial = material;
            stone.AddComponent<MeshCollider>().sharedMesh = mesh;
        }

        private static GameObject Primitive(PrimitiveType type, string name, Vector3 position, Vector3 scale,
            Material material, Transform parent, bool local = false, bool collider = true,
            Quaternion? rotation = null)
        {
            GameObject gameObject = GameObject.CreatePrimitive(type);
            gameObject.name = name;
            gameObject.transform.SetParent(parent, false);
            if (local)
            {
                gameObject.transform.localPosition = position;
                gameObject.transform.localRotation = rotation ?? Quaternion.identity;
            }
            else
            {
                gameObject.transform.position = position;
                gameObject.transform.rotation = rotation ?? Quaternion.identity;
            }

            gameObject.transform.localScale = scale;
            gameObject.GetComponent<Renderer>().sharedMaterial = material;
            if (!collider)
            {
                Object.DestroyImmediate(gameObject.GetComponent<Collider>());
            }
            return gameObject;
        }

        private static Material Lit(string name, Color color, float smoothness, float metallic = 0f,
            string texturePath = null, Vector2? textureScale = null, string normalTexturePath = null,
            float normalStrength = 1f)
        {
            string path = $"{MaterialFolder}/{name}.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name };
                AssetDatabase.CreateAsset(material, path);
            }

            material.shader = Shader.Find("Universal Render Pipeline/Lit");
            material.color = color;
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", smoothness);
            material.SetFloat("_Metallic", metallic);
            if (!string.IsNullOrEmpty(texturePath))
            {
                Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
                material.SetTexture("_BaseMap", texture);
                material.SetTextureScale("_BaseMap", textureScale ?? Vector2.one);
            }

            if (!string.IsNullOrEmpty(normalTexturePath))
            {
                Texture2D normalTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(normalTexturePath);
                material.SetTexture("_BumpMap", normalTexture);
                material.SetTextureScale("_BumpMap", textureScale ?? Vector2.one);
                material.SetFloat("_BumpScale", normalStrength);
                material.EnableKeyword("_NORMALMAP");
            }
            else
            {
                material.SetTexture("_BumpMap", null);
                material.DisableKeyword("_NORMALMAP");
            }

            EditorUtility.SetDirty(material);
            return material;
        }

        private static Material Foliage(string name, string texturePath)
        {
            Material material = Lit(name, Color.white, 0.02f, 0f, texturePath, Vector2.one);
            material.SetFloat("_AlphaClip", 1f);
            material.SetFloat("_Cutoff", 0.34f);
            material.SetFloat("_Cull", (float)CullMode.Off);
            material.EnableKeyword("_ALPHATEST_ON");
            material.SetOverrideTag("RenderType", "TransparentCutout");
            material.renderQueue = 2450;
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Material Emissive(string name, Color color, float intensity)
        {
            Material material = Lit(name, color * 0.45f, 0.25f);
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", color * intensity);
            return material;
        }

        private static Material Unlit(string name, Color color)
        {
            string path = $"{MaterialFolder}/{name}.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = name };
                material.color = color;
                material.SetColor("_BaseColor", color);
                AssetDatabase.CreateAsset(material, path);
            }
            return material;
        }

        private static Material Particle(string name, string texturePath)
        {
            string path = $"{MaterialFolder}/{name}.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
                material = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(material, path);
            }

            material.shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            material.color = Color.white;
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            material.SetTexture("_BaseMap", texture);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.SetOverrideTag("RenderType", "Transparent");
            material.renderQueue = 3000;
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Material RainMaterial()
        {
            string path = $"{MaterialFolder}/ABD_RainParticle.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"))
                    { name = "ABD_RainParticle" };
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            Color color = new Color(0.72f, 0.80f, 0.88f, 0.24f);
            material.color = color;
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.SetOverrideTag("RenderType", "Transparent");
            material.renderQueue = 3000;
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Material SkyboxMaterial()
        {
            string path = $"{MaterialFolder}/ABD_PredawnSky.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Skybox/Panoramic")) { name = "ABD_PredawnSky" };
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = Shader.Find("Skybox/Panoramic");
            material.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>(SkyPanoramaTexturePath));
            material.SetFloat("_Exposure", 0.72f);
            material.SetFloat("_Rotation", 16f);
            material.SetFloat("_ImageType", 0f);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void EnsureFolder(string parent, string child)
        {
            string path = $"{parent}/{child}";
            if (!AssetDatabase.IsValidFolder(path))
            {
                AssetDatabase.CreateFolder(parent, child);
            }
        }
    }
}
