using NUnit.Framework;
using RubiksCubeTrainer.Core;
using RubiksCubeTrainer.Runtime;
using RubiksCubeTrainer.UI;
using UnityEngine;

namespace RubiksCubeTrainer.Tests.EditMode
{
    public sealed class Stage5LayoutAndSecurityTests
    {
        [Test]
        public void SafeAreaMargins_Portrait390x844Notched_ValidPositiveMargins()
        {
            // Simulated iPhone notch (top 47px, bottom home bar 34px).
            var safe = new Rect(0f, 34f, 390f, 844f - 47f - 34f);
            SafeAreaMargins m = SafeAreaHelper.ComputeMargins(safe, 390f, 844f, 10f);

            Assert.AreEqual(10f, m.Left, 1e-3f);
            Assert.AreEqual(10f, m.Right, 1e-3f);
            Assert.AreEqual(57f, m.Top, 1e-3f);
            Assert.AreEqual(44f, m.Bottom, 1e-3f);
        }

        [Test]
        public void SafeAreaMargins_Portrait360x640Compact_ValidPositiveMargins()
        {
            var safe = new Rect(0f, 0f, 360f, 640f);
            SafeAreaMargins m = SafeAreaHelper.ComputeMargins(safe, 360f, 640f, 10f);

            Assert.AreEqual(10f, m.Left, 1e-3f);
            Assert.AreEqual(10f, m.Right, 1e-3f);
            Assert.AreEqual(10f, m.Top, 1e-3f);
            Assert.AreEqual(10f, m.Bottom, 1e-3f);
        }

        [Test]
        public void SafeAreaMargins_Portrait1170x2532Retina3x_ScalesToPanelUnits()
        {
            // Simulated 3x iPhone (1170x2532 physical, 390x844 panel units; 141px top / 102px bottom insets).
            var safe = new Rect(0f, 102f, 1170f, 2532f - 141f - 102f);
            SafeAreaMargins m = SafeAreaHelper.ComputeMargins(safe, 1170f, 2532f, 390f, 844f, 10f);

            Assert.AreEqual(10f, m.Left, 1e-2f);
            Assert.AreEqual(10f, m.Right, 1e-2f);
            Assert.AreEqual(57f, m.Top, 1e-2f);    // 141 / 3 + 10
            Assert.AreEqual(44f, m.Bottom, 1e-2f); // 102 / 3 + 10
        }

        [Test]
        public void LocalFileStore_ResolveRejectsTraversalAndControlChars()
        {
            string tempDir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "rct_res_" + System.Guid.NewGuid().ToString("N"));
            try
            {
                var store = new LocalFileStore(tempDir);
                string[] bad = { "", " ", "../evil.json", "sub/file.json", "a\\b.json", "bad\0name", "C:file.json", "/abs/path" };
                foreach (string name in bad)
                {
                    Assert.Throws<System.ArgumentException>(() => store.Resolve(name), $"Should reject: '{name}'");
                }
            }
            finally
            {
                if (System.IO.Directory.Exists(tempDir)) System.IO.Directory.Delete(tempDir, true);
            }
        }

        [Test]
        public void ExternalLinkHandler_DefaultAllowlistRejectsAll()
        {
            Assert.IsFalse(ExternalLinkHandler.CanOpen("https://www.youtube.com/watch?v=dQw4w9WgXcQ"));
            Assert.IsFalse(ExternalLinkHandler.TryOpen("https://www.youtube.com/watch?v=dQw4w9WgXcQ"));
            Assert.IsFalse(ExternalLinkHandler.CanOpen("https://www.youtube.com/results?search_query=rubiks"));
            Assert.IsFalse(ExternalLinkHandler.CanOpen("javascript:alert(1)"));
            Assert.IsFalse(ExternalLinkHandler.CanOpen(""));
        }

        [Test]
        public void CatalogLoader_LoadsAll129CasesFromResources()
        {
            AlgorithmCatalog catalog = CatalogLoader.LoadAllFromResources(new UnityJsonSerializer(), out string error);
            Assert.IsEmpty(error, error);
            Assert.GreaterOrEqual(catalog.GetSet("beginner").Count, 7);
            Assert.AreEqual(41, catalog.GetSet("f2l").Count);
            Assert.AreEqual(57, catalog.GetSet("oll").Count);
            Assert.AreEqual(21, catalog.GetSet("pll").Count);
        }

        [Test]
        public void TurnArrowView_BuildsAndHidesCleanly()
        {
            CubeVisualConfig config = UnityEditor.AssetDatabase.LoadAssetAtPath<CubeVisualConfig>("Assets/Config/CubeVisualConfig.asset");
            Assert.IsNotNull(config);
            var go = new GameObject("TestArrow");
            try
            {
                var arrow = go.AddComponent<TurnArrowView>();
                arrow.Initialize(config.ArrowMaterial);
                arrow.ShowMove(MoveNotationParser.ParseToken("R"));
                var mr = go.GetComponent<MeshRenderer>();
                Assert.IsTrue(mr.enabled);
                Assert.IsNotNull(go.GetComponent<MeshFilter>().sharedMesh);

                // Every vertex across outer, slice, wide, and rotation moves must clear cube corner radius (~2.10).
                string[] checkMoves = { "U", "U'", "U2", "D", "R", "R2", "L'", "F", "F2", "B'", "M'", "r", "x", "y'", "z2" };
                foreach (string tok in checkMoves)
                {
                    MoveToken move = MoveNotationParser.ParseToken(tok);
                    arrow.ShowMove(move);
                    Vector3 axis = CubeView.ToUnityVector(MoveDefinitions.GetSpec(move.Base).Axis).normalized;
                    Mesh m = go.GetComponent<MeshFilter>().sharedMesh;
                    foreach (Vector3 v in m.vertices)
                    {
                        Vector3 perp = v - axis * Vector3.Dot(v, axis);
                        Assert.GreaterOrEqual(perp.magnitude, 2.18f,
                            $"Arrow vertex clips near cube corner for move {tok}: r={perp.magnitude}");
                    }
                }

                arrow.Hide();
                Assert.IsFalse(mr.enabled);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }
    }
}
