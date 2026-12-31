using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SecondSky.EditorTools
{
    /// <summary>
    /// Renders review stills of the harbor through the game camera, UI included.
    /// Run with -executeMethod SecondSky.EditorTools.HarborCapture.Run -captureDir /path.
    /// </summary>
    public static class HarborCapture
    {
        private const float GameSize = FollowCamera.GodotSize * 0.5f;
        private const float CloseSize = 2.2f;

        public static void Run()
        {
            string dir = Arg("-captureDir") ?? "/tmp/harbor-captures";
            Directory.CreateDirectory(dir);

            if (!File.Exists(HarborBuilder.ScenePath) || Arg("-rebuild") != null) HarborBuilder.Build();
            EditorSceneManager.OpenScene(HarborBuilder.ScenePath);

            var boot = UnityEngine.Object.FindFirstObjectByType<HarborBootstrap>();
            boot.Setup();
            var cam = boot.sceneCamera;
            var mira = boot.mira.transform;
            var story = boot.director.Story;
            var view = boot.view;
            view.SetObjective(story.Objective);
            float plaza = HarborBuilder.PlazaTop;

            Shot(boot, dir, "01_plaza", GameSize, () => Place(mira, new Vector3(-3.2f, plaza, 0.4f), 200f));
            Shot(boot, dir, "02_mira_tovan", GameSize, () => Place(mira, new Vector3(-5.1f, plaza, 1.5f), 270f));
            Shot(boot, dir, "03_mira_closeup", CloseSize, () => Place(mira, new Vector3(-3.2f, plaza, 0.4f), 165f));
            Shot(boot, dir, "04_weapon_drawn", CloseSize, () =>
            {
                Place(mira, new Vector3(-3.2f, plaza, 0.4f), 140f);
                boot.weapons.SetDrawn(true);
            });

            story.MarkWaterfront();
            view.SetObjective(story.Objective);
            Shot(boot, dir, "05_staircase", GameSize, () =>
            {
                boot.weapons.SetDrawn(false);
                Place(mira, new Vector3(6.3f, StairY(6.3f), 1.2f), 90f);
            });
            Shot(boot, dir, "06_moon_arch", GameSize, () => Place(mira, OnStairs(HarborBuilder.StairStand), 150f));
            Shot(boot, dir, "07_waterfront", GameSize, () =>
            {
                Place(mira, new Vector3(10.6f, 0f, 0.2f), 60f);
                boot.weapons.SetDrawn(true);
                view.SetPrompt("E  Talk \u00b7 " + boot.nell.displayName, boot.nell.transform.position);
            });
            Shot(boot, dir, "08_nell_dialogue", GameSize, () =>
            {
                view.SetPrompt(null, Vector3.zero);
                var talk = story.BeginNellTalk();
                talk.Advance();
                view.ShowLine(talk.Current);
            });
            Shot(boot, dir, "09_pier", GameSize, () =>
            {
                view.HideLine();
                boot.weapons.SetDrawn(false);
                Place(mira, new Vector3(12.25f, 0f, -6f), 180f);
            });
            Shot(boot, dir, "10_lamps_shadows", GameSize, () => Place(mira, new Vector3(8.6f, 0f, -2.2f), 160f));
            Shot(boot, dir, "11_establishing", 9.5f, () =>
            {
                Place(mira, OnStairs(HarborBuilder.StairStand), 120f);
                boot.follow.LookAtPoint(new Vector3(1.5f, 1.5f, 1.5f));
            }, snap: false);

            Debug.Log($"[Harbor] Captures written to {dir}");
        }

        /// <summary>Top of the stair tread under x (eight treads from x = 3 to 7.5).</summary>
        private static float StairY(float x)
        {
            int i = Mathf.Clamp(Mathf.FloorToInt((x - 3f) / 0.5625f), 0, 7);
            return HarborBuilder.PlazaTop - (i + 1) * HarborBuilder.PlazaTop / 8f;
        }

        private static Vector3 OnStairs(Vector3 p) => new(p.x, StairY(p.x), p.z);

        private static void Place(Transform who, Vector3 at, float yaw) =>
            who.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));

        private static void Shot(HarborBootstrap boot, string dir, string name, float size, Action setup, bool snap = true)
        {
            var cam = boot.sceneCamera;
            const int width = 1920, height = 1080;
            cam.orthographicSize = size;
            cam.aspect = width / (float)height;
            setup();
            if (snap) boot.follow.Snap();
            boot.backdrop.Refresh();
            boot.view.Refresh();
            Canvas.ForceUpdateCanvases();

            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            cam.targetTexture = rt;
            cam.Render();
            cam.Render();

            RenderTexture.active = rt;
            var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();
            File.WriteAllBytes(Path.Combine(dir, name + ".png"), tex.EncodeToPNG());

            RenderTexture.active = null;
            cam.targetTexture = null;
            UnityEngine.Object.DestroyImmediate(tex);
            rt.Release();
            Debug.Log($"[Harbor] Rendered {name}");
        }

        private static string Arg(string key)
        {
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, key);
            return i >= 0 && i + 1 < args.Length ? args[i + 1] : i >= 0 ? "" : null;
        }
    }
}
