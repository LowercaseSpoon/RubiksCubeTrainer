using RubiksCubeTrainer.Core;
using UnityEngine;

namespace RubiksCubeTrainer.Runtime
{
    /// <summary>
    /// Procedural 3D curved arc + arrowhead indicator derived from the exact
    /// MoveDefinitions axis, layer, and quarter-turn sign as CubeView.
    /// Sized strictly outside the 3x3 cube's corner radius (sqrt(1.484^2 + 1.484^2) = 2.10)
    /// so arrows never clip through cubies or stickers from any angle.
    /// Uses an explicit URP unlit double-sided material asset (zero runtime Shader.Find).
    /// </summary>
    public sealed class TurnArrowView : MonoBehaviour
    {
        public const float OuterRadius = 2.38f;
        public const float RotationRadius = 2.65f;
        public const float HalfRibbonWidth = 0.08f;
        public const float HalfArrowHeadWidth = 0.18f;
        public const float ArrowHeadLength = 0.34f;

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

            float radius = spec.Kind == MoveKind.Rotation ? RotationRadius : OuterRadius;
            float layerOffset = (spec.MinLayer + spec.MaxLayer) * 0.5f;
            Vector3 center = axis * layerOffset;

            float direction = move.QuarterTurns == 3 ? -1f : 1f;
            float sweepRad = (move.QuarterTurns == 2 ? 120f : 78f) * Mathf.Deg2Rad * direction;
            float startRad = -sweepRad * 0.5f;

            const int segments = 20;
            int headCount = move.QuarterTurns == 2 ? 2 : 1;
            var verts = new Vector3[(segments + 1) * 2 + headCount * 3];
            var tris = new int[segments * 6 + headCount * 3];

            for (int i = 0; i <= segments; i++)
            {
                float t = (float)i / segments;
                float angle = startRad + sweepRad * t;
                Vector3 radial = u * Mathf.Cos(angle) + v * Mathf.Sin(angle);
                Vector3 p = center + radial * radius;
                Vector3 side = radial * HalfRibbonWidth;

                verts[i * 2 + 0] = p - side;
                verts[i * 2 + 1] = p + side;

                if (i < segments)
                {
                    int vi = i * 2;
                    int ti = i * 6;
                    WriteQuad(tris, ti, vi, direction > 0f);
                }
            }

            // Primary arrowhead at arc end pointing along the turn tangent.
            int hb = (segments + 1) * 2;
            int ht = segments * 6;
            WriteArrowHead(verts, tris, hb, ht, center, u, v, radius, startRad + sweepRad, direction);

            // Second trailing chevron arrowhead for 180-degree double turns (U2/R2/F2/etc.).
            if (headCount == 2)
            {
                float secondAngle = startRad + sweepRad - direction * 0.14f;
                WriteArrowHead(verts, tris, hb + 3, ht + 3, center, u, v, radius, secondAngle, direction);
            }

            _mesh = new Mesh { name = $"TurnArrow_{move.ToNotation()}" };
            _mesh.vertices = verts;
            _mesh.triangles = tris;
            _mesh.RecalculateNormals();
            _mesh.RecalculateBounds();
            _meshFilter.sharedMesh = _mesh;
        }

        private static void WriteQuad(int[] tris, int ti, int vi, bool cw)
        {
            if (cw)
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

        private static void WriteArrowHead(
            Vector3[] verts,
            int[] tris,
            int hb,
            int ht,
            Vector3 center,
            Vector3 u,
            Vector3 v,
            float radius,
            float angle,
            float direction)
        {
            Vector3 endRadial = u * Mathf.Cos(angle) + v * Mathf.Sin(angle);
            Vector3 endTangent = (-u * Mathf.Sin(angle) + v * Mathf.Cos(angle)) * direction;
            Vector3 headBase = center + endRadial * radius;

            verts[hb + 0] = headBase - endRadial * HalfArrowHeadWidth;
            verts[hb + 1] = headBase + endRadial * HalfArrowHeadWidth;
            verts[hb + 2] = headBase + endTangent * ArrowHeadLength;

            if (direction > 0f)
            {
                tris[ht + 0] = hb + 0;
                tris[ht + 1] = hb + 1;
                tris[ht + 2] = hb + 2;
            }
            else
            {
                tris[ht + 0] = hb + 0;
                tris[ht + 1] = hb + 2;
                tris[ht + 2] = hb + 1;
            }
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
