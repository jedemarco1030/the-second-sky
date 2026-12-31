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
            radius = Mathf.Min(radius, half.x * 0.95f, half.y * 0.95f, half.z * 0.95f);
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
                    Vector3 normal = offset.sqrMagnitude > 1e-8f ? offset.normalized : Vector3.zero;
                    if (normal == Vector3.zero) normal[axis] = sign;
                    vertices.Add(inner + normal * radius);
                    normals.Add(normal);
                    uvs.Add(new Vector2(a + half[u], b + half[v]));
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

            var mesh = new Mesh { name = $"RoundedBox_{size.x:0.##}x{size.y:0.##}x{size.z:0.##}_r{radius:0.###}" };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            return mesh;
        }

        private static float[] Stops(float half, float radius, int segments)
        {
            var stops = new List<float>();
            float inner = half - radius;
            for (int k = 0; k <= segments; k++)
                stops.Add(-inner - radius * Mathf.Cos(k * Mathf.PI * 0.5f / segments));
            if (inner > 1e-4f)
                for (int k = 0; k <= segments; k++)
                    stops.Add(inner + radius * Mathf.Sin(k * Mathf.PI * 0.5f / segments));
            else
                for (int k = 1; k <= segments; k++)
                    stops.Add(radius * Mathf.Sin(k * Mathf.PI * 0.5f / segments));
            return stops.ToArray();
        }
    }
}
