using RubiksCubeTrainer.Core;
using UnityEngine;

namespace RubiksCubeTrainer.Runtime
{
    /// <summary>
    /// Procedural 3D curved arc + arrowhead indicator derived from the exact
    /// MoveDefinitions axis, layer, and quarter-turn sign as CubeView.
    /// Uses an explicit URP unlit material asset (zero runtime Shader.Find).
    /// </summary>
    public sealed class TurnArrowView : MonoBehaviour
    {
        private MeshFilter _meshFilter;
        private MeshRenderer _meshRenderer;
        private Mesh _mesh;

        public void Initialize(Material arrowMaterial)
        {
            if (_meshFilter == null)
            {
                _meshFilter = gameObject.AddComponent<MeshFilter>();
            }
            if (_meshRenderer == null)
            {
                _meshRenderer = gameObject.AddComponent<MeshRenderer>();
            }
            _meshRenderer.sharedMaterial = arrowMaterial;
            _meshRenderer.enabled = false;
        }

        public void ShowMove(MoveToken move)
        {
            if (_meshRenderer == null)
            {
                return;
            }

            RebuildArrowMesh(move);
            _meshRenderer.enabled = true;
        }

        public void Hide()
        {
            if (_meshRenderer != null)
            {
                _meshRenderer.enabled = false;
            }
        }

        private void RebuildArrowMesh(MoveToken move)
        {
            if (_mesh != null)
            {
                if (Application.isPlaying) Destroy(_mesh);
                else DestroyImmediate(_mesh);
                _mesh = null;
            }

            MoveSpec spec = MoveDefinitions.GetSpec(move.Base);
            Vector3 axis = CubeView.ToUnityVector(spec.Axis).normalized;

            // Choose orthonormal tangent basis (u, v) in the plane perpendicular to axis
            // so that Cross(axis, u) points in the exact CW direction of Int3.RotateCw90.
            Vector3 reference = Mathf.Abs(axis.y) < 0.9f ? Vector3.up : Vector3.forward;
            Vector3 u = Vector3.Cross(reference, axis).normalized;
            Vector3 v = Vector3.Cross(axis, u).normalized;

            float radius = spec.Kind == MoveKind.Rotation ? 2.15f : 1.85f;
            float layerOffset = (spec.MinLayer + spec.MaxLayer) * 0.5f;
            Vector3 center = axis * layerOffset;

            float direction = move.QuarterTurns == 3 ? -1f : 1f;
            float sweepRad = (move.QuarterTurns == 2 ? 150f : 95f) * Mathf.Deg2Rad * direction;
            float startRad = -sweepRad * 0.5f;

            const int segments = 18;
            const float halfWidth = 0.09f;
            var verts = new Vector3[(segments + 1) * 2 + 3];
            var tris = new int[segments * 6 + 3];

            for (int i = 0; i <= segments; i++)
            {
                float t = (float)i / segments;
                float angle = startRad + sweepRad * t;
                Vector3 radial = u * Mathf.Cos(angle) + v * Mathf.Sin(angle);
                Vector3 p = center + radial * radius;
                Vector3 side = radial * halfWidth;

                verts[i * 2 + 0] = p - side;
                verts[i * 2 + 1] = p + side;

                if (i < segments)
                {
                    int vi = i * 2;
                    int ti = i * 6;
                    if (direction > 0f)
                    {
                        tris[ti + 0] = vi + 0;
                        tris[ti + 1] = vi + 1;
                        tris[ti + 2] = vi + 2;
                        tris[ti + 3] = vi + 1;
                        tris[ti + 4] = vi + 3;
                        tris[ti + 5] = vi + 2;
                    }
                    else
                    {
                        tris[ti + 0] = vi + 0;
                        tris[ti + 1] = vi + 2;
                        tris[ti + 2] = vi + 1;
                        tris[ti + 3] = vi + 1;
                        tris[ti + 4] = vi + 2;
                        tris[ti + 5] = vi + 3;
                    }
                }
            }

            // Arrowhead triangle at arc end pointing along the tangent direction.
            float endAngle = startRad + sweepRad;
            Vector3 endRadial = u * Mathf.Cos(endAngle) + v * Mathf.Sin(endAngle);
            Vector3 endTangent = (-u * Mathf.Sin(endAngle) + v * Mathf.Cos(endAngle)) * direction;
            Vector3 headBase = center + endRadial * radius;

            int hb = (segments + 1) * 2;
            verts[hb + 0] = headBase - endRadial * 0.24f;
            verts[hb + 1] = headBase + endRadial * 0.24f;
            verts[hb + 2] = headBase + endTangent * 0.36f;

            int headTri = segments * 6;
            if (direction > 0f)
            {
                tris[headTri + 0] = hb + 0;
                tris[headTri + 1] = hb + 1;
                tris[headTri + 2] = hb + 2;
            }
            else
            {
                tris[headTri + 0] = hb + 0;
                tris[headTri + 1] = hb + 2;
                tris[headTri + 2] = hb + 1;
            }

            _mesh = new Mesh { name = $"TurnArrow_{move.ToNotation()}" };
            _mesh.vertices = verts;
            _mesh.triangles = tris;
            _mesh.RecalculateNormals();
            _mesh.RecalculateBounds();
            _meshFilter.sharedMesh = _mesh;
        }

        private void OnDestroy()
        {
            if (_mesh != null)
            {
                if (Application.isPlaying) Destroy(_mesh);
                else DestroyImmediate(_mesh);
                _mesh = null;
            }
        }
    }
}
