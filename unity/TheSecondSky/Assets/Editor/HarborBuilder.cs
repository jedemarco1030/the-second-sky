using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SecondSky.EditorTools
{
    /// <summary>
    /// Generates Assets/Scenes/Harbor.unity: Port Calloway's upper plaza, the stairs and the
    /// waterfront pier, with Mira, Tovan and Nell. Run with -executeMethod SecondSky.EditorTools.HarborBuilder.Build.
    /// </summary>
    public static class HarborBuilder
    {
        public const string ScenePath = "Assets/Scenes/Harbor.unity";
        private const string GeneratedDir = "Assets/Generated";
        private const string MeshAssetPath = GeneratedDir + "/HarborMeshes.asset";

        public const float PlazaTop = 2.4f;
        public const float WaterLevel = -0.35f;
        // glTFast imports the character glTFs at about 2.2 m; 0.8 brings Mira to ~1.73 m.
        private const float CastScale = 0.8f;

        // The signal arcade stands 3.6 m behind the stair centreline, as in the Godot quay,
        // so the painted moon shows through it when the camera frames the stairs.
        public const float ArchX = 5.25f;
        public const float ArchZ = 4.6f;
        public const float ArchSpring = 3.76f;
        public const float ArchRadius = 2.6f;
        public static readonly Vector3 ArchCentre = new(ArchX, ArchSpring, ArchZ);
        public static readonly Vector3 StairStand = new(5.25f, 1.2f, 1f);
        private const string BackdropTexture = "Assets/Art/Environment/bay.png";

        private static readonly Dictionary<string, Material> Materials = new();
        private static readonly Dictionary<string, Mesh> Meshes = new();
        private static Mesh _meshContainer;
        private static Transform _root;
        private static System.Random _rng;
        private static Material _backdrop;

        [MenuItem("Second Sky/Build Harbor Scene")]
        public static void Build()
        {
            Materials.Clear();
            Meshes.Clear();
            _rng = new System.Random(1030);
            Directory.CreateDirectory(GeneratedDir);
            Directory.CreateDirectory("Assets/Scenes");
            AssetDatabase.DeleteAsset(MeshAssetPath);
            _meshContainer = new Mesh { name = "HarborMeshes" };
            AssetDatabase.CreateAsset(_meshContainer, MeshAssetPath);

            var pipeline = EnsurePipeline();
            // glTFast picks shaders for the active pipeline at import time.
            foreach (var model in new[] { "mira_38", "tovan", "nell", "sword", "rapier" })
                AssetDatabase.ImportAsset($"Assets/Art/Characters/{model}.glb", ImportAssetOptions.ForceUpdate);
            foreach (var path in Directory.GetFiles(EnvModels, "*.glb"))
                AssetDatabase.ImportAsset(path.Replace('\\', '/'), ImportAssetOptions.ForceUpdate);
            // Reimporting while the scene is under construction invalidates objects already built in it.
            _backdrop = BackdropMaterial();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            _root = new GameObject("Harbor").transform;

            Lighting();
            Plaza();
            Stairs();
            SignalArch();
            Waterfront();
            EdgeWalls();
            Houses();
            Market();
            Props();
            Storytelling();
            Outskirts();
            Sea();

            var cam = CameraRig(pipeline);
            Cast(cam);
            Reflections();
            HarborPrefabs.SaveKitPrefabs(_root);

            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            Debug.Log($"[Harbor] Built {ScenePath}: {Materials.Count} materials, {Meshes.Count} meshes");
        }

        // ---------------------------------------------------------------- pipeline

        private static UniversalRenderPipelineAsset EnsurePipeline()
        {
            const string rendererPath = "Assets/Settings/HarborRenderer.asset";
            const string pipelinePath = "Assets/Settings/HarborURP.asset";
            Directory.CreateDirectory("Assets/Settings");

            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(pipelinePath);
            if (pipeline == null)
            {
                var renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(renderer, rendererPath);
                pipeline = UniversalRenderPipelineAsset.Create(renderer);
                AssetDatabase.CreateAsset(pipeline, pipelinePath);
            }

            pipeline.msaaSampleCount = 4;
            pipeline.supportsHDR = true;
            pipeline.shadowDistance = 45f;
            pipeline.shadowCascadeCount = 2;
            pipeline.cascade2Split = 0.3f;
            pipeline.shadowDepthBias = 0.6f;
            pipeline.shadowNormalBias = 0.5f;
            pipeline.renderScale = 1f;
            // The water shader reads scene depth for its depth tint and shore foam.
            pipeline.supportsCameraDepthTexture = true;
            var pipelineSettings = new SerializedObject(pipeline);
            SetProperty(pipelineSettings, "m_MainLightShadowmapResolution", 4096);
            SetProperty(pipelineSettings, "m_SoftShadowsSupported", true);
            SetProperty(pipelineSettings, "m_SoftShadowQuality", 3);
            SetProperty(pipelineSettings, "m_AdditionalLightShadowsSupported", true);
            pipelineSettings.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(pipeline);
            AmbientOcclusion(AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rendererPath));

            GraphicsSettings.defaultRenderPipeline = pipeline;
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = pipeline;
            }
            return pipeline;
        }

        // ---------------------------------------------------------------- lighting

        private static void Lighting()
        {
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.transform.SetParent(_root);
            sun.type = LightType.Directional;
            // Warm key, cool fill: the sun carries the sunset, the trilight ambient keeps shadows blue-violet.
            sun.color = new Color(1f, 0.76f, 0.55f);
            sun.intensity = 1.35f;
            sun.shadows = LightShadows.Soft;
            // Visual standard v2: shadows stay readable but open, so shaded faces keep their colour.
            sun.shadowStrength = 0.6f;
            sun.shadowBias = 0.04f;
            sun.shadowNormalBias = 0.35f;
            sun.transform.rotation = Quaternion.Euler(32f, -125f, 0f);
            RenderSettings.sun = sun;

            // Cool lavender rim from behind the scene: separates characters from the paving and tints shade.
            var rim = new GameObject("Rim Light").AddComponent<Light>();
            rim.transform.SetParent(_root);
            rim.type = LightType.Directional;
            rim.color = new Color(0.66f, 0.64f, 1f);
            rim.intensity = 0.4f;
            rim.shadows = LightShadows.None;
            rim.transform.rotation = Quaternion.Euler(24f, 35f, 0f);

            var sky = new Material(Shader.Find("Skybox/Procedural")) { name = "SunsetSky" };
            sky.SetColor("_SkyTint", new Color(0.78f, 0.48f, 0.62f));
            sky.SetColor("_GroundColor", new Color(0.22f, 0.24f, 0.36f));
            sky.SetFloat("_AtmosphereThickness", 1.6f);
            sky.SetFloat("_Exposure", 1.15f);
            sky.SetFloat("_SunSize", 0.05f);
            SaveMaterial(sky);
            RenderSettings.skybox = sky;

            RenderSettings.ambientMode = AmbientMode.Trilight;
            // Lifted lavender ambient: shadows fall to violet, never to near-black.
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.62f, 0.84f);
            RenderSettings.ambientEquatorColor = new Color(0.78f, 0.66f, 0.7f);
            RenderSettings.ambientGroundColor = new Color(0.44f, 0.41f, 0.56f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.86f, 0.62f, 0.62f);
            RenderSettings.fogStartDistance = 55f;
            RenderSettings.fogEndDistance = 120f;
        }

        // ---------------------------------------------------------------- terrain
        // Visuals come from the generated kit (tools/environment). World-placed assets are authored in
        // scene coordinates and sit at the origin; colliders keep the shapes gameplay was tuned against.

        private static void Plaza()
        {
            var plaza = Group("Plaza");
            Collider(plaza, "Foundation", new Vector3(-6.5f, (PlazaTop - 1.4f) / 2f, 1.5f), new Vector3(19f, PlazaTop + 1.4f, 11f));
            Env("cobble_plaza", plaza, Vector3.zero);
            Env("seawall_plaza", plaza, Vector3.zero);
            Fence(plaza, new Vector3(-15.6f, PlazaTop, -3.7f), new Vector3(2.6f, PlazaTop, -3.7f));
            Fence(plaza, new Vector3(-15.6f, PlazaTop, -3.7f), new Vector3(-15.6f, PlazaTop, 6.6f));

            foreach (float x in new[] { -13.8f, -9.2f, -4.1f, 0.6f })
                Env("hanging_vines", plaza, new Vector3(x + Rand(-0.4f, 0.4f), PlazaTop + 0.02f, -4.08f), Rand(-6f, 6f));
            foreach (float x in new[] { -11.5f, -6.6f, -1.4f })
                Env("ivy_patch", plaza, new Vector3(x, -0.9f, -4.12f));
            for (float x = -15f; x < 2.5f; x += 3.1f)
                Env("grass_tuft", plaza, new Vector3(x + Rand(-0.4f, 0.4f), PlazaTop + 0.02f, -3.35f), Rand(0f, 360f), Rand(0.8f, 1.1f));
        }

        private static void Stairs()
        {
            var stairs = Group("Stairs");
            const float startX = 3f, endX = 7.5f, zMin = -1.5f, zMax = 3.5f;
            Env("harbor_stairs", stairs, Vector3.zero);

            // Walkable ramp collider under the visual steps.
            var ramp = new GameObject("RampCollider").AddComponent<BoxCollider>();
            ramp.transform.SetParent(stairs);
            float length = Mathf.Sqrt((endX - startX) * (endX - startX) + PlazaTop * PlazaTop);
            float angle = Mathf.Atan2(PlazaTop, endX - startX) * Mathf.Rad2Deg;
            ramp.transform.SetPositionAndRotation(new Vector3((startX + endX) / 2f, PlazaTop / 2f - 0.1f, (zMin + zMax) / 2f),
                Quaternion.Euler(0f, 0f, -angle));
            ramp.size = new Vector3(length, 0.2f, zMax - zMin);
        }

        /// <summary>The signal arcade: wedge-stone arch, brass bands and a crystal keystone.</summary>
        private static void SignalArch()
        {
            var arch = Group("SignalArch");
            Env("signal_arch", arch, Vector3.zero);
            foreach (int side in new[] { -1, 1 })
                Collider(arch, "Pillar", new Vector3(ArchX + side * ArchRadius, 1.38f, ArchZ), new Vector3(0.72f, 4.8f, 1.1f));
            Env("crystal_cluster", arch, new Vector3(ArchX + ArchRadius + 0.75f, 0f, ArchZ - 0.4f), 30f);
            Env("crystal_cluster", arch, new Vector3(ArchX - ArchRadius - 0.6f, 0f, ArchZ + 0.2f), 190f, 0.8f);
        }

        private static void Waterfront()
        {
            var front = Group("Waterfront");
            Collider(front, "Quay", new Vector3(12.75f, -0.7f, 1.5f), new Vector3(10.5f, 1.4f, 11f));
            Env("cobble_quay", front, Vector3.zero);
            Env("seawall_quay", front, Vector3.zero);
            // Behind the stairs stays open: the painted bay shows through the signal arch, as in Godot.

            var pier = Group("Pier");
            Env("pier", pier, Vector3.zero);
            Collider(pier, "Deck", new Vector3(12.25f, -0.08f, -8f), new Vector3(2.8f, 0.16f, 8f));
            Fence(front, new Vector3(7.8f, 0f, -3.7f), new Vector3(10.8f, 0f, -3.7f));
            Fence(front, new Vector3(13.7f, 0f, -3.7f), new Vector3(17.7f, 0f, -3.7f));
        }

        /// <summary>
        /// Invisible walls 0.15 m outside every open drop to the sea, so Mira can't walk off the level.
        /// They're colliders only (no renderer), tall enough that she can't step or slide over them.
        /// </summary>
        private static void EdgeWalls()
        {
            var walls = Group("EdgeWalls");
            const float t = 0.3f, o = 0.15f;
            const float plazaY = PlazaTop + 1.5f, quayY = 1.2f, stairY = 1.75f;

            // Plaza east drop, either side of the stair top (plaza ends at x 3, stairs span z -1.5..3.5).
            Collider(walls, "PlazaEastNorth", new Vector3(3f + o, plazaY, 5.25f), new Vector3(t, 3f, 3.8f));
            Collider(walls, "PlazaEastSouth", new Vector3(3f + o, plazaY, -2.825f), new Vector3(t, 3f, 2.65f));

            // Stair sides: from the sea bed to above the plaza, so the railings actually hold.
            Collider(walls, "StairNorth", new Vector3(5.25f, stairY, 3.5f + o), new Vector3(4.5f, 4.5f, t));
            Collider(walls, "StairSouth", new Vector3(5.25f, stairY, -1.5f - o), new Vector3(4.5f, 4.5f, t));

            // Quay west drops beside the stair foot (quay starts at x 7.5).
            Collider(walls, "QuayWestNorth", new Vector3(7.5f - o, quayY, 5.325f), new Vector3(t, 3f, 3.65f));
            Collider(walls, "QuayWestSouth", new Vector3(7.5f - o, quayY, -2.9f), new Vector3(t, 3f, 2.5f));

            // Quay east edge and the fence-line gaps either side of the pier.
            Collider(walls, "QuayEast", new Vector3(18f + o, quayY, 1.5f), new Vector3(t, 3f, 11.3f));
            Collider(walls, "QuaySouthWest", new Vector3(9.1f, quayY, -4f - o), new Vector3(3.2f, 3f, t));
            Collider(walls, "QuaySouthEast", new Vector3(16.05f, quayY, -4f - o), new Vector3(4.5f, 3f, t));

            // Pier deck spans x 10.85..13.65, z -12..-4.
            Collider(walls, "PierWest", new Vector3(10.85f - o, quayY, -8.075f), new Vector3(t, 3f, 8.15f));
            Collider(walls, "PierEast", new Vector3(13.65f + o, quayY, -8.075f), new Vector3(t, 3f, 8.15f));
            Collider(walls, "PierEnd", new Vector3(12.25f, quayY, -12f - o), new Vector3(3.4f, 3f, t));
        }

        private static void Sea()
        {
            var sea = Group("Sea");
            var water = GameObject.CreatePrimitive(PrimitiveType.Plane);
            water.name = "Water";
            water.transform.SetParent(sea);
            // 100 x 60 m: from the quay face (z 4) out past anything the camera can frame from the pier end,
            // and well beyond the outskirts on either side, so the sea never meets the backdrop on screen.
            water.transform.position = new Vector3(1f, WaterLevel, -26f);
            water.transform.localScale = new Vector3(10f, 1f, 6f);
            Object.DestroyImmediate(water.GetComponent<Collider>());
            var renderer = water.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = WaterMaterial();
            renderer.shadowCastingMode = ShadowCastingMode.Off;

            Env("shore_rocks", sea, Vector3.zero);

            var boat = Group("Boat", sea);
            boat.SetPositionAndRotation(new Vector3(6.5f, WaterLevel, -8.5f), Quaternion.Euler(0f, 18f, 0f));
            Env("fishing_boat", boat, boat.position, 18f).gameObject.isStatic = false;
            boat.gameObject.AddComponent<Bob>();

            // A second boat riding at anchor east of the pier, out of phase with the first.
            var anchored = Group("AnchoredBoat", sea);
            anchored.SetPositionAndRotation(new Vector3(18.5f, WaterLevel, -10.5f), Quaternion.Euler(0f, -32f, 0f));
            Env("fishing_boat", anchored, anchored.position, -32f, 0.9f);
            var bob = anchored.gameObject.AddComponent<Bob>();
            bob.height = 0.08f;
            bob.roll = 2.6f;
            bob.phase = 1.9f;

            // Offshore beacon islets: the far one sits in the fog band, giving atmospheric depth.
            Env("beacon_islet", sea, new Vector3(-3.5f, WaterLevel - 0.3f, -19f), 40f, 0.9f);
            Env("beacon_islet", sea, new Vector3(26f, WaterLevel - 0.3f, -24f), -15f, 1.3f);
        }

        /// <summary>Unreachable land past the playable edges so no camera position exposes the void.</summary>
        private static void Outskirts()
        {
            var west = Group("OutskirtsWest");
            Env("cobble_west", west, Vector3.zero);
            Env("seawall_west", west, Vector3.zero);
            Env("house_grocer", west, new Vector3(-19f, PlazaTop, 9.5f), 0f, 1f);
            Env("house_workshop", west, new Vector3(-25.6f, PlazaTop, 9.8f), 0f, 0.95f);
            Env("tree_small", west, new Vector3(-17.4f, PlazaTop, 4.2f), 200f, 1.1f);
            Env("shrub_hydrangea", west, new Vector3(-21f, PlazaTop, 5.6f), 30f);
            Env("lamp_post", west, new Vector3(-22.5f, PlazaTop, -2.6f), 170f);

            var east = Group("OutskirtsEast");
            Env("cobble_east", east, Vector3.zero);
            Env("seawall_east", east, Vector3.zero);
            Env("house_moonhouse", east, new Vector3(21f, 0f, 9.5f), 0f, 0.95f);
            Env("house_inn", east, new Vector3(27.2f, 0f, 9.8f), 0f, 1f);
            Env("net_rack", east, new Vector3(22.5f, 0f, -1.8f), 10f);
            Env("barrel", east, new Vector3(20.2f, 0f, 2.5f), 40f);
            Env("crate_large", east, new Vector3(25.5f, 0f, 1.2f), -12f);
            Env("mooring_bollard", east, new Vector3(24f, 0f, -3.55f));
            Env("mooring_bollard", east, new Vector3(28.5f, 0f, -3.55f));
        }

        /// <summary>Harbor-life dressing: moorings, catch, nets, signage and signal-age relay posts.</summary>
        private static void Storytelling()
        {
            var story = Group("Storytelling");
            // Moorings along the quay edge and the pier.
            foreach (var at in new[] { new Vector3(8.4f, 0f, -3.5f), new Vector3(17.4f, 0f, -3.5f),
                         new Vector3(11.05f, 0f, -11.6f), new Vector3(13.45f, 0f, -11.6f), new Vector3(13.45f, 0f, -7.5f) })
                Env("mooring_bollard", story, at, Rand(0f, 360f));
            Env("rope_coil", story, new Vector3(11.3f, 0.02f, -6.2f), 30f);
            Env("rope_coil", story, new Vector3(16.1f, 0.02f, -1.6f), 140f, 0.85f);
            Env("rope_coil", story, new Vector3(-12.6f, PlazaTop + 0.02f, -3f), 75f, 0.8f);

            // The fishmonger's corner beside the quay crates.
            Env("fish_crate", story, new Vector3(14.6f, 0f, -1.3f), 12f);
            Env("fish_crate", story, new Vector3(14.75f, 0.28f, -1.25f), -8f, 0.95f);
            Collider(story, "FishCrates", new Vector3(14.65f, 0.3f, -1.3f), new Vector3(1f, 0.6f, 0.7f));
            Env("net_rack", story, new Vector3(9.6f, 0f, 6.3f), 180f);
            Collider(story, "NetRack", new Vector3(9.6f, 0.8f, 6.3f), new Vector3(2.4f, 1.6f, 0.3f));

            // Hanging signs on the inn, grocer and workshop fronts (the board chunk swings in the shader wind).
            Env("hanging_sign", story, new Vector3(-15.4f, PlazaTop + 3.1f, 6.95f), 90f);
            Env("hanging_sign", story, new Vector3(-0.3f, PlazaTop + 3f, 6.95f), 90f);
            Env("hanging_sign", story, new Vector3(9.8f, 3.2f, 6.95f), 90f);

            // Relay pylons: the harbor still runs on the old signal network.
            Env("conduit_pylon", story, new Vector3(-15f, PlazaTop, -2.9f), 15f);
            Collider(story, "PylonWest", new Vector3(-15f, PlazaTop + 0.9f, -2.9f), new Vector3(0.5f, 1.8f, 0.5f));
            Env("conduit_pylon", story, new Vector3(17.3f, 0f, 4.7f), -100f);
            Collider(story, "PylonEast", new Vector3(17.3f, 0.9f, 4.7f), new Vector3(0.5f, 1.8f, 0.5f));
        }

        // ---------------------------------------------------------------- buildings

        private static void Houses()
        {
            var houses = Group("Houses");
            // The plaza row ends at x = 0 so nothing stands in the sightline through the signal arch.
            House(houses, "house_inn", new Vector3(-13.3f, PlazaTop, 9.5f), 5.2f, 5.4f);
            House(houses, "house_moonhouse", new Vector3(-7.9f, PlazaTop, 9.5f), 5.4f, 6f);
            House(houses, "house_grocer", new Vector3(-2.5f, PlazaTop, 9.5f), 5f, 5.2f);
            House(houses, "house_workshop", new Vector3(13.5f, 0f, 9.5f), 8f, 6.2f);
        }

        private static void House(Transform parent, string asset, Vector3 basePos, float width, float height)
        {
            var house = Env(asset, parent, basePos);
            Collider(house, "Body", new Vector3(0f, height / 2f, 0f), new Vector3(width - 0.2f, height, 5f), local: true);
        }

        // ---------------------------------------------------------------- props

        private static void Market()
        {
            var stall = Group("MarketStall");
            stall.position = new Vector3(-0.2f, PlazaTop, 4.6f);
            Env("market_stall", stall, stall.position);
            Collider(stall, "Counter", new Vector3(0f, 0.55f, 0f), new Vector3(3.6f, 1.1f, 1.3f), local: true);
            Env("sack", stall, stall.position + new Vector3(2.3f, 0f, -0.1f), 20f);
            Env("sack", stall, stall.position + new Vector3(2.75f, 0f, 0.35f), -35f, 0.9f);
        }

        private static void Props()
        {
            var props = Group("Props");
            Lamp(props, new Vector3(-7.8f, PlazaTop, 5.6f), 180f);
            Lamp(props, new Vector3(1.9f, PlazaTop, 3.3f), 200f);
            Lamp(props, new Vector3(8.2f, 0f, 3.8f), 160f);
            Lamp(props, new Vector3(16.5f, 0f, 3.8f), 200f);

            Barrel(props, new Vector3(-2.8f, PlazaTop, 4.4f));
            Barrel(props, new Vector3(9.4f, 0f, -2.6f));
            Barrel(props, new Vector3(16.6f, 0f, -2.4f));
            Barrel(props, new Vector3(17.2f, 0f, -1.5f));
            CrateStack(props, new Vector3(-10.8f, PlazaTop, -2.4f));
            CrateStack(props, new Vector3(15.2f, 0f, -2.8f));

            // Nell's radio stands on its own crate.
            var radio = Group("Radio", props);
            radio.SetPositionAndRotation(new Vector3(13.2f, 0f, 2.2f), Quaternion.Euler(0f, -20f, 0f));
            Env("crate_large", radio, radio.position, -20f);
            Env("radio", radio, radio.position + Vector3.up * 0.8f, -20f, 0.85f);
            Collider(radio, "Crate", new Vector3(0f, 0.4f, 0f), new Vector3(0.9f, 0.8f, 0.9f), local: true);

            Env("armillary", props, new Vector3(-14.6f, PlazaTop, 3.2f), 25f);
            Collider(props, "Armillary", new Vector3(-14.6f, PlazaTop + 0.9f, 3.2f), new Vector3(0.7f, 1.8f, 0.7f));
            Env("dormant_engine", props, new Vector3(17.1f, 0f, 1.6f), -70f);
            Collider(props, "Engine", new Vector3(17.1f, 0.8f, 1.6f), new Vector3(1.2f, 1.6f, 1.2f));
            Env("tree_small", props, new Vector3(-10.6f, PlazaTop, 6.3f), 40f);
            Collider(props, "Tree", new Vector3(-10.6f, PlazaTop + 0.4f, 6.3f), new Vector3(0.9f, 0.8f, 0.9f));

            string[] shrubs = { "shrub_round", "shrub_flowering", "shrub_hydrangea" };
            for (int i = 0; i < 5; i++)
                Env(shrubs[i % 3], props, new Vector3(-14f + i * 3.4f + Rand(-0.4f, 0.4f), PlazaTop, Rand(6.3f, 6.8f)), Rand(0f, 360f), Rand(0.85f, 1.1f));
            Env("shrub_flowering", props, new Vector3(17.4f, 0f, 6.4f), 120f);
            Env("shrub_hydrangea", props, new Vector3(8.4f, 0f, 6.5f), 10f, 0.9f);
            for (int i = 0; i < 6; i++)
                Env("grass_tuft", props, new Vector3(Rand(8f, 17.5f), 0.02f, Rand(5.6f, 6.9f)), Rand(0f, 360f), Rand(0.8f, 1.2f));
        }

        private static void Lamp(Transform parent, Vector3 at, float yaw)
        {
            var lamp = Group("Lamp", parent);
            lamp.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
            Env("lamp_post", lamp, at, yaw);
            var light = new GameObject("Light").AddComponent<Light>();
            light.transform.SetParent(lamp, false);
            // The lantern hangs from the scrolled arm, 0.45 m out along local +x.
            light.transform.localPosition = new Vector3(0.45f, 1.85f, 0f);
            light.type = LightType.Point;
            light.color = new Color(1f, 0.72f, 0.4f);
            light.range = 6.5f;
            light.intensity = 2.4f;
            light.gameObject.AddComponent<Flicker>();
        }

        private static void Barrel(Transform parent, Vector3 at)
        {
            var barrel = Env("barrel", parent, at, Rand(0f, 360f));
            var body = barrel.gameObject.AddComponent<CapsuleCollider>();
            body.center = new Vector3(0f, 0.5f, 0f);
            body.radius = 0.4f;
            body.height = 1f;
        }

        private static void CrateStack(Transform parent, Vector3 at)
        {
            var stack = Group("Crates", parent);
            stack.position = at;
            Env("crate_large", stack, at, 4f);
            Env("crate_small", stack, at + new Vector3(0.85f, 0f, 0.1f), -9f);
            Env("crate_small", stack, at + new Vector3(0.3f, 0.8f, 0.05f), 18f, 0.95f);
            Collider(stack, "Crate", new Vector3(0f, 0.4f, 0f), new Vector3(0.8f, 0.8f, 0.8f), local: true);
            Collider(stack, "Crate", new Vector3(0.85f, 0.3f, 0.1f), new Vector3(0.65f, 0.6f, 0.65f), local: true);
        }

        /// <summary>Fence segments from the kit between a and b (posts run along local +z), plus one blocker.</summary>
        private static void Fence(Transform parent, Vector3 a, Vector3 b)
        {
            var fence = Group("Fence", parent);
            var dir = b - a;
            float length = dir.magnitude;
            float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            int segments = Mathf.Max(1, Mathf.CeilToInt(length / 4.2f));
            float segment = length / segments;
            bool shortSpan = segment < 3.5f;
            for (int i = 0; i < segments; i++)
            {
                var piece = Env(shortSpan ? "fence_3m" : "fence_4m", fence, a + dir * (i / (float)segments), yaw);
                piece.localScale = new Vector3(1f, 1f, segment / (shortSpan ? 3f : 4f));
            }
            var blocker = new GameObject("FenceCollider").AddComponent<BoxCollider>();
            blocker.transform.SetParent(fence);
            blocker.transform.SetPositionAndRotation((a + b) / 2f + Vector3.up * 0.8f, Quaternion.LookRotation(dir));
            blocker.size = new Vector3(0.3f, 1.6f, length);
        }

        // ---------------------------------------------------------------- kit placement

        private const string EnvModels = "Assets/Art/Environment/Models";

        /// <summary>Instantiates a generated kit model at a world pose and swaps its import materials for the shared kit materials.</summary>
        private static Transform Env(string asset, Transform parent, Vector3 at, float yaw = 0f, float scale = 1f)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{EnvModels}/{asset}.glb");
            if (prefab == null) throw new System.Exception($"Missing environment model {asset}.glb");
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.name = asset;
            go.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
            go.transform.localScale = Vector3.one * scale;
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>())
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) mats[i] = EnvMat(mats[i] != null ? mats[i].name : "Stone");
                r.sharedMaterials = mats;
                r.shadowCastingMode = ShadowCastingMode.On;
            }
            return go.transform;
        }

        private static void Collider(Transform parent, string name, Vector3 center, Vector3 size, bool local = false)
        {
            var box = new GameObject(name + "Collider").AddComponent<BoxCollider>();
            box.transform.SetParent(parent, false);
            if (local) box.transform.localPosition = center;
            else box.transform.position = center;
            box.size = size;
        }

        // Smoothness, metallic, grain strength, grain scale, emission, wind amplitude.
        private static readonly Dictionary<string, (float smooth, float metal, float grain, float scale, float glow, float wind)> Kit = new()
        {
            ["Stone"] = (0.18f, 0f, 0.18f, 7f, 0f, 0f),
            // Visual standard v2: paving grain kept faint so the ground stays calm under characters.
            ["Cobble"] = (0.22f, 0f, 0.08f, 9f, 0f, 0f),
            ["Plaster"] = (0.12f, 0f, 0.1f, 14f, 0f, 0f),
            ["Timber"] = (0.25f, 0f, 0.16f, 18f, 0f, 0f),
            ["DarkWood"] = (0.28f, 0f, 0.14f, 18f, 0f, 0f),
            ["Roof"] = (0.38f, 0f, 0.1f, 10f, 0f, 0f),
            ["Brass"] = (0.62f, 0.8f, 0.06f, 20f, 0f, 0f),
            ["Iron"] = (0.42f, 0.6f, 0.08f, 20f, 0f, 0f),
            ["Glass"] = (0.92f, 0f, 0f, 1f, 0.1f, 0f),
            // Emissives sit just above the bloom threshold: they glow without blowing out.
            ["WindowGlow"] = (0.6f, 0f, 0f, 1f, 1.15f, 0f),
            ["Fabric"] = (0.1f, 0f, 0.08f, 30f, 0f, 0.05f),
            ["Leather"] = (0.3f, 0f, 0.1f, 25f, 0f, 0f),
            ["Foliage"] = (0.28f, 0f, 0.12f, 16f, 0f, 0.06f),
            ["Petal"] = (0.32f, 0f, 0.05f, 20f, 0f, 0.06f),
            ["Crystal"] = (0.85f, 0f, 0f, 1f, 1.35f, 0f),
            ["Soil"] = (0.06f, 0f, 0.25f, 9f, 0f, 0f),
            ["Wicker"] = (0.2f, 0f, 0.22f, 25f, 0f, 0f),
            ["Produce"] = (0.5f, 0f, 0.05f, 20f, 0f, 0.02f),
            ["Lamp"] = (0.5f, 0f, 0f, 1f, 1.8f, 0f),
            ["Rope"] = (0.12f, 0f, 0.22f, 30f, 0f, 0.03f),
            // Semi-gloss marine enamel over planking: a soft sheen, with the wood grain only faintly showing through.
            ["Paint"] = (0.46f, 0f, 0.07f, 22f, 0f, 0f),
            // Pilings and anything that sits in the splash zone: darker, slicker and coarser-grained than deck timber.
            ["WetWood"] = (0.5f, 0f, 0.2f, 12f, 0f, 0f),
        };

        private static Material EnvMat(string importedName)
        {
            // Longest library name the imported material starts with ("WindowGlow" beats a bare match).
            string name = null;
            foreach (var key in Kit.Keys)
                if (importedName.StartsWith(key) && (name == null || key.Length > name.Length)) name = key;
            if (name == null)
            {
                Debug.LogWarning($"[Harbor] Unknown kit material '{importedName}', using Stone");
                name = "Stone";
            }
            string id = "Env" + name;
            if (Materials.TryGetValue(id, out var cached)) return cached;

            var shader = Shader.Find("SecondSky/Environment");
            if (shader == null) throw new System.Exception("Missing shader SecondSky/Environment");
            var (smooth, metal, grain, scale, glow, wind) = Kit[name];
            var mat = new Material(shader) { name = id, enableInstancing = true };
            mat.SetFloat("_Smoothness", smooth);
            mat.SetFloat("_Metallic", metal);
            mat.SetFloat("_Grain", grain);
            mat.SetFloat("_GrainScale", scale);
            mat.SetFloat("_Emission", glow);
            mat.SetFloat("_Wind", wind);
            if (glow > 0f) mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            SaveMaterial(mat);
            Materials[id] = mat;
            return mat;
        }

        private static Material WaterMaterial()
        {
            var shader = Shader.Find("SecondSky/Water");
            if (shader == null) throw new System.Exception("Missing shader SecondSky/Water");
            var mat = new Material(shader) { name = "Water" };
            SaveMaterial(mat);
            return mat;
        }

        // ---------------------------------------------------------------- lighting extras

        private static void AmbientOcclusion(UniversalRendererData renderer)
        {
            if (renderer == null) { Debug.LogWarning("[Harbor] No renderer data for SSAO"); return; }
            var type = System.Type.GetType("UnityEngine.Rendering.Universal.ScreenSpaceAmbientOcclusion, Unity.RenderPipelines.Universal.Runtime");
            if (type == null) { Debug.LogWarning("[Harbor] SSAO renderer feature not found"); return; }
            var feature = renderer.rendererFeatures.Find(f => f != null && f.GetType() == type);
            if (feature == null)
            {
                feature = (ScriptableRendererFeature)ScriptableObject.CreateInstance(type);
                feature.name = "SSAO";
                AssetDatabase.AddObjectToAsset(feature, renderer);
                renderer.rendererFeatures.Add(feature);
                AssetDatabase.TryGetGUIDAndLocalFileIdentifier(feature, out _, out long id);
                var data = new SerializedObject(renderer);
                var map = data.FindProperty("m_RendererFeatureMap");
                map.arraySize++;
                map.GetArrayElementAtIndex(map.arraySize - 1).longValue = id;
                data.ApplyModifiedPropertiesWithoutUndo();
            }
            var settings = new SerializedObject(feature);
            SetProperty(settings, "m_Settings.Intensity", 1.1f);
            SetProperty(settings, "m_Settings.DirectLightingStrength", 0.3f);
            SetProperty(settings, "m_Settings.Radius", 0.45f);
            SetProperty(settings, "m_Settings.Downsample", false);
            settings.ApplyModifiedPropertiesWithoutUndo();
            feature.SetActive(true);
            EditorUtility.SetDirty(feature);
            EditorUtility.SetDirty(renderer);
            AssetDatabase.SaveAssets();
        }

        /// <summary>One box-projected probe over the harbor so brass, glass and water pick up the sunset.</summary>
        private static void Reflections()
        {
            var probe = new GameObject("Reflection Probe").AddComponent<ReflectionProbe>();
            probe.transform.position = new Vector3(1f, 2.5f, 1.5f);
            probe.size = new Vector3(40f, 14f, 24f);
            probe.boxProjection = true;
            probe.mode = ReflectionProbeMode.Custom;
            probe.resolution = 256;
            probe.hdr = true;
            string path = GeneratedDir + "/HarborReflection.exr";
            try
            {
                if (Lightmapping.BakeReflectionProbe(probe, path))
                    probe.customBakedTexture = AssetDatabase.LoadAssetAtPath<Texture>(path);
                else Debug.LogWarning("[Harbor] Reflection probe bake failed");
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[Harbor] Reflection probe bake failed: " + e.Message);
            }
        }

        private static void SetProperty(SerializedObject target, string path, object value)
        {
            var p = target.FindProperty(path);
            if (p == null) { Debug.LogWarning($"[Harbor] No property {path} on {target.targetObject.name}"); return; }
            switch (value)
            {
                case bool b: p.boolValue = b; break;
                case float f: p.floatValue = f; break;
                case int i when p.propertyType == SerializedPropertyType.Enum: p.enumValueIndex = i; break;
                case int i: p.intValue = i; break;
            }
        }

        // ---------------------------------------------------------------- camera and cast

        private static Camera CameraRig(UniversalRenderPipelineAsset pipeline)
        {
            var go = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = go.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = FollowCamera.GodotSize * 0.5f;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 140f;
            // The painted backdrop fills the frame; a skybox pass would draw over it where nothing writes depth.
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.16f, 0.17f, 0.33f);
            var data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            go.AddComponent<AudioListener>();

            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            profile.name = "HarborPost";
            var bloom = profile.Add<Bloom>(true);
            // Restrained bloom: only lamps, windows and crystals cross the threshold.
            bloom.intensity.Override(0.5f);
            bloom.threshold.Override(1.05f);
            bloom.scatter.Override(0.65f);
            bloom.tint.Override(new Color(1f, 0.86f, 0.7f));
            var tone = profile.Add<Tonemapping>(true);
            tone.mode.Override(TonemappingMode.Neutral);
            var color = profile.Add<ColorAdjustments>(true);
            color.saturation.Override(10f);
            color.contrast.Override(10f);
            color.postExposure.Override(0.1f);
            // Warm highlights, cool shadows: the sunset grade that ties every location together.
            var split = profile.Add<SplitToning>(true);
            split.highlights.Override(new Color(1f, 0.78f, 0.58f));
            split.shadows.Override(new Color(0.42f, 0.48f, 0.72f));
            split.balance.Override(-15f);
            var lgg = profile.Add<ShadowsMidtonesHighlights>(true);
            lgg.shadows.Override(new Vector4(0.94f, 0.96f, 1.06f, -0.02f));
            var vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(0.18f);
            vignette.color.Override(new Color(0.2f, 0.12f, 0.22f));
            AssetDatabase.DeleteAsset(GeneratedDir + "/HarborPost.asset");
            AssetDatabase.CreateAsset(profile, GeneratedDir + "/HarborPost.asset");
            foreach (var component in profile.components) AssetDatabase.AddObjectToAsset(component, profile);

            var volume = new GameObject("Post Volume").AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;
            return cam;
        }

        private static void Cast(Camera cam)
        {
            var mira = Character("Mira", "mira_38", new Vector3(-2.5f, PlazaTop, 0.6f), 160f);
            var body = mira.gameObject.AddComponent<CharacterController>();
            // Godot's CapsuleShape3D: height 1.54, radius 0.32, centred 0.77 m up.
            body.height = 1.54f;
            body.radius = 0.32f;
            body.center = new Vector3(0f, 0.77f, 0f);
            body.stepOffset = 0.35f;
            body.slopeLimit = 50f;

            var sword = Instantiate("sword", mira);
            var rapier = Instantiate("rapier", mira);
            var weapons = mira.gameObject.AddComponent<WeaponMount>();
            weapons.Configure(mira.GetComponent<CharacterRig>(), sword, rapier);

            var follow = cam.gameObject.AddComponent<FollowCamera>();
            var controller = mira.gameObject.AddComponent<MiraController>();
            controller.Configure(mira.GetComponent<CharacterRig>(), weapons, follow);
            // Focus bounds cover every walkable spot, including the pier end at z -12, while the outskirts
            // and the extended sea keep the frame filled at each extreme.
            follow.Configure(mira, new Vector2(-12f, -10.5f), new Vector2(14f, 2.5f));
            var backdrop = cam.gameObject.AddComponent<SkyBackdrop>();
            backdrop.Configure(_backdrop, follow, ArchCentre, StairStand + Vector3.up * FollowCamera.GodotFocusHeight);

            var tovan = Character("Tovan", "tovan", new Vector3(-6.4f, PlazaTop, 2.2f), 200f);
            var tovanNpc = tovan.gameObject.AddComponent<Npc>();
            tovanNpc.displayName = "Tovan";
            tovanNpc.canTalk = false;

            var nell = Character("Nell", "nell", new Vector3(12.1f, 0f, 1.2f), 210f);
            var nellNpc = nell.gameObject.AddComponent<Npc>();
            nellNpc.displayName = "Nell";

            var ui = new GameObject("Harbor UI");
            var view = ui.AddComponent<DialogueView>();
            var directorGo = new GameObject("Harbor Director");
            var director = directorGo.AddComponent<HarborDirector>();
            director.Configure(controller, nellNpc, view);
            var boot = directorGo.AddComponent<HarborBootstrap>();
            boot.sceneCamera = cam;
            boot.view = view;
            boot.director = director;
            boot.mira = controller;
            boot.follow = follow;
            boot.nell = nellNpc;
            boot.weapons = weapons;
            boot.backdrop = backdrop;
        }

        private static Material BackdropMaterial()
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(BackdropTexture);
            importer.textureType = TextureImporterType.Default;
            importer.sRGBTexture = true;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Point;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.SaveAndReimport();

            var shader = Shader.Find("SecondSky/Backdrop");
            if (shader == null) throw new System.Exception("Missing shader SecondSky/Backdrop");
            var mat = new Material(shader) { name = "Backdrop" };
            mat.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>(BackdropTexture));
            SaveMaterial(mat);
            return mat;
        }

        private static Transform Character(string name, string model, Vector3 at, float yaw)
        {
            var root = new GameObject(name).transform;
            root.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
            var instance = Instantiate(model, root);
            instance.localPosition = Vector3.zero;
            instance.localRotation = Quaternion.identity;
            instance.localScale = Vector3.one * CastScale;
            var rig = root.gameObject.AddComponent<CharacterRig>();
            rig.Bind(instance);

            var bounds = new Bounds(at, Vector3.zero);
            foreach (var r in instance.GetComponentsInChildren<Renderer>()) bounds.Encapsulate(r.bounds);
            foreach (var r in instance.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.On;
            root.gameObject.AddComponent<ContactShadow>().Build(ContactShadowMaterial());
            Debug.Log($"[Harbor] {name}: height {bounds.size.y:0.00} m, rigged {rig.IsRigged}");
            return root;
        }

        private static Material _contactShadow;

        private static Material ContactShadowMaterial()
        {
            if (_contactShadow != null) return _contactShadow;
            var shader = Shader.Find("SecondSky/ContactShadow");
            if (shader == null) throw new System.Exception("Missing shader SecondSky/ContactShadow");
            _contactShadow = new Material(shader) { name = "ContactShadow" };
            SaveMaterial(_contactShadow);
            return _contactShadow;
        }

        private static Transform Instantiate(string model, Transform parent)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Art/Characters/{model}.glb");
            if (prefab == null) throw new System.Exception($"Missing model {model}.glb");
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.name = model;
            return go.transform;
        }

        // ---------------------------------------------------------------- primitives

        private static Transform Group(string name, Transform parent = null)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent != null ? parent : _root, false);
            return t;
        }

        private static GameObject Box(Transform parent, string name, Vector3 position, Vector3 size, string material,
            float radius, bool collider = false)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.GetComponent<MeshFilter>().sharedMesh = BoxMesh(size, radius);
            go.GetComponent<MeshRenderer>().sharedMaterial = Mat(material);
            if (collider) go.AddComponent<BoxCollider>().size = size;
            return go;
        }

        private static GameObject Cylinder(Transform parent, string name, Vector3 position, Vector3 scale, string material, bool collider = false)
        {
            var go = Primitive(PrimitiveType.Cylinder, parent, name, position, scale, material);
            if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        private static GameObject Sphere(Transform parent, string name, Vector3 position, Vector3 scale, string material) =>
            Primitive(PrimitiveType.Sphere, parent, name, position, scale, material);

        private static GameObject Primitive(PrimitiveType type, Transform parent, string name, Vector3 position, Vector3 scale, string material)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = Mat(material);
            return go;
        }

        private static Mesh BoxMesh(Vector3 size, float radius)
        {
            string key = $"{size.x:0.###}_{size.y:0.###}_{size.z:0.###}_{radius:0.###}";
            if (Meshes.TryGetValue(key, out var mesh)) return mesh;
            mesh = RoundedBox.Build(size, radius, radius > 0.05f ? 3 : 2);
            AssetDatabase.AddObjectToAsset(mesh, _meshContainer);
            Meshes[key] = mesh;
            return mesh;
        }

        private static float Rand(float min, float max) => min + (float)_rng.NextDouble() * (max - min);

        // ---------------------------------------------------------------- materials

        private static readonly Dictionary<string, (Color color, float smooth, Color emission)> Palette = new()
        {
            ["Plaster"] = (new Color(0.95f, 0.88f, 0.78f), 0.15f, Color.black),
            ["PlasterPink"] = (new Color(0.96f, 0.8f, 0.76f), 0.15f, Color.black),
            ["Timber"] = (new Color(0.45f, 0.26f, 0.16f), 0.25f, Color.black),
            ["TimberDark"] = (new Color(0.28f, 0.16f, 0.11f), 0.25f, Color.black),
            ["Door"] = (new Color(0.52f, 0.29f, 0.16f), 0.3f, Color.black),
            ["Shutter"] = (new Color(0.16f, 0.38f, 0.45f), 0.3f, Color.black),
            ["RoofTeal"] = (new Color(0.2f, 0.47f, 0.58f), 0.35f, Color.black),
            ["RoofTealDark"] = (new Color(0.13f, 0.34f, 0.45f), 0.3f, Color.black),
            ["RoofBlue"] = (new Color(0.2f, 0.36f, 0.58f), 0.35f, Color.black),
            ["RoofBlueDark"] = (new Color(0.13f, 0.25f, 0.44f), 0.3f, Color.black),
            ["WindowGlow"] = (new Color(1f, 0.7f, 0.35f), 0.6f, new Color(1f, 0.6f, 0.25f) * 1.6f),
            ["Glow"] = (new Color(1f, 0.82f, 0.5f), 0.5f, new Color(1f, 0.7f, 0.35f) * 3f),
            ["PaveA"] = (new Color(0.86f, 0.74f, 0.7f), 0.2f, Color.black),
            ["PaveB"] = (new Color(0.8f, 0.67f, 0.66f), 0.2f, Color.black),
            ["PaveC"] = (new Color(0.9f, 0.8f, 0.72f), 0.2f, Color.black),
            ["StepA"] = (new Color(0.78f, 0.72f, 0.78f), 0.2f, Color.black),
            ["StepB"] = (new Color(0.72f, 0.66f, 0.74f), 0.2f, Color.black),
            ["SeaWall"] = (new Color(0.6f, 0.56f, 0.64f), 0.15f, Color.black),
            ["SeaWallDark"] = (new Color(0.5f, 0.47f, 0.56f), 0.15f, Color.black),
            ["SeaWallLight"] = (new Color(0.68f, 0.63f, 0.7f), 0.15f, Color.black),
            ["Brass"] = (new Color(0.84f, 0.62f, 0.3f), 0.65f, Color.black),
            ["Iron"] = (new Color(0.15f, 0.14f, 0.17f), 0.45f, Color.black),
            ["Clay"] = (new Color(0.74f, 0.36f, 0.28f), 0.2f, Color.black),
            ["Leaf"] = (new Color(0.34f, 0.62f, 0.3f), 0.25f, Color.black),
            ["LeafDark"] = (new Color(0.2f, 0.45f, 0.26f), 0.25f, Color.black),
            ["Flower"] = (new Color(0.88f, 0.22f, 0.24f), 0.35f, Color.black),
            ["Fruit"] = (new Color(0.98f, 0.62f, 0.2f), 0.45f, Color.black),
            ["Apple"] = (new Color(0.85f, 0.2f, 0.18f), 0.5f, Color.black),
            ["Crate"] = (new Color(0.6f, 0.4f, 0.24f), 0.2f, Color.black),
            ["Barrel"] = (new Color(0.55f, 0.32f, 0.18f), 0.3f, Color.black),
            ["Wicker"] = (new Color(0.74f, 0.55f, 0.3f), 0.2f, Color.black),
            ["Burlap"] = (new Color(0.66f, 0.6f, 0.44f), 0.1f, Color.black),
            ["AwningRed"] = (new Color(0.86f, 0.2f, 0.2f), 0.2f, Color.black),
            ["Canvas"] = (new Color(0.97f, 0.93f, 0.84f), 0.15f, Color.black),
            ["Deck"] = (new Color(0.62f, 0.42f, 0.3f), 0.2f, Color.black),
            ["Hull"] = (new Color(0.4f, 0.24f, 0.16f), 0.35f, Color.black),
            ["Rock"] = (new Color(0.42f, 0.42f, 0.46f), 0.2f, Color.black),
            ["RockMoss"] = (new Color(0.36f, 0.46f, 0.36f), 0.2f, Color.black),
            ["Water"] = (new Color(0.12f, 0.48f, 0.58f), 0.92f, Color.black),
            ["ArchStone"] = (new Color(0.84f, 0.71f, 0.6f), 0.2f, Color.black),
            ["PillarStone"] = (new Color(0.71f, 0.6f, 0.59f), 0.18f, Color.black),
            ["Ink"] = (new Color(0.12f, 0.12f, 0.19f), 0.35f, Color.black),
            ["Crystal"] = (new Color(0.4f, 1f, 1f), 0.8f, new Color(0.3f, 0.95f, 1f) * 2.2f),
        };

        private static Material Mat(string name)
        {
            if (Materials.TryGetValue(name, out var cached)) return cached;
            var (color, smooth, emission) = Palette[name];
            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name };
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Smoothness", smooth);
            if (name == "Brass") mat.SetFloat("_Metallic", 0.7f);
            if (emission != Color.black)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emission);
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            SaveMaterial(mat);
            Materials[name] = mat;
            return mat;
        }

        private static void SaveMaterial(Material mat)
        {
            string path = $"{GeneratedDir}/Materials/{mat.name}.mat";
            Directory.CreateDirectory(GeneratedDir + "/Materials");
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(mat, path);
        }
    }
}
