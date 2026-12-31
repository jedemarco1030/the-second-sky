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

            Shot(cam, dir, "01_plaza", () =>
            {
                Place(mira, new Vector3(-3.2f, HarborBuilder.PlazaTop, 0.4f), 200f);
                boot.follow.Snap();
            });

            story.MarkWaterfront();
            view.SetObjective(story.Objective);
            Shot(cam, dir, "02_waterfront", () =>
            {
                Place(mira, new Vector3(10.6f, 0f, 0.2f), 60f);
                boot.weapons.SetDrawn(true);
                boot.follow.Snap();
                view.SetPrompt("E  Talk \u00b7 " + boot.nell.displayName, boot.nell.transform.position);
                view.Refresh();
            });

            Shot(cam, dir, "03_dialogue", () =>
            {
                view.SetPrompt(null, Vector3.zero);
                var talk = story.BeginNellTalk();
                talk.Advance();
                view.ShowLine(talk.Current);
            });

            Shot(cam, dir, "04_establishing", () =>
            {
                view.HideLine();
                boot.weapons.SetDrawn(false);
                Place(mira, new Vector3(4.8f, 1.2f, 1f), 120f);
                cam.orthographicSize = 9.5f;
                boot.follow.LookAtPoint(new Vector3(1.5f, 1.5f, 1.5f));
            });

            Debug.Log($"[Harbor] Captures written to {dir}");
        }

        private static void Place(Transform who, Vector3 at, float yaw) =>
            who.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));

        private static void Shot(Camera cam, string dir, string name, Action setup)
        {
            setup();
            Canvas.ForceUpdateCanvases();
            const int width = 1920, height = 1080;
            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            cam.targetTexture = rt;
            cam.aspect = width / (float)height;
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
