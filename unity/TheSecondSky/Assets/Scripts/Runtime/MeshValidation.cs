using System.Collections.Generic;
using UnityEngine;

namespace SecondSky
{
    /// <summary>Structural checks for generated meshes: indices, degenerate triangles, winding and normals.</summary>
    public static class MeshValidation
    {
        public sealed class Report
        {
            public string name;
            public int triangles, badIndices, degenerate, inward, normalMismatch;
            public Bounds bounds;
            public readonly Dictionary<Vector3Int, float> areaByFace = new();

            public bool Ok => badIndices == 0 && degenerate == 0 && inward == 0 && normalMismatch == 0 && triangles > 0;

            public override string ToString() =>
                $"{name}: {triangles} tris, bad indices {badIndices}, degenerate {degenerate}, inward {inward}, normal mismatch {normalMismatch}";
        }

        /// <param name="convexAbout">When set, every triangle must face away from this point (convex or star-shaped meshes).</param>
        public static Report Check(Mesh mesh, Vector3? convexAbout = null, float minArea = 1e-9f)
        {
            var report = new Report { name = mesh.name, bounds = mesh.bounds };
            var v = mesh.vertices;
            var n = mesh.normals;
            for (int s = 0; s < mesh.subMeshCount; s++)
            {
                var t = mesh.GetTriangles(s);
                for (int i = 0; i + 2 < t.Length; i += 3)
                {
                    report.triangles++;
                    int a = t[i], b = t[i + 1], c = t[i + 2];
                    if (a < 0 || b < 0 || c < 0 || a >= v.Length || b >= v.Length || c >= v.Length)
                    {
                        report.badIndices++;
                        continue;
                    }

                    Vector3 cross = Vector3.Cross(v[b] - v[a], v[c] - v[a]);
                    float area = cross.magnitude * 0.5f;
                    if (area <= minArea)
                    {
                        report.degenerate++;
                        continue;
                    }

                    Vector3 face = cross / (area * 2f);
                    Vector3 centroid = (v[a] + v[b] + v[c]) / 3f;
                    if (convexAbout.HasValue && Vector3.Dot(face, centroid - convexAbout.Value) <= 0f) report.inward++;
                    if (n.Length == v.Length && Vector3.Dot(face, n[a] + n[b] + n[c]) <= 0f) report.normalMismatch++;

                    var key = Vector3Int.RoundToInt(face * 1.0001f);
                    if (Mathf.Abs(Vector3.Dot(face, key)) > 0.9999f && key.sqrMagnitude == 1)
                        report.areaByFace[key] = report.areaByFace.TryGetValue(key, out float sum) ? sum + area : area;
                }
            }
            return report;
        }
    }
}
