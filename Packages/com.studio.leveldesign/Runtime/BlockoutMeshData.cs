using System;
using System.Collections.Generic;
using UnityEngine;

namespace Studio.Runtime.LevelDesign
{
    /// <summary>
    /// Vertices, normals and triangles of a generated piece. Faces are added with the outward normal they should have,
    /// and the winding is fixed to match it, so shapes never come out inside-out.
    /// </summary>
    public sealed class BlockoutMeshData
    {
        public List<Vector3> Vertices { get; } = new List<Vector3>();

        public List<Vector3> Normals { get; } = new List<Vector3>();

        public List<int> Triangles { get; } = new List<int>();

        /// <summary>Adds a flat triangle that faces <paramref name="outward"/>.</summary>
        public void AddTriangle(Vector3 a, Vector3 b, Vector3 c, Vector3 outward)
        {
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), outward) < 0f)
            {
                var swap = b;
                b = c;
                c = swap;
            }

            var normal = outward.normalized;
            var start = Vertices.Count;
            Vertices.Add(a);
            Vertices.Add(b);
            Vertices.Add(c);
            Normals.Add(normal);
            Normals.Add(normal);
            Normals.Add(normal);
            Triangles.Add(start);
            Triangles.Add(start + 1);
            Triangles.Add(start + 2);
        }

        /// <summary>Adds a flat quad whose corners go around the face in order, facing <paramref name="outward"/>.</summary>
        public void AddQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward)
        {
            AddTriangle(a, b, c, outward);
            AddTriangle(a, c, d, outward);
        }

        /// <summary>Adds a quad with one normal per corner, for curved surfaces. The winding follows the normals.</summary>
        public void AddSmoothQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 na, Vector3 nb, Vector3 nc, Vector3 nd)
        {
            var average = na + nb + nc + nd;
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), average) < 0f)
            {
                var swapPosition = b;
                b = d;
                d = swapPosition;
                var swapNormal = nb;
                nb = nd;
                nd = swapNormal;
            }

            var start = Vertices.Count;
            Vertices.Add(a);
            Vertices.Add(b);
            Vertices.Add(c);
            Vertices.Add(d);
            Normals.Add(na.normalized);
            Normals.Add(nb.normalized);
            Normals.Add(nc.normalized);
            Normals.Add(nd.normalized);
            Triangles.Add(start);
            Triangles.Add(start + 1);
            Triangles.Add(start + 2);
            Triangles.Add(start);
            Triangles.Add(start + 2);
            Triangles.Add(start + 3);
        }

        /// <summary>Adds the six faces of an axis-aligned box.</summary>
        public void AddBox(Vector3 min, Vector3 max)
        {
            var a = new Vector3(min.x, min.y, min.z);
            var b = new Vector3(max.x, min.y, min.z);
            var c = new Vector3(max.x, max.y, min.z);
            var d = new Vector3(min.x, max.y, min.z);
            var e = new Vector3(min.x, min.y, max.z);
            var f = new Vector3(max.x, min.y, max.z);
            var g = new Vector3(max.x, max.y, max.z);
            var h = new Vector3(min.x, max.y, max.z);

            AddQuad(a, d, c, b, Vector3.back);
            AddQuad(e, f, g, h, Vector3.forward);
            AddQuad(a, e, h, d, Vector3.left);
            AddQuad(b, c, g, f, Vector3.right);
            AddQuad(d, h, g, c, Vector3.up);
            AddQuad(a, b, f, e, Vector3.down);
        }

        /// <summary>
        /// Volume enclosed by the surface, from the signed volumes of its triangles. It is positive when every face
        /// points outwards, which makes it a cheap check of the winding.
        /// </summary>
        public float SignedVolume()
        {
            var volume = 0f;
            for (var i = 0; i + 2 < Triangles.Count; i += 3)
            {
                var a = Vertices[Triangles[i]];
                var b = Vertices[Triangles[i + 1]];
                var c = Vertices[Triangles[i + 2]];
                volume += Vector3.Dot(a, Vector3.Cross(b, c)) / 6f;
            }

            return volume;
        }

        public Bounds ComputeBounds()
        {
            if (Vertices.Count == 0)
            {
                return new Bounds(Vector3.zero, Vector3.zero);
            }

            var bounds = new Bounds(Vertices[0], Vector3.zero);
            for (var i = 1; i < Vertices.Count; i++)
            {
                bounds.Encapsulate(Vertices[i]);
            }

            return bounds;
        }

        /// <summary>Replaces the contents of the mesh with this data.</summary>
        public void ApplyTo(Mesh mesh)
        {
            if (mesh == null)
            {
                throw new ArgumentNullException(nameof(mesh));
            }

            mesh.Clear();
            mesh.SetVertices(Vertices);
            mesh.SetNormals(Normals);
            mesh.SetTriangles(Triangles, 0);
            mesh.RecalculateBounds();
        }
    }
}
