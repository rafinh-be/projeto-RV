using System.Collections.Generic;
using UnityEngine;

namespace Drumset
{
    /// <summary>Pure geometry: builds the meshes for drum hoops and cymbals.</summary>
    public static class MeshFactory
    {
        /// <summary>
        /// A surface of revolution about the Y axis. Each profile point is (radius, height). Walk a closed
        /// profile clockwise in the (radius right, height up) plane for outward-facing triangles.
        /// segments below 3 is raised to 3. A null profile or fewer than two points gives an empty mesh.
        /// </summary>
        public static Mesh Lathe(IList<Vector2> profile, int segments)
        {
            var mesh = new Mesh { name = "Lathe" };
            if (profile == null || profile.Count < 2) return mesh;

            segments = Mathf.Max(3, segments);
            int rows = profile.Count;
            int columns = segments + 1;

            var vertices = new Vector3[rows * columns];
            var uvs = new Vector2[rows * columns];
            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < columns; c++)
                {
                    float angle = 2f * Mathf.PI * c / segments;
                    int index = r * columns + c;
                    vertices[index] = new Vector3(
                        profile[r].x * Mathf.Cos(angle), profile[r].y, profile[r].x * Mathf.Sin(angle));
                    uvs[index] = new Vector2(c / (float)segments, r / (float)(rows - 1));
                }
            }

            var triangles = new int[(rows - 1) * segments * 6];
            int t = 0;
            for (int r = 0; r < rows - 1; r++)
            {
                for (int c = 0; c < segments; c++)
                {
                    int a = r * columns + c;
                    int b = a + 1;
                    int d = (r + 1) * columns + c;
                    int e = d + 1;
                    triangles[t++] = a; triangles[t++] = b; triangles[t++] = d;
                    triangles[t++] = b; triangles[t++] = e; triangles[t++] = d;
                }
            }

            mesh.vertices = vertices;
            mesh.uv = uvs;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>
        /// A flat disc facing +Y with planar texture coordinates (the texture's centre is the disc's centre).
        /// segments below 3 is raised to 3.
        /// </summary>
        public static Mesh Disc(float radius, int segments = 48)
        {
            segments = Mathf.Max(3, segments);

            var vertices = new Vector3[segments + 1];
            var normals = new Vector3[segments + 1];
            var uvs = new Vector2[segments + 1];
            vertices[0] = Vector3.zero;
            normals[0] = Vector3.up;
            uvs[0] = new Vector2(0.5f, 0.5f);

            for (int i = 0; i < segments; i++)
            {
                float angle = 2f * Mathf.PI * i / segments;
                float x = Mathf.Cos(angle);
                float z = Mathf.Sin(angle);
                vertices[i + 1] = new Vector3(x * radius, 0f, z * radius);
                normals[i + 1] = Vector3.up;
                uvs[i + 1] = new Vector2(0.5f + 0.5f * x, 0.5f + 0.5f * z);
            }

            var triangles = new int[segments * 3];
            for (int i = 0; i < segments; i++)
            {
                int current = i + 1;
                int next = (i + 1) % segments + 1;
                triangles[i * 3] = 0;
                triangles[i * 3 + 1] = next;
                triangles[i * 3 + 2] = current;
            }

            var mesh = new Mesh { name = "Disc" };
            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.uv = uvs;
            mesh.triangles = triangles;
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>A flat ring (a drum hoop): inside and outside radius, height from y = 0 up.</summary>
        public static Mesh Ring(float innerRadius, float outerRadius, float height, int segments = 32)
        {
            var profile = new[]
            {
                new Vector2(innerRadius, height),
                new Vector2(outerRadius, height),
                new Vector2(outerRadius, 0f),
                new Vector2(innerRadius, 0f),
                new Vector2(innerRadius, height)
            };
            Mesh mesh = Lathe(profile, segments);
            mesh.name = "Ring";
            return mesh;
        }

        /// <summary>
        /// A cymbal: a bell dome in the middle and a bow that droops toward the edge, with real thickness.
        /// The centre top is at y = bellHeight; the edge's underside is at y = -(droop + thickness).
        /// </summary>
        public static Mesh Cymbal(
            float radius, float bellRadius, float bellHeight, float droop, float thickness, int segments = 32)
        {
            var profile = new[]
            {
                // over the top, from the centre out to the edge
                new Vector2(0f, bellHeight),
                new Vector2(bellRadius * 0.5f, bellHeight * 0.85f),
                new Vector2(bellRadius, bellHeight * 0.4f),
                new Vector2(bellRadius * 1.25f, 0f),
                new Vector2(radius * 0.6f, -droop * 0.3f),
                new Vector2(radius, -droop),
                // the thickness at the edge, then back under the cymbal to the centre
                new Vector2(radius, -droop - thickness),
                new Vector2(radius * 0.6f, -droop * 0.3f - thickness),
                new Vector2(bellRadius * 1.25f, -thickness),
                new Vector2(bellRadius, bellHeight * 0.4f - thickness),
                new Vector2(bellRadius * 0.5f, bellHeight * 0.85f - thickness),
                new Vector2(0f, bellHeight - thickness)
            };
            Mesh mesh = Lathe(profile, segments);
            mesh.name = "Cymbal";
            return mesh;
        }
    }
}
