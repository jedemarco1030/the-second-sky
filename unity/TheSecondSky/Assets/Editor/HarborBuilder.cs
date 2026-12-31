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
            // Reimporting while the scene is under construction invalidates objects already built in it.
            _backdrop = BackdropMaterial();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            _root = new GameObject("Harbor").transform;

            Lighting();
            Plaza();
            Stairs();
            SignalArch();
            Waterfront();
            Houses();
            Market();
            Props();
            Sea();

            var cam = CameraRig(pipeline);
            Cast(cam);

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
            pipeline.shadowDistance = 60f;
            pipeline.shadowCascadeCount = 2;
            pipeline.renderScale = 1f;
            EditorUtility.SetDirty(pipeline);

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
            sun.color = new Color(1f, 0.74f, 0.52f);
            sun.intensity = 1.35f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.75f;
            sun.transform.rotation = Quaternion.Euler(32f, -125f, 0f);
            RenderSettings.sun = sun;

            var sky = new Material(Shader.Find("Skybox/Procedural")) { name = "SunsetSky" };
            sky.SetColor("_SkyTint", new Color(0.78f, 0.48f, 0.62f));
            sky.SetColor("_GroundColor", new Color(0.22f, 0.24f, 0.36f));
            sky.SetFloat("_AtmosphereThickness", 1.6f);
            sky.SetFloat("_Exposure", 1.15f);
            sky.SetFloat("_SunSize", 0.05f);
            SaveMaterial(sky);
            RenderSettings.skybox = sky;

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.58f, 0.5f, 0.68f);
            RenderSettings.ambientEquatorColor = new Color(0.78f, 0.58f, 0.52f);
            RenderSettings.ambientGroundColor = new Color(0.3f, 0.27f, 0.36f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.86f, 0.62f, 0.62f);
            RenderSettings.fogStartDistance = 55f;
            RenderSettings.fogEndDistance = 120f;
        }

        // ---------------------------------------------------------------- terrain

        private static void Plaza()
        {
            var plaza = Group("Plaza");
            // Solid block the plaza stands on; its front face is the sea wall.
            Box(plaza, "Foundation", new Vector3(-6.5f, (PlazaTop - 1.4f) / 2f, 1.5f),
                new Vector3(19f, PlazaTop + 1.4f, 11f), "SeaWall", 0.15f, collider: true);
            Paving(plaza, new Vector2(-16f, -4f), new Vector2(3f, 7f), PlazaTop, 1.18f);
            WallCourses(plaza, -16f, 3f, -4.02f, -1f, PlazaTop);
            Fence(plaza, new Vector3(-15.6f, PlazaTop, -3.7f), new Vector3(2.6f, PlazaTop, -3.7f));
            Fence(plaza, new Vector3(-15.6f, PlazaTop, -3.7f), new Vector3(-15.6f, PlazaTop, 6.6f));

            for (float x = -15f; x < 2.5f; x += 2.6f)
                Bush(plaza, new Vector3(x + Rand(-0.3f, 0.3f), PlazaTop - 0.9f, -4.35f), 0.9f, "Leaf", "Fruit");
        }

        private static void Stairs()
        {
            var stairs = Group("Stairs");
            const int steps = 8;
            const float startX = 3f, endX = 7.5f, zMin = -1.5f, zMax = 3.5f;
            float run = (endX - startX) / steps;
            for (int i = 0; i < steps; i++)
            {
                float top = PlazaTop - (i + 1) * PlazaTop / steps;
                float x = startX + (i + 0.5f) * run;
                Box(stairs, $"Step{i}", new Vector3(x, (top - 1.4f) / 2f, (zMin + zMax) / 2f),
                    new Vector3(run + 0.02f, top + 1.4f, zMax - zMin), i % 2 == 0 ? "StepA" : "StepB", 0.04f);
            }

            // Walkable ramp collider under the visual steps.
            var ramp = new GameObject("RampCollider").AddComponent<BoxCollider>();
            ramp.transform.SetParent(stairs);
            float length = Mathf.Sqrt((endX - startX) * (endX - startX) + PlazaTop * PlazaTop);
            float angle = Mathf.Atan2(PlazaTop, endX - startX) * Mathf.Rad2Deg;
            ramp.transform.SetPositionAndRotation(new Vector3((startX + endX) / 2f, PlazaTop / 2f - 0.1f, (zMin + zMax) / 2f),
                Quaternion.Euler(0f, 0f, -angle));
            ramp.size = new Vector3(length, 0.2f, zMax - zMin);

            foreach (float z in new[] { zMin + 0.15f, zMax - 0.15f })
            {
                Box(stairs, "Cheek", new Vector3((startX + endX) / 2f, PlazaTop / 2f - 0.25f, z),
                    new Vector3(endX - startX, 0.5f, 0.3f), "Timber", 0.05f)
                    .transform.rotation = Quaternion.Euler(0f, 0f, -angle);
                var rail = Box(stairs, "Rail", new Vector3((startX + endX) / 2f, PlazaTop / 2f + 0.75f, z),
                    new Vector3(length, 0.12f, 0.12f), "Brass", 0.04f);
                rail.transform.rotation = Quaternion.Euler(0f, 0f, -angle);
                for (int i = 0; i <= 4; i++)
                {
                    float t = i / 4f;
                    float x = Mathf.Lerp(startX, endX, t);
                    float y = Mathf.Lerp(PlazaTop, 0f, t);
                    Box(stairs, "Baluster", new Vector3(x, y + 0.45f, z), new Vector3(0.14f, 0.9f, 0.14f), "TimberDark", 0.03f);
                }
            }
        }

        /// <summary>The signal arcade: stone pillars, a voussoir arch with brass banding and a crystal keystone.</summary>
        private static void SignalArch()
        {
            var arch = Group("SignalArch");
            const float front = -0.56f;
            foreach (int side in new[] { -1, 1 })
            {
                float x = ArchX + side * ArchRadius;
                Box(arch, "Pillar", new Vector3(x, 1.38f, ArchZ), new Vector3(0.72f, 4.8f, 1.1f), "PillarStone", 0.05f, collider: true);
                Box(arch, "Cap", new Vector3(x, 3.62f, ArchZ), new Vector3(0.97f, 0.38f, 1.28f), "Ink", 0.05f);
                for (int i = 0; i < 4; i++)
                {
                    var inlay = Box(arch, "Inlay", new Vector3(x, 2.5f + i * 0.32f, ArchZ + front), Vector3.one * 0.16f,
                        i % 2 == 0 ? "Brass" : "Crystal", 0.02f);
                    inlay.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
                }
            }

            float chord = ArchRadius * Mathf.PI / 13f;
            for (int i = -6; i <= 6; i++)
            {
                float angle = i * Mathf.PI / 13f;
                var p = new Vector3(ArchX + ArchRadius * Mathf.Sin(angle), ArchSpring + ArchRadius * Mathf.Cos(angle), ArchZ);
                var rotation = Quaternion.Euler(0f, 0f, -angle * Mathf.Rad2Deg);
                Box(arch, "Voussoir", p, new Vector3(chord + 0.03f, 0.55f, 1f), "ArchStone", 0.05f)
                    .transform.localRotation = rotation;
                Box(arch, "Band", p + new Vector3(0f, 0f, -0.52f), new Vector3(chord - 0.08f, 0.09f, 0.06f), "Brass", 0.02f)
                    .transform.localRotation = rotation;
            }

            var top = new Vector3(ArchX, ArchSpring + ArchRadius, ArchZ);
            Box(arch, "KeystoneSetting", top + new Vector3(0f, 0f, -0.57f), new Vector3(0.64f, 0.64f, 0.16f), "Ink", 0.03f)
                .transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            Box(arch, "Keystone", top + new Vector3(0f, 0f, -0.68f), new Vector3(0.36f, 0.36f, 0.1f), "Crystal", 0.02f)
                .transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
        }

        private static void Waterfront()
        {
            var front = Group("Waterfront");
            Box(front, "Quay", new Vector3(12.75f, -0.7f, 1.5f), new Vector3(10.5f, 1.4f, 11f), "SeaWall", 0.12f, collider: true);
            Paving(front, new Vector2(7.5f, -4f), new Vector2(18f, 7f), 0f, 1.18f);
            WallCourses(front, 7.5f, 18f, -4.02f, -1f, 0f);
            // Behind the stairs stays open: the painted bay shows through the signal arch, as in Godot.

            var pier = Group("Pier");
            Box(pier, "Deck", new Vector3(12.25f, -0.08f, -8f), new Vector3(2.8f, 0.16f, 8f), "Deck", 0.03f, collider: true);
            for (float z = -11.8f; z <= -4.2f; z += 0.5f)
                Box(pier, "Plank", new Vector3(12.25f, 0.005f, z), new Vector3(2.7f, 0.02f, 0.06f), "TimberDark", 0.005f);
            for (float z = -11.6f; z <= -4.4f; z += 2.4f)
            foreach (float x in new[] { 10.95f, 13.55f })
            {
                Cylinder(pier, "Piling", new Vector3(x, -0.6f, z), new Vector3(0.32f, 0.9f, 0.32f), "TimberDark");
                Cylinder(pier, "Cap", new Vector3(x, 0.38f, z), new Vector3(0.36f, 0.06f, 0.36f), "Brass");
            }
            Fence(front, new Vector3(7.8f, 0f, -3.7f), new Vector3(10.8f, 0f, -3.7f));
            Fence(front, new Vector3(13.7f, 0f, -3.7f), new Vector3(17.7f, 0f, -3.7f));
        }

        private static void Sea()
        {
            var sea = Group("Sea");
            var water = GameObject.CreatePrimitive(PrimitiveType.Plane);
            water.name = "Water";
            water.transform.SetParent(sea);
            // Like Godot's 68 x 20 m plane, the 3D sea stops at the quay so the painted bay shows behind it.
            water.transform.position = new Vector3(3f, WaterLevel, -8f);
            water.transform.localScale = new Vector3(6.8f, 1f, 2.4f);
            Object.DestroyImmediate(water.GetComponent<Collider>());
            water.GetComponent<MeshRenderer>().sharedMaterial = Mat("Water");

            for (int i = 0; i < 14; i++)
            {
                float x = Rand(-16f, 18f);
                var rock = Sphere(sea, "Rock", new Vector3(x, WaterLevel + Rand(-0.1f, 0.15f), Rand(-5.2f, -4.4f)),
                    new Vector3(Rand(0.7f, 1.5f), Rand(0.5f, 0.9f), Rand(0.6f, 1.1f)), i % 3 == 0 ? "RockMoss" : "Rock");
                rock.transform.rotation = Quaternion.Euler(Rand(-15f, 15f), Rand(0f, 360f), Rand(-10f, 10f));
            }

            var boat = Group("Boat", sea);
            boat.position = new Vector3(6.5f, WaterLevel, -8.5f);
            boat.rotation = Quaternion.Euler(0f, 18f, 0f);
            Box(boat, "Hull", new Vector3(0f, 0.15f, 0f), new Vector3(1.6f, 0.7f, 4.2f), "Hull", 0.3f);
            Box(boat, "Gunwale", new Vector3(0f, 0.52f, 0f), new Vector3(1.7f, 0.1f, 4.3f), "TimberDark", 0.05f);
            Box(boat, "Deck", new Vector3(0f, 0.45f, 0f), new Vector3(1.4f, 0.06f, 4f), "Deck", 0.02f);
            Cylinder(boat, "Mast", new Vector3(0f, 2.2f, 0.3f), new Vector3(0.12f, 1.8f, 0.12f), "TimberDark");
            Box(boat, "Sail", new Vector3(0f, 2.3f, -0.45f), new Vector3(0.04f, 2.4f, 1.4f), "Canvas", 0.02f);
            boat.gameObject.AddComponent<Bob>();
        }

        // ---------------------------------------------------------------- buildings

        private static void Houses()
        {
            var houses = Group("Houses");
            // The plaza row ends at x = 0 so nothing stands in the sightline through the signal arch.
            House(houses, "Inn", new Vector3(-13.3f, PlazaTop, 9.5f), new Vector3(5.2f, 5.4f, 5f), "RoofTeal", "Plaster", 0);
            House(houses, "Moonhouse", new Vector3(-7.9f, PlazaTop, 9.5f), new Vector3(5.4f, 6f, 5f), "RoofBlue", "PlasterPink", 1);
            House(houses, "Grocer", new Vector3(-2.5f, PlazaTop, 9.5f), new Vector3(5f, 5.2f, 5f), "RoofTeal", "Plaster", 2);
            House(houses, "Workshop", new Vector3(13.5f, 0f, 9.5f), new Vector3(8f, 6.2f, 5f), "RoofBlue", "PlasterPink", 3);
        }

        private static void House(Transform parent, string name, Vector3 basePos, Vector3 size, string roof, string wall, int variant)
        {
            var house = Group(name, parent);
            house.position = basePos;
            float w = size.x, h = size.y, d = size.z;
            float front = -d / 2f - 0.04f;

            Box(house, "Walls", new Vector3(0f, h / 2f, 0f), size, wall, 0.08f, collider: true);
            Box(house, "Plinth", new Vector3(0f, 0.3f, 0f), new Vector3(w + 0.16f, 0.6f, d + 0.16f), "SeaWall", 0.06f);

            // Timber framing on the street face.
            foreach (float y in new[] { 0.62f, h * 0.48f, h - 0.1f })
                Box(house, "Beam", new Vector3(0f, y, front), new Vector3(w + 0.1f, 0.2f, 0.16f), "Timber", 0.03f);
            for (int i = 0; i <= 4; i++)
                Box(house, "Post", new Vector3(-w / 2f + i * w / 4f, h / 2f, front), new Vector3(0.2f, h, 0.16f), "Timber", 0.03f);
            foreach (float s in new[] { -1f, 1f })
            {
                var brace = Box(house, "Brace", new Vector3(s * w * 0.37f, h * 0.73f, front - 0.01f),
                    new Vector3(0.14f, h * 0.55f, 0.12f), "Timber", 0.02f);
                brace.transform.rotation = Quaternion.Euler(0f, 0f, s * 32f);
            }

            // Lit windows with shutters and planters.
            for (int i = 0; i < 2; i++)
            {
                float x = (i == 0 ? -1f : 1f) * w * 0.26f;
                Window(house, new Vector3(x, h * 0.72f, front - 0.05f), true);
                bool doorHere = (variant + i) % 2 == 0;
                if (doorHere)
                {
                    Box(house, "Door", new Vector3(x, 1.25f, front - 0.06f), new Vector3(1.2f, 2.1f, 0.12f), "Door", 0.04f);
                    Box(house, "DoorFrame", new Vector3(x, 2.35f, front - 0.1f), new Vector3(1.45f, 0.16f, 0.14f), "TimberDark", 0.03f);
                    Box(house, "Step", new Vector3(x, 0.08f, front - 0.45f), new Vector3(1.6f, 0.16f, 0.6f), "StepA", 0.04f);
                    var knob = Sphere(house, "Knob", new Vector3(x + 0.42f, 1.2f, front - 0.14f), Vector3.one * 0.09f, "Brass");
                    Object.DestroyImmediate(knob.GetComponent<Collider>());
                }
                else
                {
                    Window(house, new Vector3(x, 1.55f, front - 0.05f), false);
                }
            }

            if (variant == 1)
            {
                var sign = Cylinder(house, "Sign", new Vector3(0f, 2.9f, front - 0.5f), new Vector3(1f, 0.05f, 1f), "Brass");
                sign.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                Box(house, "SignArm", new Vector3(0f, 3.55f, front - 0.4f), new Vector3(0.08f, 0.08f, 0.8f), "TimberDark", 0.02f);
            }

            Roof(house, w, h, d, roof);
            Box(house, "Chimney", new Vector3(w * 0.3f, h + d * 0.45f, d * 0.2f), new Vector3(0.7f, 1.6f, 0.7f), "SeaWall", 0.06f);
        }

        private static void Window(Transform house, Vector3 at, bool upper)
        {
            Box(house, "Frame", at, new Vector3(1.25f, 1.35f, 0.12f), "TimberDark", 0.03f);
            Box(house, "Glass", at + new Vector3(0f, 0f, -0.04f), new Vector3(1.0f, 1.1f, 0.06f), "WindowGlow", 0.01f);
            Box(house, "Mullion", at + new Vector3(0f, 0f, -0.08f), new Vector3(0.08f, 1.1f, 0.04f), "TimberDark", 0.01f);
            Box(house, "Transom", at + new Vector3(0f, 0f, -0.08f), new Vector3(1.0f, 0.08f, 0.04f), "TimberDark", 0.01f);
            foreach (float s in new[] { -1f, 1f })
                Box(house, "Shutter", at + new Vector3(s * 0.85f, 0f, -0.02f), new Vector3(0.42f, 1.3f, 0.08f), "Shutter", 0.03f);
            if (!upper) return;
            Box(house, "Planter", at + new Vector3(0f, -0.82f, -0.28f), new Vector3(1.4f, 0.32f, 0.42f), "Clay", 0.05f);
            for (int i = 0; i < 4; i++)
                Bush(house, at + new Vector3(-0.5f + i * 0.33f, -0.58f, -0.3f), 0.3f, "Leaf", "Flower");
        }

        private static void Roof(Transform house, float w, float h, float d, string roof)
        {
            float overhang = 0.45f;
            float half = d / 2f + overhang;
            float rise = d / 2f;
            var gable = Box(house, "Gable", new Vector3(0f, h, 0f), new Vector3(w - 0.04f, d / Mathf.Sqrt(2f), d / Mathf.Sqrt(2f)), "Plaster", 0.02f);
            gable.transform.localRotation = Quaternion.Euler(45f, 0f, 0f);

            var ridge = new Vector3(0f, h + rise + 0.14f, 0f);
            float length = half * Mathf.Sqrt(2f);
            foreach (float side in new[] { -1f, 1f })
            {
                var down = new Vector3(0f, -0.7071f, side * 0.7071f);
                var normal = new Vector3(0f, 0.7071f, side * 0.7071f);
                var rotation = Quaternion.LookRotation(down, normal);
                Vector3 centre = ridge + down * (length / 2f);
                var slab = Box(house, "Roof", centre, new Vector3(w + 0.7f, 0.24f, length), roof, 0.06f);
                slab.transform.localRotation = rotation;
                for (int row = 1; row < 5; row++)
                {
                    var course = Box(house, "Shingles", ridge + down * (row * length / 5f) + normal * 0.14f,
                        new Vector3(w + 0.72f, 0.06f, 0.16f), roof + "Dark", 0.02f);
                    course.transform.localRotation = rotation;
                }
            }
            Box(house, "RidgeCap", ridge + new Vector3(0f, 0.12f, 0f), new Vector3(w + 0.8f, 0.2f, 0.3f), "TimberDark", 0.06f);
        }

        // ---------------------------------------------------------------- props

        private static void Market()
        {
            var stall = Group("MarketStall");
            stall.position = new Vector3(-0.2f, PlazaTop, 4.6f);
            Box(stall, "Counter", new Vector3(0f, 0.55f, 0f), new Vector3(3.6f, 1.1f, 1.3f), "Crate", 0.06f, collider: true);
            Box(stall, "Top", new Vector3(0f, 1.12f, 0f), new Vector3(3.8f, 0.1f, 1.45f), "TimberDark", 0.03f);
            foreach (float x in new[] { -1.8f, 1.8f })
                Box(stall, "Post", new Vector3(x, 1.4f, -0.6f), new Vector3(0.12f, 2.8f, 0.12f), "TimberDark", 0.03f);

            var awning = Group("Awning", stall);
            awning.localPosition = new Vector3(0f, 2.75f, -0.1f);
            awning.localRotation = Quaternion.Euler(-24f, 0f, 0f);
            const int stripes = 8;
            for (int i = 0; i < stripes; i++)
            {
                float x = -2f + (i + 0.5f) * 4f / stripes;
                Box(awning, "Stripe", new Vector3(x, 0f, 0f), new Vector3(4f / stripes + 0.005f, 0.06f, 1.9f), i % 2 == 0 ? "AwningRed" : "Canvas", 0.01f);
                Box(awning, "Valance", new Vector3(x, -0.18f, -0.95f), new Vector3(4f / stripes, 0.36f, 0.04f), i % 2 == 0 ? "AwningRed" : "Canvas", 0.01f);
            }

            for (int i = 0; i < 5; i++)
            {
                var basket = Cylinder(stall, "Basket", new Vector3(-1.4f + i * 0.7f, 1.3f, -0.1f), new Vector3(0.55f, 0.13f, 0.55f), "Wicker");
                string fruit = i % 3 == 1 ? "Apple" : "Fruit";
                for (int k = 0; k < 6; k++)
                {
                    var p = new Vector3(-1.4f + i * 0.7f + Rand(-0.16f, 0.16f), 1.48f + Rand(0f, 0.08f), -0.1f + Rand(-0.16f, 0.16f));
                    Object.DestroyImmediate(Sphere(stall, fruit, p, Vector3.one * 0.17f, fruit).GetComponent<Collider>());
                }
                _ = basket;
            }
            Sack(stall, new Vector3(2.3f, 0f, -0.1f));
            Sack(stall, new Vector3(2.7f, 0f, 0.35f));
        }

        private static void Props()
        {
            var props = Group("Props");
            Lamp(props, new Vector3(-7.8f, PlazaTop, 5.6f));
            Lamp(props, new Vector3(1.9f, PlazaTop, 3.3f));
            Lamp(props, new Vector3(8.2f, 0f, 3.8f));
            Lamp(props, new Vector3(16.5f, 0f, 3.8f));

            Barrel(props, new Vector3(-2.8f, PlazaTop, 4.4f));
            Barrel(props, new Vector3(9.4f, 0f, -2.6f));
            Barrel(props, new Vector3(16.6f, 0f, -2.4f));
            Barrel(props, new Vector3(17.2f, 0f, -1.5f));
            CrateStack(props, new Vector3(-10.8f, PlazaTop, -2.4f));
            CrateStack(props, new Vector3(15.2f, 0f, -2.8f));

            // Nell's radio on its crate.
            var radio = Group("Radio", props);
            radio.position = new Vector3(13.2f, 0f, 2.2f);
            radio.rotation = Quaternion.Euler(0f, -20f, 0f);
            Box(radio, "Crate", new Vector3(0f, 0.4f, 0f), new Vector3(1.3f, 0.8f, 0.9f), "Crate", 0.05f, collider: true);
            Box(radio, "Set", new Vector3(0f, 1.1f, 0f), new Vector3(1.05f, 0.62f, 0.6f), "TimberDark", 0.08f);
            Box(radio, "Dial", new Vector3(0.18f, 1.12f, -0.31f), new Vector3(0.36f, 0.24f, 0.03f), "Glow", 0.02f);
            Box(radio, "Grille", new Vector3(-0.24f, 1.12f, -0.31f), new Vector3(0.36f, 0.36f, 0.03f), "Brass", 0.02f);
            Cylinder(radio, "Antenna", new Vector3(0.38f, 1.85f, 0.1f), new Vector3(0.03f, 0.5f, 0.03f), "Brass");

            for (int i = 0; i < 5; i++)
                Bush(props, new Vector3(Rand(-14f, 1f), PlazaTop, Rand(6.2f, 6.8f)), 0.55f, "Leaf", "Flower");
            Bush(props, new Vector3(17.4f, 0f, 6.4f), 0.7f, "Leaf", "Fruit");
        }

        private static void Lamp(Transform parent, Vector3 at)
        {
            var lamp = Group("Lamp", parent);
            lamp.position = at;
            Cylinder(lamp, "Base", new Vector3(0f, 0.12f, 0f), new Vector3(0.4f, 0.12f, 0.4f), "Iron");
            Cylinder(lamp, "Pole", new Vector3(0f, 1.3f, 0f), new Vector3(0.12f, 1.3f, 0.12f), "Iron");
            Box(lamp, "Head", new Vector3(0f, 2.85f, 0f), new Vector3(0.42f, 0.5f, 0.42f), "Glow", 0.05f);
            Box(lamp, "Cap", new Vector3(0f, 3.18f, 0f), new Vector3(0.55f, 0.14f, 0.55f), "Iron", 0.05f);
            var light = new GameObject("Light").AddComponent<Light>();
            light.transform.SetParent(lamp, false);
            light.transform.localPosition = new Vector3(0f, 2.8f, 0f);
            light.type = LightType.Point;
            light.color = new Color(1f, 0.72f, 0.4f);
            light.range = 6.5f;
            light.intensity = 2.4f;
            light.gameObject.AddComponent<Flicker>();
        }

        private static void Barrel(Transform parent, Vector3 at)
        {
            var barrel = Group("Barrel", parent);
            barrel.position = at;
            Cylinder(barrel, "Body", new Vector3(0f, 0.5f, 0f), new Vector3(0.8f, 0.5f, 0.8f), "Barrel", collider: true);
            foreach (float y in new[] { 0.2f, 0.8f })
                Cylinder(barrel, "Hoop", new Vector3(0f, y, 0f), new Vector3(0.84f, 0.04f, 0.84f), "Iron");
        }

        private static void CrateStack(Transform parent, Vector3 at)
        {
            var stack = Group("Crates", parent);
            stack.position = at;
            Box(stack, "Crate", new Vector3(0f, 0.4f, 0f), new Vector3(0.8f, 0.8f, 0.8f), "Crate", 0.05f, collider: true);
            Box(stack, "Crate", new Vector3(0.85f, 0.35f, 0.1f), new Vector3(0.7f, 0.7f, 0.7f), "Crate", 0.05f, collider: true);
            Box(stack, "Crate", new Vector3(0.3f, 1.12f, 0.05f), new Vector3(0.65f, 0.65f, 0.65f), "Crate", 0.05f)
                .transform.rotation = Quaternion.Euler(0f, 18f, 0f);
        }

        private static void Sack(Transform parent, Vector3 local)
        {
            var sack = Sphere(parent, "Sack", Vector3.zero, new Vector3(0.6f, 0.75f, 0.55f), "Burlap");
            sack.transform.localPosition = local + new Vector3(0f, 0.36f, 0f);
        }

        private static void Bush(Transform parent, Vector3 at, float scale, string leaf, string accent)
        {
            var bush = Group("Bush", parent);
            bush.position = at;
            for (int i = 0; i < 5; i++)
            {
                var p = new Vector3(Rand(-0.5f, 0.5f), Rand(0.2f, 0.6f), Rand(-0.3f, 0.3f)) * scale;
                var s = Vector3.one * Rand(0.55f, 0.85f) * scale;
                Object.DestroyImmediate(Sphere(bush, "Leaf", p, s, i % 2 == 0 ? leaf : leaf + "Dark").GetComponent<Collider>());
            }
            for (int i = 0; i < 3; i++)
            {
                var p = new Vector3(Rand(-0.45f, 0.45f), Rand(0.5f, 0.85f), Rand(-0.45f, -0.2f)) * scale;
                Object.DestroyImmediate(Sphere(bush, accent, p, Vector3.one * 0.22f * scale, accent).GetComponent<Collider>());
            }
            bush.gameObject.AddComponent<Sway>().degrees = 2.5f;
        }

        private static void Paving(Transform parent, Vector2 min, Vector2 max, float top, float tile)
        {
            var paving = Group("Paving", parent);
            for (float x = min.x; x < max.x - 0.01f; x += tile)
            for (float z = min.y; z < max.y - 0.01f; z += tile)
            {
                float offset = Mathf.Abs(Mathf.Round((z - min.y) / tile)) % 2 == 1 ? tile * 0.5f : 0f;
                float cx = Mathf.Min(x + offset + tile / 2f, max.x - tile / 2f);
                string mat = _rng.Next(4) switch { 0 => "PaveB", 1 => "PaveC", _ => "PaveA" };
                Box(paving, "Tile", new Vector3(cx, top + 0.03f, z + tile / 2f), new Vector3(tile - 0.07f, 0.08f, tile - 0.07f), mat, 0.03f);
            }
        }

        private static void WallCourses(Transform parent, float x0, float x1, float z, float yBottom, float yTop)
        {
            var courses = Group("Courses", parent);
            for (float y = yBottom + 0.5f; y < yTop - 0.2f; y += 0.55f)
            {
                float shift = Mathf.Round(y * 10f) % 2 == 0 ? 0f : 0.55f;
                for (float x = x0 + shift; x < x1 - 0.3f; x += 1.1f)
                    Box(courses, "Block", new Vector3(x + 0.55f, y, z), new Vector3(1.04f, 0.5f, 0.06f), _rng.Next(3) == 0 ? "SeaWallLight" : "SeaWallDark", 0.03f);
            }
        }

        private static void Fence(Transform parent, Vector3 a, Vector3 b)
        {
            var fence = Group("Fence", parent);
            float length = Vector3.Distance(a, b);
            var rotation = Quaternion.LookRotation(b - a);
            int posts = Mathf.Max(2, Mathf.RoundToInt(length / 1.6f) + 1);
            for (int i = 0; i < posts; i++)
            {
                var p = Vector3.Lerp(a, b, i / (posts - 1f));
                Box(fence, "Post", p + Vector3.up * 0.5f, new Vector3(0.18f, 1f, 0.18f), "TimberDark", 0.03f);
                Box(fence, "PostCap", p + Vector3.up * 1.04f, new Vector3(0.24f, 0.1f, 0.24f), "Brass", 0.03f);
            }
            foreach (float y in new[] { 0.45f, 0.88f })
            {
                var rail = Box(fence, "Rail", (a + b) / 2f + Vector3.up * y, new Vector3(0.1f, 0.1f, length), "Timber", 0.03f);
                rail.transform.rotation = rotation;
            }
            var blocker = new GameObject("FenceCollider").AddComponent<BoxCollider>();
            blocker.transform.SetParent(fence);
            blocker.transform.SetPositionAndRotation((a + b) / 2f + Vector3.up * 0.8f, rotation);
            blocker.size = new Vector3(0.3f, 1.6f, length);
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
            bloom.intensity.Override(0.65f);
            bloom.threshold.Override(1.0f);
            bloom.scatter.Override(0.7f);
            var tone = profile.Add<Tonemapping>(true);
            tone.mode.Override(TonemappingMode.Neutral);
            var color = profile.Add<ColorAdjustments>(true);
            color.saturation.Override(14f);
            color.contrast.Override(8f);
            color.postExposure.Override(0.15f);
            var vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(0.22f);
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
            follow.Configure(mira, new Vector2(-12f, -1.5f), new Vector2(14f, 2.5f));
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
            Debug.Log($"[Harbor] {name}: height {bounds.size.y:0.00} m, rigged {rig.IsRigged}");
            return root;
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
