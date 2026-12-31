using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace SecondSky.Tests
{
    public sealed class RoundedBoxTests
    {
        private static readonly object[] Cases =
        {
            new object[] { new Vector3(1f, 1f, 1f), 0.1f, 3 },
            new object[] { new Vector3(19f, 3.8f, 11f), 0.15f, 3 },
            new object[] { new Vector3(1.11f, 0.08f, 1.11f), 0.03f, 2 },
            new object[] { new Vector3(0.1f, 0.1f, 12.4f), 0.03f, 2 },
            new object[] { new Vector3(2f, 0.5f, 0.3f), 0f, 3 },
            new object[] { new Vector3(0.4f, 0.4f, 0.4f), 0.2f, 4 },
            new object[] { new Vector3(3.6f, 1.1f, 1.3f), 0.06f, 3 },
        };

        private static readonly Vector3Int[] Faces =
        {
            Vector3Int.right, Vector3Int.left, Vector3Int.up, Vector3Int.down,
            new(0, 0, 1), new(0, 0, -1),
        };

        [TestCaseSource(nameof(Cases))]
        public void AllTrianglesFaceOutward(Vector3 size, float radius, int segments)
        {
            var report = MeshValidation.Check(RoundedBox.Build(size, radius, segments), Vector3.zero);
            Assert.That(report.triangles, Is.GreaterThan(0));
            Assert.That(report.inward, Is.Zero, report.ToString());
        }

        [TestCaseSource(nameof(Cases))]
        public void IndicesAreValidAndTrianglesNonDegenerate(Vector3 size, float radius, int segments)
        {
            var report = MeshValidation.Check(RoundedBox.Build(size, radius, segments));
            Assert.That(report.badIndices, Is.Zero, report.ToString());
            Assert.That(report.degenerate, Is.Zero, report.ToString());
        }

        [TestCaseSource(nameof(Cases))]
        public void VertexNormalsAgreeWithWinding(Vector3 size, float radius, int segments)
        {
            var mesh = RoundedBox.Build(size, radius, segments);
            var report = MeshValidation.Check(mesh);
            Assert.That(report.normalMismatch, Is.Zero, report.ToString());
            foreach (var n in mesh.normals) Assert.That(n.magnitude, Is.EqualTo(1f).Within(1e-4f));
        }

        [TestCaseSource(nameof(Cases))]
        public void BoundsMatchRequestedSize(Vector3 size, float radius, int segments)
        {
            var bounds = RoundedBox.Build(size, radius, segments).bounds;
            Assert.That(Vector3.Distance(bounds.center, Vector3.zero), Is.LessThan(1e-4f));
            Assert.That(Vector3.Distance(bounds.size, size), Is.LessThan(1e-4f), $"{bounds.size} vs {size}");
        }

        [TestCaseSource(nameof(Cases))]
        public void EachOfSixFacesIsClosedAndOutward(Vector3 size, float radius, int segments)
        {
            var mesh = RoundedBox.Build(size, radius, segments);
            var report = MeshValidation.Check(mesh, Vector3.zero);
            float r = Mathf.Clamp(radius, 0f, Mathf.Min(size.x, size.y, size.z) * 0.5f * 0.95f);
            foreach (var face in Faces)
            {
                int axis = face.x != 0 ? 0 : face.y != 0 ? 1 : 2;
                int u = (axis + 1) % 3, v = (axis + 2) % 3;
                float expected = (size[u] - 2f * r) * (size[v] - 2f * r);
                Assert.That(report.areaByFace.TryGetValue(face, out float area), Is.True, $"face {face} missing");
                Assert.That(area, Is.EqualTo(expected).Within(expected * 1e-3f + 1e-5f), $"face {face} flat area");

                // A ray fired at the face centre from outside must hit a front face.
                var origin = (Vector3)face * (size[axis] + 1f);
                Assert.That(FrontFaceHit(mesh, origin, -(Vector3)face), Is.True, $"face {face} not visible from outside");
            }
        }

        [Test]
        public void ClosedSurfaceHasEveryEdgeSharedTwice()
        {
            var mesh = RoundedBox.Build(new Vector3(2f, 1f, 1.5f), 0.1f, 3);
            var weld = new Dictionary<Vector3Int, int>();
            int Key(Vector3 p)
            {
                var k = Vector3Int.RoundToInt(p * 10000f);
                if (!weld.TryGetValue(k, out int id)) weld[k] = id = weld.Count;
                return id;
            }
            var edges = new Dictionary<(int, int), int>();
            var v = mesh.vertices;
            var t = mesh.triangles;
            for (int i = 0; i < t.Length; i += 3)
            for (int e = 0; e < 3; e++)
            {
                int a = Key(v[t[i + e]]), b = Key(v[t[i + (e + 1) % 3]]);
                var key = a < b ? (a, b) : (b, a);
                edges[key] = edges.TryGetValue(key, out int c) ? c + 1 : 1;
            }
            foreach (var pair in edges) Assert.That(pair.Value, Is.EqualTo(2), $"open edge {pair.Key}");
        }

        [Test]
        public void OriginalAlgorithmProducedInwardFacingTriangles()
        {
            var mesh = LegacyBuild(new Vector3(2f, 1f, 1.5f), 0.1f, 3);
            var report = MeshValidation.Check(mesh, Vector3.zero);
            Assert.That(report.inward, Is.EqualTo(report.triangles), "the phase-1 winding faced every triangle inward");
        }

        private static bool FrontFaceHit(Mesh mesh, Vector3 origin, Vector3 dir)
        {
            var v = mesh.vertices;
            var t = mesh.triangles;
            for (int i = 0; i < t.Length; i += 3)
            {
                Vector3 a = v[t[i]], b = v[t[i + 1]], c = v[t[i + 2]];
                Vector3 n = Vector3.Cross(b - a, c - a);
                if (Vector3.Dot(n, dir) >= 0f) continue;
                float d = Vector3.Dot(a - origin, n) / Vector3.Dot(dir, n);
                if (d <= 0f) continue;
                Vector3 p = origin + dir * d;
                if (Vector3.Dot(Vector3.Cross(b - a, p - a), n) >= 0f &&
                    Vector3.Dot(Vector3.Cross(c - b, p - b), n) >= 0f &&
                    Vector3.Dot(Vector3.Cross(a - c, p - c), n) >= 0f) return true;
            }
            return false;
        }

        /// <summary>The phase-1 RoundedBox triangulation, kept verbatim to document the defect.</summary>
        private static Mesh LegacyBuild(Vector3 size, float radius, int segments)
        {
            Vector3 half = size * 0.5f;
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            for (int axis = 0; axis < 3; axis++)
            for (int sign = -1; sign <= 1; sign += 2)
            {
                int u = (axis + 1) % 3, v = (axis + 2) % 3;
                float[] us = Stops(half[u], radius, segments), vs = Stops(half[v], radius, segments);
                int start = vertices.Count;
                foreach (float b in vs)
                foreach (float a in us)
                {
                    var p = Vector3.zero;
                    p[axis] = sign * half[axis];
                    p[u] = a;
                    p[v] = b;
                    var inner = new Vector3(Mathf.Clamp(p.x, -half.x + radius, half.x - radius),
                        Mathf.Clamp(p.y, -half.y + radius, half.y - radius), Mathf.Clamp(p.z, -half.z + radius, half.z - radius));
                    Vector3 offset = p - inner;
                    Vector3 normal = offset.sqrMagnitude > 1e-8f ? offset.normalized : Vector3.zero;
                    if (normal == Vector3.zero) normal[axis] = sign;
                    vertices.Add(inner + normal * radius);
                }
                int width = us.Length;
                var faceNormal = Vector3.zero;
                faceNormal[axis] = sign;
                for (int j = 0; j < vs.Length - 1; j++)
                for (int i = 0; i < width - 1; i++)
                {
                    int i0 = start + j * width + i, i1 = i0 + 1, i2 = i0 + width, i3 = i2 + 1;
                    Vector3 n = Vector3.Cross(vertices[i1] - vertices[i0], vertices[i2] - vertices[i0]);
                    bool flip = Vector3.Dot(n, faceNormal) < 0f;
                    if (flip) triangles.AddRange(new[] { i0, i1, i2, i1, i3, i2 });
                    else triangles.AddRange(new[] { i0, i2, i1, i1, i2, i3 });
                }
            }
            var mesh = new Mesh();
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            return mesh;

            static float[] Stops(float h, float r, int s)
            {
                var stops = new List<float>();
                float inner = h - r;
                for (int k = 0; k <= s; k++) stops.Add(-inner - r * Mathf.Cos(k * Mathf.PI * 0.5f / s));
                for (int k = 0; k <= s; k++) stops.Add(inner + r * Mathf.Sin(k * Mathf.PI * 0.5f / s));
                return stops.ToArray();
            }
        }
    }
}
