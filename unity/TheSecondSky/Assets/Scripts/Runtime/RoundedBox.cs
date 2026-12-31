using System.Collections.Generic;
using UnityEngine;

namespace SecondSky
{
    /// <summary>Generates boxes with rounded (bevelled) edges for the stylized production tier.</summary>
    public static class RoundedBox
    {
        public static Mesh Build(Vector3 size, float radius, int segments = 3)
        {
            Vector3 half = size * 0.5f;
            radius = Mathf.Clamp(radius, 0f, Mathf.Min(half.x, half.y, half.z) * 0.95f);
            if (radius < 1e-4f) segments = 0;

            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();

            for (int axis = 0; axis < 3; axis++)
            for (int sign = -1; sign <= 1; sign += 2)
            {
                int u = (axis + 1) % 3, v = (axis + 2) % 3;
                float[] us = Stops(half[u], radius, segments);
                float[] vs = Stops(half[v], radius, segments);
                int start = vertices.Count;
                foreach (float b in vs)
                foreach (float a in us)
                {
                    var p = Vector3.zero;
                    p[axis] = sign * half[axis];
                    p[u] = a;
                    p[v] = b;
                    var inner = new Vector3(
                        Mathf.Clamp(p.x, -half.x + radius, half.x - radius),
                        Mathf.Clamp(p.y, -half.y + radius, half.y - radius),
                        Mathf.Clamp(p.z, -half.z + radius, half.z - radius));
                    Vector3 offset = p - inner;
                    Vector3 normal = offset.sqrMagnitude > 1e-10f ? offset.normalized : Vector3.zero;
                    if (normal == Vector3.zero) normal[axis] = sign;
                    vertices.Add(inner + normal * radius);
                    normals.Add(normal);
                    uvs.Add(new Vector2(a + half[u], b + half[v]));
                }

                int width = us.Length;
                for (int j = 0; j < vs.Length - 1; j++)
                for (int i = 0; i < width - 1; i++)
                {
                    int i0 = start + j * width + i, i1 = i0 + 1, i2 = i0 + width, i3 = i2 + 1;
                    AddOutward(vertices, normals, triangles, i0, i2, i1);
                    AddOutward(vertices, normals, triangles, i1, i2, i3);
                }
            }

            var mesh = new Mesh { name = $"RoundedBox_{size.x:0.##}x{size.y:0.##}x{size.z:0.##}_r{radius:0.###}" };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            return mesh;
        }

        /// <summary>
        /// Unity treats clockwise triangles as front faces, which makes Cross(b - a, c - a) the visible side.
        /// Emits the triangle so that side agrees with the outward vertex normals, and drops slivers that
        /// collapse where bevel rows meet at a corner.
        /// </summary>
        private static void AddOutward(List<Vector3> v, List<Vector3> n, List<int> tris, int a, int b, int c)
        {
            Vector3 cross = Vector3.Cross(v[b] - v[a], v[c] - v[a]);
            if (cross.sqrMagnitude < 1e-14f) return;
            Vector3 outward = n[a] + n[b] + n[c];
            if (Vector3.Dot(cross, outward) >= 0f) tris.AddRange(new[] { a, b, c });
            else tris.AddRange(new[] { a, c, b });
        }

        private static float[] Stops(float half, float radius, int segments)
        {
            float inner = half - radius;
            if (segments == 0) return new[] { -half, half };
            var stops = new List<float>();
            for (int k = 0; k <= segments; k++)
                stops.Add(-inner - radius * Mathf.Cos(k * Mathf.PI * 0.5f / segments));
            for (int k = 0; k <= segments; k++)
            {
                float s = inner + radius * Mathf.Sin(k * Mathf.PI * 0.5f / segments);
                if (s - stops[^1] > 1e-5f) stops.Add(s);
            }
            return stops.ToArray();
        }
    }
}
