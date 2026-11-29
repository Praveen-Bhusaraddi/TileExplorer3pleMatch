using System.Collections.Generic;
using UnityEngine;

namespace TileExplorer.Editor
{
    /// <summary>
    /// Generates a watertight, beveled 3D tile mesh asset suitable for mobile URP rendering.
    /// </summary>
    public static class MilestoneOneMeshGenerator
    {
        public static Mesh CreateBeveledBoxMesh(
            string meshName,
            Vector3 size,
            float bevelRadius,
            int bevelSteps = 3)
        {
            Vector3 half = size * 0.5f;
            float maxRadius = Mathf.Min(half.x, Mathf.Min(half.y, half.z)) * 0.48f;
            float radius = Mathf.Clamp(bevelRadius, 0.002f, maxRadius);
            Vector3 innerHalf = half - Vector3.one * radius;
            int steps = Mathf.Max(1, bevelSteps);

            float[] xStops = BuildAxisStops(innerHalf.x, half.x, steps);
            float[] yStops = BuildAxisStops(innerHalf.y, half.y, steps);
            float[] zStops = BuildAxisStops(innerHalf.z, half.z, steps);

            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();

            // +Y (top), -Y (bottom), +Z (front/north), -Z (back/south), +X (right), -X (left)
            AddFace(vertices, normals, uvs, triangles, xStops, zStops, half.y, innerHalf, radius, Vector3.up, (a, b, c) => new Vector3(a, c, b));
            AddFace(vertices, normals, uvs, triangles, xStops, zStops, -half.y, innerHalf, radius, Vector3.down, (a, b, c) => new Vector3(a, c, b));
            AddFace(vertices, normals, uvs, triangles, xStops, yStops, half.z, innerHalf, radius, Vector3.forward, (a, b, c) => new Vector3(a, b, c));
            AddFace(vertices, normals, uvs, triangles, xStops, yStops, -half.z, innerHalf, radius, Vector3.back, (a, b, c) => new Vector3(a, b, c));
            AddFace(vertices, normals, uvs, triangles, zStops, yStops, half.x, innerHalf, radius, Vector3.right, (a, b, c) => new Vector3(c, b, a));
            AddFace(vertices, normals, uvs, triangles, zStops, yStops, -half.x, innerHalf, radius, Vector3.left, (a, b, c) => new Vector3(c, b, a));

            var mesh = new Mesh
            {
                name = meshName
            };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        private static float[] BuildAxisStops(float innerHalf, float fullHalf, int bevelSteps)
        {
            var stops = new List<float>((bevelSteps + 1) * 2);
            for (int i = bevelSteps; i >= 1; i--)
            {
                float t = i / (float)bevelSteps;
                stops.Add(-Mathf.Lerp(innerHalf, fullHalf, t));
            }

            stops.Add(-innerHalf);
            stops.Add(innerHalf);

            for (int i = 1; i <= bevelSteps; i++)
            {
                float t = i / (float)bevelSteps;
                stops.Add(Mathf.Lerp(innerHalf, fullHalf, t));
            }

            return stops.ToArray();
        }

        private static void AddFace(
            List<Vector3> vertices,
            List<Vector3> normals,
            List<Vector2> uvs,
            List<int> triangles,
            float[] uCoords,
            float[] vCoords,
            float fixedCoord,
            Vector3 innerHalf,
            float radius,
            Vector3 faceNormal,
            System.Func<float, float, float, Vector3> mapPoint)
        {
            int cols = uCoords.Length;
            int rows = vCoords.Length;
            int startIndex = vertices.Count;

            float uMin = uCoords[0];
            float uSpan = Mathf.Max(0.0001f, uCoords[cols - 1] - uMin);
            float vMin = vCoords[0];
            float vSpan = Mathf.Max(0.0001f, vCoords[rows - 1] - vMin);

            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    Vector3 raw = mapPoint(uCoords[c], vCoords[r], fixedCoord);
                    Vector3 clamped = new Vector3(
                        Mathf.Clamp(raw.x, -innerHalf.x, innerHalf.x),
                        Mathf.Clamp(raw.y, -innerHalf.y, innerHalf.y),
                        Mathf.Clamp(raw.z, -innerHalf.z, innerHalf.z));

                    Vector3 delta = raw - clamped;
                    Vector3 normal = delta.sqrMagnitude > 1e-8f ? delta.normalized : faceNormal;
                    Vector3 vertex = clamped + normal * radius;

                    vertices.Add(vertex);
                    normals.Add(normal);
                    uvs.Add(new Vector2((uCoords[c] - uMin) / uSpan, (vCoords[r] - vMin) / vSpan));
                }
            }

            for (int r = 0; r < rows - 1; r++)
            {
                for (int c = 0; c < cols - 1; c++)
                {
                    int i00 = startIndex + r * cols + c;
                    int i10 = i00 + 1;
                    int i01 = i00 + cols;
                    int i11 = i01 + 1;

                    EmitOrientedTriangle(vertices, triangles, i00, i01, i11, faceNormal);
                    EmitOrientedTriangle(vertices, triangles, i00, i11, i10, faceNormal);
                }
            }
        }

        private static void EmitOrientedTriangle(
            List<Vector3> vertices,
            List<int> triangles,
            int a,
            int b,
            int c,
            Vector3 expectedOutwardNormal)
        {
            Vector3 cross = Vector3.Cross(vertices[b] - vertices[a], vertices[c] - vertices[a]);
            if (Vector3.Dot(cross, expectedOutwardNormal) >= 0f)
            {
                triangles.Add(a);
                triangles.Add(b);
                triangles.Add(c);
            }
            else
            {
                triangles.Add(a);
                triangles.Add(c);
                triangles.Add(b);
            }
        }
    }
}
