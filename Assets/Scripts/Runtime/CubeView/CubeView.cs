using System;
using System.Collections.Generic;
using RubiksCubeTrainer.Core;
using UnityEngine;

namespace RubiksCubeTrainer.Runtime
{
    /// <summary>
    /// Procedural 26-cubie + 54-sticker 3D cube view synchronized to CubeState.
    /// Single-source-of-truth pivot animation using exact MoveDefinitions axes,
    /// resetting pivot &amp; cubies to integer grid coordinates on completion (zero drift).
    /// Supports deterministic manual Tick(dt) for EditMode testing.
    /// </summary>
    public sealed class CubeView : MonoBehaviour
    {
        [SerializeField] private CubeVisualConfig _config;

        private sealed class CubieEntry
        {
            public Int3 GridPos;
            public Transform Transform;
        }

        private sealed class StickerEntry
        {
            public int FaceletIndex;
            public Int3 LocalNormal;
            public MeshRenderer Renderer;
            public Transform Transform;
        }

        private readonly List<CubieEntry> _cubies = new List<CubieEntry>(26);
        private readonly List<StickerEntry> _stickers = new List<StickerEntry>(54);
        private readonly List<CubieEntry> _activeLayer = new List<CubieEntry>(26);
        private readonly Queue<MoveToken> _moveQueue = new Queue<MoveToken>();

        private Transform _cubeRoot;
        private Transform _pivot;
        private Mesh _cubieMesh;
        private Mesh _stickerMesh;

        private CubeState _state = CubeState.CreateSolved();
        private bool[] _highlightMask;
        private bool _hasHighlightMask;
        private bool _isAnimating;
        private MoveToken _activeMove;
        private MoveSpec _activeSpec;
        private float _animElapsed;
        private float _animDuration;

        public CubeState State => _state;
        public bool IsAnimating => _isAnimating;
        public int QueuedMoveCount => _moveQueue.Count;
        public event Action<MoveToken> OnMoveCommitted;
        public event Action OnQueueDrained;

        public void Initialize(CubeVisualConfig config, CubeState initialState = null)
        {
            _config = config ?? throw new ArgumentNullException(nameof(config));
            _state = initialState != null ? initialState.Clone() : CubeState.CreateSolved();
            BuildGeometryIfNeeded();
            SnapVisualsToState();
        }

        private void Awake()
        {
            if (_config != null && _cubeRoot == null)
            {
                BuildGeometryIfNeeded();
                SnapVisualsToState();
            }
        }

        private void Update()
        {
            Tick(Time.deltaTime);
        }

        public void EnqueueMove(MoveToken move)
        {
            _moveQueue.Enqueue(move);
            if (!_isAnimating)
            {
                StartNextMove();
            }
        }

        public void ApplyImmediate(CubeState newState)
        {
            CancelAnimationAndClearQueue();
            _state = newState != null ? newState.Clone() : CubeState.CreateSolved();
            SnapVisualsToState();
        }

        public void ClearPendingQueue()
        {
            _moveQueue.Clear();
        }

        public void CancelAnimationAndClearQueue()
        {
            _moveQueue.Clear();
            if (_isAnimating)
            {
                DetachActiveLayer();
                _isAnimating = false;
            }
            if (_pivot != null)
            {
                _pivot.localRotation = Quaternion.identity;
            }
        }

        public void CompleteActiveAnimationNow()
        {
            if (!_isAnimating)
            {
                return;
            }

            DetachActiveLayer();
            _pivot.localRotation = Quaternion.identity;
            _isAnimating = false;
            SnapVisualsToState();

            if (_moveQueue.Count > 0)
            {
                StartNextMove();
            }
            else
            {
                OnQueueDrained?.Invoke();
            }
        }

        public void SetHighlightMask(bool[] mask54)
        {
            if (mask54 != null && mask54.Length == CubeState.FaceletCount)
            {
                _highlightMask = mask54;
                _hasHighlightMask = true;
            }
            else
            {
                _highlightMask = null;
                _hasHighlightMask = false;
            }
            RefreshStickerMaterials();
        }

        public void ClearHighlightMask()
        {
            _highlightMask = null;
            _hasHighlightMask = false;
            RefreshStickerMaterials();
        }

        /// <summary>
        /// Advances the active turn animation deterministically by deltaTime seconds.
        /// Public so EditMode tests can step frames without wall-clock waits.
        /// </summary>
        public void Tick(float deltaTime)
        {
            if (!_isAnimating)
            {
                return;
            }

            _animElapsed += Mathf.Max(0f, deltaTime);
            float t = _animDuration <= 0f ? 1f : Mathf.Clamp01(_animElapsed / _animDuration);
            float eased = SmoothEaseOut(t);

            float targetAngle = _activeMove.QuarterTurns == 3 ? -90f : (_activeMove.QuarterTurns == 2 ? 180f : 90f);
            Vector3 axis = ToUnityVector(_activeSpec.Axis);
            _pivot.localRotation = Quaternion.AngleAxis(targetAngle * eased, axis);

            if (t >= 1f)
            {
                CompleteActiveAnimationNow();
            }
        }

        /// <summary>
        /// Dequeue-time commit rule: Core state advances when a move begins animating,
        /// so Undo/Reset always know the exact committed state cleanly.
        /// </summary>
        private void StartNextMove()
        {
            if (_moveQueue.Count == 0 || _cubeRoot == null)
            {
                return;
            }

            _activeMove = _moveQueue.Dequeue();
            _activeSpec = MoveDefinitions.GetSpec(_activeMove.Base);
            _animElapsed = 0f;
            _animDuration = _activeMove.IsDouble ? _config.DoubleTurnDuration : _config.QuarterTurnDuration;
            _isAnimating = true;

            _activeLayer.Clear();
            _pivot.localRotation = Quaternion.identity;
            for (int i = 0; i < _cubies.Count; i++)
            {
                if (_activeSpec.AffectsCubie(_cubies[i].GridPos))
                {
                    _activeLayer.Add(_cubies[i]);
                    _cubies[i].Transform.SetParent(_pivot, true);
                }
            }

            _state.Apply(_activeMove);
            OnMoveCommitted?.Invoke(_activeMove);
        }

        private void DetachActiveLayer()
        {
            for (int i = 0; i < _activeLayer.Count; i++)
            {
                CubieEntry cubie = _activeLayer[i];
                cubie.Transform.SetParent(_cubeRoot, false);
                cubie.Transform.localPosition = ToUnityVector(cubie.GridPos) * _config.CubieSpacing;
                cubie.Transform.localRotation = Quaternion.identity;
            }
            _activeLayer.Clear();
        }

        private void SnapVisualsToState()
        {
            if (_cubeRoot == null)
            {
                return;
            }

            for (int i = 0; i < _cubies.Count; i++)
            {
                CubieEntry c = _cubies[i];
                c.Transform.SetParent(_cubeRoot, false);
                c.Transform.localPosition = ToUnityVector(c.GridPos) * _config.CubieSpacing;
                c.Transform.localRotation = Quaternion.identity;
            }

            RefreshStickerMaterials();
        }

        private void RefreshStickerMaterials()
        {
            if (_config == null)
            {
                return;
            }

            for (int i = 0; i < _stickers.Count; i++)
            {
                StickerEntry s = _stickers[i];
                FaceColor color = _state.GetColor(s.FaceletIndex);
                bool focused = _hasHighlightMask && _highlightMask[s.FaceletIndex];
                int variant = !_hasHighlightMask ? 0 : (focused ? 2 : 1);

                s.Renderer.sharedMaterial = _config.GetStickerMaterial(color, variant);

                float size = focused ? _config.StickerFocusSize : _config.StickerSize;
                float offset = focused ? _config.StickerFocusOffset : _config.StickerOffset;
                s.Transform.localPosition = ToUnityVector(s.LocalNormal) * offset;
                s.Transform.localScale = new Vector3(size, size, 1f);
            }
        }

        private void BuildGeometryIfNeeded()
        {
            if (_cubeRoot != null)
            {
                return;
            }

            _cubeRoot = new GameObject("CubeRoot").transform;
            _cubeRoot.SetParent(transform, false);

            _pivot = new GameObject("TurnPivot").transform;
            _pivot.SetParent(_cubeRoot, false);

            _cubieMesh = BuildBoxMesh(_config.CubieBodySize);
            _stickerMesh = BuildQuadMesh();

            _cubies.Clear();
            _stickers.Clear();

            for (int x = -1; x <= 1; x++)
            {
                for (int y = -1; y <= 1; y++)
                {
                    for (int z = -1; z <= 1; z++)
                    {
                        if (x == 0 && y == 0 && z == 0)
                        {
                            continue;
                        }

                        var gridPos = new Int3(x, y, z);
                        var cubieGo = new GameObject($"Cubie_{x}_{y}_{z}");
                        cubieGo.transform.SetParent(_cubeRoot, false);
                        cubieGo.transform.localPosition = ToUnityVector(gridPos) * _config.CubieSpacing;

                        var mf = cubieGo.AddComponent<MeshFilter>();
                        mf.sharedMesh = _cubieMesh;
                        var mr = cubieGo.AddComponent<MeshRenderer>();
                        mr.sharedMaterial = _config.BodyMaterial;

                        _cubies.Add(new CubieEntry { GridPos = gridPos, Transform = cubieGo.transform });

                        foreach (CubeFace face in CubeColorPalette.AllFaces)
                        {
                            Int3 normal = CubeColorPalette.GetNormal(face);
                            if (Int3.Dot(gridPos, normal) != 1)
                            {
                                continue;
                            }

                            int faceletIndex = CubeState.GetIndex(gridPos, normal);
                            var stickerGo = new GameObject($"Sticker_{face}_{faceletIndex}");
                            stickerGo.transform.SetParent(cubieGo.transform, false);
                            stickerGo.transform.localPosition = ToUnityVector(normal) * _config.StickerOffset;
                            stickerGo.transform.localRotation = Quaternion.LookRotation(-ToUnityVector(normal), GetStableUp(normal));
                            stickerGo.transform.localScale = new Vector3(_config.StickerSize, _config.StickerSize, 1f);

                            var smf = stickerGo.AddComponent<MeshFilter>();
                            smf.sharedMesh = _stickerMesh;
                            var smr = stickerGo.AddComponent<MeshRenderer>();
                            smr.sharedMaterial = _config.GetStickerMaterial(_state.GetColor(faceletIndex), 0);

                            _stickers.Add(new StickerEntry
                            {
                                FaceletIndex = faceletIndex,
                                LocalNormal = normal,
                                Renderer = smr,
                                Transform = stickerGo.transform
                            });
                        }
                    }
                }
            }
        }

        public static Vector3 ToUnityVector(Int3 v) => new Vector3(v.X, v.Y, v.Z);

        private static Vector3 GetStableUp(Int3 normal)
        {
            if (normal == Int3.Up || normal == Int3.Down)
            {
                return Vector3.forward;
            }
            return Vector3.up;
        }

        private static float SmoothEaseOut(float t)
        {
            float inv = 1f - t;
            return 1f - inv * inv * inv;
        }

        private static Mesh BuildQuadMesh()
        {
            var mesh = new Mesh { name = "StickerQuad" };
            // Quad facing -Z so LookRotation(-normal) points outward normal along +Z face-away.
            mesh.vertices = new[]
            {
                new Vector3(-0.5f, -0.5f, 0f),
                new Vector3( 0.5f, -0.5f, 0f),
                new Vector3( 0.5f,  0.5f, 0f),
                new Vector3(-0.5f,  0.5f, 0f)
            };
            mesh.normals = new[]
            {
                Vector3.back, Vector3.back, Vector3.back, Vector3.back
            };
            mesh.uv = new[]
            {
                new Vector2(0f, 0f), new Vector2(1f, 0f),
                new Vector2(1f, 1f), new Vector2(0f, 1f)
            };
            mesh.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh BuildBoxMesh(float size)
        {
            float h = size * 0.5f;
            var mesh = new Mesh { name = "CubieBody" };
            Vector3[] verts =
            {
                // Front (-Z)
                new Vector3(-h,-h,-h), new Vector3( h,-h,-h), new Vector3( h, h,-h), new Vector3(-h, h,-h),
                // Back (+Z)
                new Vector3( h,-h, h), new Vector3(-h,-h, h), new Vector3(-h, h, h), new Vector3( h, h, h),
                // Left (-X)
                new Vector3(-h,-h, h), new Vector3(-h,-h,-h), new Vector3(-h, h,-h), new Vector3(-h, h, h),
                // Right (+X)
                new Vector3( h,-h,-h), new Vector3( h,-h, h), new Vector3( h, h, h), new Vector3( h, h,-h),
                // Up (+Y)
                new Vector3(-h, h,-h), new Vector3( h, h,-h), new Vector3( h, h, h), new Vector3(-h, h, h),
                // Down (-Y)
                new Vector3(-h,-h, h), new Vector3( h,-h, h), new Vector3( h,-h,-h), new Vector3(-h,-h,-h)
            };
            Vector3[] norms =
            {
                Vector3.back, Vector3.back, Vector3.back, Vector3.back,
                Vector3.forward, Vector3.forward, Vector3.forward, Vector3.forward,
                Vector3.left, Vector3.left, Vector3.left, Vector3.left,
                Vector3.right, Vector3.right, Vector3.right, Vector3.right,
                Vector3.up, Vector3.up, Vector3.up, Vector3.up,
                Vector3.down, Vector3.down, Vector3.down, Vector3.down
            };
            int[] tris = new int[36];
            for (int f = 0; f < 6; f++)
            {
                int vi = f * 4;
                int ti = f * 6;
                tris[ti + 0] = vi + 0;
                tris[ti + 1] = vi + 2;
                tris[ti + 2] = vi + 1;
                tris[ti + 3] = vi + 0;
                tris[ti + 4] = vi + 3;
                tris[ti + 5] = vi + 2;
            }
            mesh.vertices = verts;
            mesh.normals = norms;
            mesh.triangles = tris;
            mesh.RecalculateBounds();
            return mesh;
        }

        private void OnDestroy()
        {
            if (_cubieMesh != null)
            {
                if (Application.isPlaying) Destroy(_cubieMesh);
                else DestroyImmediate(_cubieMesh);
                _cubieMesh = null;
            }
            if (_stickerMesh != null)
            {
                if (Application.isPlaying) Destroy(_stickerMesh);
                else DestroyImmediate(_stickerMesh);
                _stickerMesh = null;
            }
        }
    }
}
