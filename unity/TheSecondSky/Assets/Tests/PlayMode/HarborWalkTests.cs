using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using SecondSky.Core;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SecondSky.Tests
{
    /// <summary>
    /// Walks Mira's real CharacterController around the built harbor scene: a full route
    /// from the plaza, down the stairs, along the quay and out to the pier end, plus probes
    /// that push her into every barrier and open edge.
    /// </summary>
    public sealed class HarborWalkTests
    {
        private const string ScenePath = "Assets/Scenes/Harbor.unity";
        private const float PlazaTop = 2.4f;
        private const float WaterLevel = -0.35f;
        private const float Dt = 1f / 60f;

        private static readonly string ReportDir = Path.GetFullPath(Path.Combine(Application.dataPath, "../Logs"));

        private CharacterController _body;
        private Transform _mira;
        private float _verticalSpeed;
        private readonly List<Vector3> _trail = new();
        private readonly List<string> _intrusions = new();

        [UnitySetUp]
        public IEnumerator LoadHarbor()
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return null;
            var controller = Object.FindFirstObjectByType<MiraController>();
            Assert.That(controller, Is.Not.Null, "Mira is missing from the harbor scene");
            controller.enabled = false;
            _mira = controller.transform;
            _body = controller.GetComponent<CharacterController>();
            _trail.Clear();
            _intrusions.Clear();
        }

        // ------------------------------------------------------------------ route

        private static readonly (string label, Vector3 point)[] Route =
        {
            ("plaza west", new Vector3(-12.5f, PlazaTop, 0.5f)),
            ("by the armillary", new Vector3(-13.2f, PlazaTop, 4.6f)),
            ("plaza north", new Vector3(-6f, PlazaTop, 5f)),
            ("before the stall", new Vector3(-0.2f, PlazaTop, 2.6f)),
            ("stair top", new Vector3(2.6f, PlazaTop, 1f)),
            ("stair middle", new Vector3(5.25f, 1.2f, 1f)),
            ("stair foot", new Vector3(8.4f, 0f, 1f)),
            ("beside Nell", new Vector3(11f, 0f, 0f)),
            ("pier gate", new Vector3(12.25f, 0f, -3.7f)),
            ("pier end", new Vector3(12.25f, 0f, -11.3f)),
            ("back at the gate", new Vector3(12.25f, 0f, -2.5f)),
            ("quay east", new Vector3(16.2f, 0f, -1.5f)),
            ("quay under the arch", new Vector3(9.2f, 0f, 3.6f)),
            ("stair foot again", new Vector3(8.4f, 0f, 1f)),
            ("back up the stairs", new Vector3(2.2f, PlazaTop, 1f)),
            ("spawn", new Vector3(-2.5f, PlazaTop, 0.6f)),
        };

        [UnityTest]
        public IEnumerator FullRouteIsWalkable()
        {
            yield return Settle(_mira.position);
            var log = new StringBuilder("## Route\n\n| waypoint | reached | time s | final position | lowest y |\n|---|---|---|---|---|\n");
            var failures = new List<string>();

            foreach (var (label, point) in Route)
            {
                var leg = WalkTo(point, 20f);
                log.AppendLine($"| {label} | {(leg.reached ? "yes" : "NO")} | {leg.time:0.0} | {Fmt(_mira.position)} | {leg.minY:0.00} |");
                if (!leg.reached) failures.Add($"{label}: stopped at {Fmt(_mira.position)} ({leg.reason})");
                if (leg.minY < WaterLevel) failures.Add($"{label}: dropped to y {leg.minY:0.00}, below the waterline");
                yield return null;
            }

            log.AppendLine().AppendLine(IntrusionSection());
            WriteReport("harbor-walk-route", log.ToString());
            Assert.That(failures, Is.Empty, string.Join("\n", failures));
            Assert.That(_intrusions, Is.Empty, "Mira's capsule overlapped geometry:\n" + string.Join("\n", _intrusions.Distinct()));
        }

        // ------------------------------------------------------------------ probes

        private enum Expect { Blocked, Edge }

        private static readonly (string label, Vector3 start, Vector3 dir, float distance, Expect expect)[] Probes =
        {
            ("plaza sea fence", new Vector3(-6f, PlazaTop, -2f), Vector3.back, 4f, Expect.Blocked),
            ("plaza sea fence, east end", new Vector3(1.6f, PlazaTop, -2f), Vector3.back, 4f, Expect.Blocked),
            ("plaza west fence", new Vector3(-13f, PlazaTop, 1f), Vector3.left, 4f, Expect.Blocked),
            ("moonhouse front", new Vector3(-8.8f, PlazaTop, 5f), Vector3.forward, 5f, Expect.Blocked),
            ("grocer front", new Vector3(-4.4f, PlazaTop, 5f), Vector3.forward, 5f, Expect.Blocked),
            ("inn front", new Vector3(-13.3f, PlazaTop, 5.2f), Vector3.forward, 5f, Expect.Blocked),
            ("market stall", new Vector3(-0.2f, PlazaTop, 2.4f), Vector3.forward, 3f, Expect.Blocked),
            ("barrel", new Vector3(-2.8f, PlazaTop, 2.6f), Vector3.forward, 3f, Expect.Blocked),
            ("crate stack", new Vector3(-10.8f, PlazaTop, -0.6f), Vector3.back, 3f, Expect.Blocked),
            ("tree", new Vector3(-10.6f, PlazaTop, 4.4f), Vector3.forward, 3f, Expect.Blocked),
            ("arch west pillar from the plaza", new Vector3(2.65f, PlazaTop, 6.4f), Vector3.back, 3f, Expect.Blocked),
            ("arch east pillar from the quay", new Vector3(7.85f, 0f, 2.6f), Vector3.forward, 4f, Expect.Blocked),
            ("workshop front", new Vector3(13.5f, 0f, 4.5f), Vector3.forward, 5f, Expect.Blocked),
            ("quay fence west", new Vector3(9.3f, 0f, -2f), Vector3.back, 4f, Expect.Blocked),
            ("quay fence east", new Vector3(15.7f, 0f, -2f), Vector3.back, 4f, Expect.Blocked),
            ("engine", new Vector3(17.1f, 0f, -0.4f), Vector3.forward, 3f, Expect.Blocked),

            ("pier end", new Vector3(12.25f, 0f, -10.5f), Vector3.back, 4f, Expect.Blocked),
            ("pier west side", new Vector3(12.25f, 0f, -8f), Vector3.left, 3f, Expect.Blocked),
            ("pier east side", new Vector3(12.25f, 0f, -8f), Vector3.right, 3f, Expect.Blocked),
            ("quay east edge", new Vector3(16f, 0f, 3f), Vector3.right, 4f, Expect.Blocked),
            ("quay north-east corner", new Vector3(17.4f, 0f, 5.5f), Vector3.forward, 4f, Expect.Blocked),
            ("quay west, north of the stair foot", new Vector3(8.6f, 0f, 5.5f), Vector3.left, 3f, Expect.Blocked),
            ("quay west, south of the stair foot", new Vector3(8.6f, 0f, -3f), Vector3.left, 3f, Expect.Blocked),
            ("quay south gap, west of the pier", new Vector3(7.75f, 0f, -3f), Vector3.back, 3f, Expect.Blocked),
            ("quay south gap, east of the pier", new Vector3(17.85f, 0f, -3f), Vector3.back, 3f, Expect.Blocked),
            ("plaza east drop, north of the stairs", new Vector3(1.5f, PlazaTop, 6.3f), Vector3.right, 3f, Expect.Blocked),
            ("plaza east drop, south of the stairs", new Vector3(1.5f, PlazaTop, -2.8f), Vector3.right, 3f, Expect.Blocked),
            ("plaza south-east corner", new Vector3(2.3f, PlazaTop, -3.2f), new Vector3(1f, 0f, -1f).normalized, 3f, Expect.Blocked),
            ("stair north side", new Vector3(5.25f, 1.2f, 2.6f), Vector3.forward, 3f, Expect.Blocked),
            ("stair south side", new Vector3(5.25f, 1.2f, -0.6f), Vector3.back, 3f, Expect.Blocked),
            ("plaza north-west corner", new Vector3(-15f, PlazaTop, 6.2f), Vector3.forward, 3f, Expect.Blocked),
        };

        [UnityTest]
        public IEnumerator BarriersHoldAndEdgesAreReported()
        {
            var log = new StringBuilder("## Probes\n\n| probe | expected | result | travelled m | final position | lowest y |\n|---|---|---|---|---|---|\n");
            var failures = new List<string>();

            foreach (var (label, start, dir, distance, expect) in Probes)
            {
                yield return Settle(start);
                var origin = _mira.position;
                float startY = origin.y;
                var push = Push(dir, distance);
                var flat = _mira.position - origin;
                flat.y = 0f;
                float travelled = flat.magnitude;
                bool fell = push.minY < startY - 0.5f;
                bool held = !fell && travelled < distance * 0.75f;

                string result = fell ? $"FELL to y {push.minY:0.00}" : held ? "held" : "walked through";
                log.AppendLine($"| {label} | {expect} | {result} | {travelled:0.00} | {Fmt(_mira.position)} | {push.minY:0.00} |");

                if (expect == Expect.Blocked && !held)
                    failures.Add($"{label}: expected a barrier but Mira {result} ({travelled:0.00} m from {Fmt(origin)})");
                yield return null;
            }

            log.AppendLine().AppendLine(IntrusionSection());
            WriteReport("harbor-walk-probes", log.ToString());
            Assert.That(failures, Is.Empty, string.Join("\n", failures));
            Assert.That(_intrusions, Is.Empty, "Mira's capsule overlapped geometry:\n" + string.Join("\n", _intrusions.Distinct()));
        }

        // ------------------------------------------------------------------ simulation

        private struct Leg
        {
            public bool reached;
            public float time;
            public float minY;
            public string reason;
        }

        private IEnumerator Settle(Vector3 at)
        {
            _body.enabled = false;
            _mira.position = at + Vector3.up * 0.05f;
            _body.enabled = true;
            Physics.SyncTransforms();
            _verticalSpeed = 0f;
            for (int i = 0; i < 30; i++) Step(Vector3.zero);
            yield return null;
        }

        private Leg WalkTo(Vector3 target, float timeout)
        {
            var leg = new Leg { minY = _mira.position.y };
            var lastProgressAt = _mira.position;
            float sinceProgress = 0f;

            while (leg.time < timeout)
            {
                var to = target - _mira.position;
                to.y = 0f;
                if (to.magnitude < 0.35f)
                {
                    leg.reached = true;
                    return leg;
                }

                Step(to.normalized);
                leg.time += Dt;
                leg.minY = Mathf.Min(leg.minY, _mira.position.y);

                sinceProgress += Dt;
                if (sinceProgress >= 1f)
                {
                    var moved = _mira.position - lastProgressAt;
                    moved.y = 0f;
                    if (moved.magnitude < 0.15f)
                    {
                        leg.reason = "stuck against " + Blocker(to.normalized);
                        return leg;
                    }
                    lastProgressAt = _mira.position;
                    sinceProgress = 0f;
                }
            }

            leg.reason = "timed out";
            return leg;
        }

        private Leg Push(Vector3 dir, float distance)
        {
            var leg = new Leg { minY = _mira.position.y };
            float duration = distance / Movement.WalkSpeed + 0.75f;
            while (leg.time < duration)
            {
                Step(dir);
                leg.time += Dt;
                leg.minY = Mathf.Min(leg.minY, _mira.position.y);
                if (_mira.position.y < WaterLevel - 2f) break;
            }
            return leg;
        }

        /// <summary>One frame of MiraController's movement: walk speed, the same gravity and ground stick.</summary>
        private void Step(Vector3 dir)
        {
            _verticalSpeed = _body.isGrounded ? -2f : _verticalSpeed - 20f * Dt;
            var move = dir * Movement.WalkSpeed;
            _body.Move(new Vector3(move.x, _verticalSpeed, move.z) * Dt);
            _trail.Add(_mira.position);
            CheckIntrusion();
        }

        private void CheckIntrusion()
        {
            float r = _body.radius - _body.skinWidth - 0.02f;
            var basePos = _mira.position + _body.center;
            float half = Mathf.Max(0f, _body.height / 2f - _body.radius);
            var a = basePos + Vector3.up * half;
            var b = basePos - Vector3.up * half;
            foreach (var hit in Physics.OverlapCapsule(a, b, r, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit == _body || hit.transform.IsChildOf(_mira)) continue;
                _intrusions.Add($"{PathOf(hit.transform)} at {Fmt(_mira.position)}");
            }
        }

        private string Blocker(Vector3 dir)
        {
            var origin = _mira.position + _body.center;
            return Physics.SphereCast(origin, _body.radius * 0.9f, dir, out var hit, 1f, ~0, QueryTriggerInteraction.Ignore)
                && !hit.transform.IsChildOf(_mira)
                ? PathOf(hit.transform)
                : "nothing found ahead (likely a step or lip too tall)";
        }

        // ------------------------------------------------------------------ reporting

        private string IntrusionSection()
        {
            var unique = _intrusions.Distinct().Take(40).ToList();
            return unique.Count == 0
                ? "No capsule overlaps with level geometry."
                : "### Capsule overlaps\n\n" + string.Join("\n", unique.Select(s => "- " + s));
        }

        private void WriteReport(string name, string markdown)
        {
            Directory.CreateDirectory(ReportDir);
            File.WriteAllText(Path.Combine(ReportDir, name + ".md"), markdown);
            var csv = new StringBuilder("x,y,z\n");
            for (int i = 0; i < _trail.Count; i += 3)
                csv.AppendLine($"{_trail[i].x:0.###},{_trail[i].y:0.###},{_trail[i].z:0.###}");
            File.WriteAllText(Path.Combine(ReportDir, name + ".csv"), csv.ToString());
            Debug.Log($"[HarborWalk] {name}\n{markdown}");
        }

        private static string PathOf(Transform t) => t.parent != null ? $"{t.parent.name}/{t.name}" : t.name;

        private static string Fmt(Vector3 v) => $"({v.x:0.00}, {v.y:0.00}, {v.z:0.00})";
    }
}
