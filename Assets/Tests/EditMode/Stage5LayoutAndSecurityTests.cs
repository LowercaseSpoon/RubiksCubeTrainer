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
                arrow.ShowMove(MoveNotationParser.ParseToken("M'"));
                Assert.IsTrue(mr.enabled);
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
