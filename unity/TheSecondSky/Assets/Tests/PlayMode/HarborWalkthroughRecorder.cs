using System.Collections;
using System.IO;
using System.Text;
using NUnit.Framework;
using SecondSky.Core;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SecondSky.Tests
{
    /// <summary>
    /// Records a walkthrough of the harbor: Mira is steered through her real controller via
    /// HarborInput.MoveOverride, time is locked to the capture rate, and the game camera is
    /// rendered to numbered PNGs after its LateUpdate. Opt-in: set HARBOR_RECORD_DIR and
    /// select this test by name.
    /// </summary>
    [Explicit("Writes video frames; run on demand with HARBOR_RECORD_DIR set.")]
    public sealed class HarborWalkthroughRecorder
    {
        private const string ScenePath = "Assets/Scenes/Harbor.unity";
        private const float PlazaTop = 2.4f;
        private const int Fps = 24;

        private static readonly (string label, Vector3 point, float pause)[] Route =
        {
            ("plaza west", new Vector3(-12.5f, PlazaTop, 0.5f), 0.6f),
            ("by the armillary", new Vector3(-13.2f, PlazaTop, 4.6f), 0.8f),
            ("plaza north", new Vector3(-6f, PlazaTop, 5f), 0f),
            ("before the stall", new Vector3(-0.2f, PlazaTop, 2.6f), 1.2f),
            ("stair top", new Vector3(2.6f, PlazaTop, 1f), 0f),
            ("stair foot", new Vector3(8.4f, 0f, 1f), 0f),
            ("beside Nell", new Vector3(10.6f, 0f, 0.2f), 1.5f),
            ("quay under the arch", new Vector3(9.2f, 0f, 3.6f), 0.6f),
            ("quay east", new Vector3(16.2f, 0f, -1.5f), 0.6f),
            ("pier gate", new Vector3(12.25f, 0f, -3.7f), 0f),
            ("pier end", new Vector3(12.25f, 0f, -11.3f), 2f),
        };

        [UnityTest, Timeout(3_600_000)]
        public IEnumerator RecordWalkthrough()
        {
            string dir = System.Environment.GetEnvironmentVariable("HARBOR_RECORD_DIR");
            if (string.IsNullOrEmpty(dir)) Assert.Ignore("HARBOR_RECORD_DIR is not set");
            Directory.CreateDirectory(dir);

#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return null;
            yield return null;

            var mira = Object.FindFirstObjectByType<MiraController>();
            var follow = Object.FindFirstObjectByType<FollowCamera>();
            Assert.That(mira, Is.Not.Null, "Mira is missing");
            Assert.That(mira.Input, Is.Not.Null, "Mira's input was never configured");
            Assert.That(follow, Is.Not.Null, "Follow camera is missing");

            Vector2 stick = Vector2.zero;
            mira.Input.MoveOverride = () => stick;

            Time.captureFramerate = Fps;
            var recorder = new GameObject("WalkthroughRecorder").AddComponent<FrameWriter>();
            recorder.Begin(follow.GetComponent<Camera>(), dir);

            var log = new StringBuilder();
            try
            {
                yield return Hold(1.2f);
                foreach (var (label, point, pause) in Route)
                {
                    float elapsed = 0f, sinceCheck = 0f;
                    var checkFrom = mira.transform.position;
                    while (true)
                    {
                        var to = point - mira.transform.position;
                        to.y = 0f;
                        if (to.magnitude < 0.35f) break;

                        stick = StickFor(to.normalized, follow.Yaw);
                        yield return null;

                        elapsed += Time.deltaTime;
                        sinceCheck += Time.deltaTime;
                        if (sinceCheck >= 1.5f)
                        {
                            var moved = mira.transform.position - checkFrom;
                            moved.y = 0f;
                            if (moved.magnitude < 0.2f || elapsed > 25f)
                            {
                                log.AppendLine($"{label}: stuck at {mira.transform.position}");
                                break;
                            }
                            checkFrom = mira.transform.position;
                            sinceCheck = 0f;
                        }
                    }
                    log.AppendLine($"{label}: {elapsed:0.0}s");
                    stick = Vector2.zero;
                    if (pause > 0f) yield return Hold(pause);
                }
                yield return Hold(1f);
            }
            finally
            {
                mira.Input.MoveOverride = null;
                Time.captureFramerate = 0;
                Object.Destroy(recorder.gameObject);
            }

            Debug.Log($"[HarborWalkthrough] {recorder.Frames} frames written to {dir}\n{log}");
            Assert.That(log.ToString(), Does.Not.Contain("stuck"), log.ToString());
        }

        private static IEnumerator Hold(float seconds)
        {
            int frames = Mathf.RoundToInt(seconds * Fps);
            for (int i = 0; i < frames; i++) yield return null;
        }

        /// <summary>Inverts Movement.CameraRelative so the stick produces the wanted world direction.</summary>
        private static Vector2 StickFor(Vector3 world, float yaw)
        {
            Vector2 best = Vector2.zero;
            float bestDot = float.NegativeInfinity;
            for (int i = 0; i < 360; i += 2)
            {
                float a = i * Mathf.Deg2Rad;
                var candidate = new Vector2(Mathf.Sin(a), Mathf.Cos(a));
                var (dx, dz) = Movement.CameraRelative(candidate.x, candidate.y, yaw);
                float dot = dx * world.x + dz * world.z;
                if (dot > bestDot)
                {
                    bestDot = dot;
                    best = candidate;
                }
            }
            return best;
        }

        [DefaultExecutionOrder(10000)]
        private sealed class FrameWriter : MonoBehaviour
        {
            private const int Width = 1280, Height = 720;
            private Camera _cam;
            private string _dir;
            private RenderTexture _rt;
            private Texture2D _tex;
            public int Frames { get; private set; }

            public void Begin(Camera cam, string dir)
            {
                _cam = cam;
                _dir = dir;
                _rt = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32);
                _tex = new Texture2D(Width, Height, TextureFormat.RGB24, false);
                _cam.enabled = false;
            }

            private void LateUpdate()
            {
                if (_cam == null) return;
                var previous = _cam.targetTexture;
                _cam.targetTexture = _rt;
                _cam.Render();
                _cam.targetTexture = previous;

                RenderTexture.active = _rt;
                _tex.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
                RenderTexture.active = null;
                File.WriteAllBytes(Path.Combine(_dir, $"frame_{Frames:00000}.png"), _tex.EncodeToPNG());
                Frames++;
            }

            private void OnDestroy()
            {
                if (_cam != null) _cam.enabled = true;
                if (_rt != null) _rt.Release();
                Destroy(_tex);
            }
        }
    }
}
