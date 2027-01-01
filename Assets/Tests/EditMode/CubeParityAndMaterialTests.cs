using System;
using NUnit.Framework;
using RubiksCubeTrainer.Core;
using RubiksCubeTrainer.Runtime;
using UnityEditor;
using UnityEngine;

namespace RubiksCubeTrainer.Tests.EditMode
{
    public sealed class CubeParityAndMaterialTests
    {
        [Test]
        public void CoreRotation_MatchesUnityQuaternionAngleAxis_All36Cases()
        {
            Int3[] axes =
            {
                Int3.Right, Int3.Left, Int3.Up, Int3.Down, Int3.Front, Int3.Back
            };

            foreach (Int3 a in axes)
            {
                Vector3 ua = CubeView.ToUnityVector(a);
                Quaternion q = Quaternion.AngleAxis(90f, ua);

                foreach (Int3 v in axes)
                {
                    Int3 coreRot = Int3.RotateCw90(v, a);
                    Vector3 uv = CubeView.ToUnityVector(v);
                    Vector3 unityRot = q * uv;
                    Vector3Int rounded = Vector3Int.RoundToInt(unityRot);

                    Assert.Less((unityRot - (Vector3)rounded).magnitude, 1e-4f,
                        $"Non-unit rotation result for axis={a}, v={v}");
                    Assert.AreEqual(coreRot.X, rounded.x, $"X mismatch axis={a}, v={v}");
                    Assert.AreEqual(coreRot.Y, rounded.y, $"Y mismatch axis={a}, v={v}");
                    Assert.AreEqual(coreRot.Z, rounded.z, $"Z mismatch axis={a}, v={v}");
                }
            }
        }

        [Test]
        public void WesternChirality_YellowUpGreenFront_HasOrangeRightRedLeft()
        {
            Assert.AreEqual(FaceColor.Yellow, CubeColorPalette.GetSolvedColor(CubeFace.U));
            Assert.AreEqual(FaceColor.White, CubeColorPalette.GetSolvedColor(CubeFace.D));
            Assert.AreEqual(FaceColor.Green, CubeColorPalette.GetSolvedColor(CubeFace.F));
            Assert.AreEqual(FaceColor.Blue, CubeColorPalette.GetSolvedColor(CubeFace.B));
            Assert.AreEqual(FaceColor.Orange, CubeColorPalette.GetSolvedColor(CubeFace.R));
            Assert.AreEqual(FaceColor.Red, CubeColorPalette.GetSolvedColor(CubeFace.L));

            Vector3 u = CubeView.ToUnityVector(CubeColorPalette.GetNormal(CubeFace.U));
            Vector3 f = CubeView.ToUnityVector(CubeColorPalette.GetNormal(CubeFace.F));
            Vector3 r = CubeView.ToUnityVector(CubeColorPalette.GetNormal(CubeFace.R));
            // In Unity LH space, Cross(U, F) = -R = L.
            Assert.Less((Vector3.Cross(u, f) + r).magnitude, 1e-4f);
        }

        [Test]
        public void SceneBuilderConfig_HasAll20ValidNonErrorMaterials()
        {
            CubeVisualConfig config = AssetDatabase.LoadAssetAtPath<CubeVisualConfig>("Assets/Config/CubeVisualConfig.asset");
            Assert.IsNotNull(config, "CubeVisualConfig.asset should exist.");

            AssertValidMaterial(config.BodyMaterial, "BodyMaterial");
            AssertValidMaterial(config.ArrowMaterial, "ArrowMaterial");
            Assert.AreEqual(6, config.LitStickers.Length);
            Assert.AreEqual(6, config.DimStickers.Length);
            Assert.AreEqual(6, config.FocusStickers.Length);

            for (int i = 0; i < 6; i++)
            {
                AssertValidMaterial(config.LitStickers[i], $"Lit[{i}]");
                AssertValidMaterial(config.DimStickers[i], $"Dim[{i}]");
                AssertValidMaterial(config.FocusStickers[i], $"Focus[{i}]");
            }
        }

        [Test]
        public void CubeView_QueueSnapAndCancel_ZeroDriftOver1000Moves()
        {
            CubeVisualConfig config = AssetDatabase.LoadAssetAtPath<CubeVisualConfig>("Assets/Config/CubeVisualConfig.asset");
            Assert.IsNotNull(config);

            var go = new GameObject("TestCubeView");
            try
            {
                var view = go.AddComponent<CubeView>();
                view.Initialize(config, CubeState.CreateSolved());

                CubeState expected = CubeState.CreateSolved();
                var rng = new System.Random(42);
                MoveToken[] pool = MoveDefinitions.Outer18Moves;

                // Queue 1,000 random moves and step deterministically.
                for (int i = 0; i < 1000; i++)
                {
                    MoveToken m = pool[rng.Next(pool.Length)];
                    expected.Apply(m);
                    view.EnqueueMove(m);
                }

                int guard = 0;
                while (view.IsAnimating || view.QueuedMoveCount > 0)
                {
                    view.Tick(0.1f);
                    guard++;
                    Assert.Less(guard, 20000, "Queue failed to drain.");
                }

                Assert.AreEqual(expected, view.State, "CubeView state diverged after 1,000 queued moves.");

                // Single-move CompleteActiveAnimationNow snaps cleanly without drift.
                CubeState snapExpected = view.State.Clone();
                MoveToken snapMove = MoveNotationParser.ParseToken("F");
                snapExpected.Apply(snapMove);
                view.EnqueueMove(snapMove);
                view.Tick(0.02f);
                Assert.IsTrue(view.IsAnimating);
                view.CompleteActiveAnimationNow();
                Assert.IsFalse(view.IsAnimating);
                Assert.AreEqual(snapExpected, view.State);

                // ClearPendingQueue keeps active tween running while dropping queued follow-up moves.
                CubeState qExpected = view.State.Clone();
                MoveToken first = MoveNotationParser.ParseToken("R");
                MoveToken extra = MoveNotationParser.ParseToken("U");
                qExpected.Apply(first);
                view.EnqueueMove(first);
                view.EnqueueMove(extra);
                Assert.AreEqual(1, view.QueuedMoveCount);
                view.ClearPendingQueue();
                Assert.AreEqual(0, view.QueuedMoveCount);
                view.CompleteActiveAnimationNow();
                Assert.AreEqual(qExpected, view.State);

                // Cancel mid-animation leaves exact committed state and clean pivot.
                view.EnqueueMove(MoveNotationParser.ParseToken("R"));
                view.EnqueueMove(MoveNotationParser.ParseToken("U"));
                view.Tick(0.05f);
                Assert.IsTrue(view.IsAnimating);
                view.ApplyImmediate(CubeState.CreateSolved());
                Assert.IsFalse(view.IsAnimating);
                Assert.AreEqual(0, view.QueuedMoveCount);
                Assert.IsTrue(view.State.IsCubeSolved());
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void OrbitCamera_ClampsPitchDistanceAndPan()
        {
            var go = new GameObject("TestCam");
            try
            {
                var cam = go.AddComponent<OrbitCameraController>();
                cam.ResetView();

                cam.ApplyInput(new CameraInputSample { OrbitDelta = new Vector2(0f, -10000f) });
                Assert.AreEqual(cam.MaxPitch, cam.Pitch, 1e-3f);

                cam.ApplyInput(new CameraInputSample { OrbitDelta = new Vector2(0f, 20000f) });
                Assert.AreEqual(cam.MinPitch, cam.Pitch, 1e-3f);

                cam.ApplyInput(new CameraInputSample { ZoomDelta = 1000f });
                Assert.AreEqual(cam.MinDistance, cam.Distance, 1e-3f);

                cam.ApplyInput(new CameraInputSample { ZoomDelta = -1000f });
                Assert.AreEqual(cam.MaxDistance, cam.Distance, 1e-3f);

                cam.ApplyInput(new CameraInputSample { PanDelta = new Vector2(10000f, 10000f) });
                Assert.LessOrEqual(cam.PanOffset.magnitude, cam.MaxPanRadius + 1e-3f);

                // Blocked by UI does not move camera.
                Vector3 posBefore = go.transform.position;
                cam.ApplyInput(new CameraInputSample { OrbitDelta = new Vector2(500f, 500f), IsBlockedByUi = true });
                Assert.AreEqual(posBefore, go.transform.position);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        private static void AssertValidMaterial(Material mat, string label)
        {
            Assert.IsNotNull(mat, $"{label} is null.");
            Assert.IsNotNull(mat.shader, $"{label} shader is null.");
            Assert.AreNotEqual("Hidden/InternalErrorShader", mat.shader.name, $"{label} uses error shader.");
        }
    }
}
