using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using RubiksCubeTrainer.Core;
using RubiksCubeTrainer.Runtime;
using UnityEngine;
using UnityEngine.TestTools;

namespace RubiksCubeTrainer.Tests.PlayMode
{
    public sealed class AppSmokeTests
    {
        private string _tempSaveDir;

        [SetUp]
        public void SetUp()
        {
            _tempSaveDir = Path.Combine(Path.GetTempPath(), "rct_pm_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_tempSaveDir);
        }

        [TearDown]
        public void TearDown()
        {
            if (!string.IsNullOrEmpty(_tempSaveDir) && Directory.Exists(_tempSaveDir))
            {
                Directory.Delete(_tempSaveDir, true);
            }
        }

        [UnityTest]
        public IEnumerator Bootstrap_CorruptSave_RecoversWithBannerAndNoCrash()
        {
            File.WriteAllText(Path.Combine(_tempSaveDir, SaveConstants.SaveFileName), "{corrupt!!!");
            var go = new GameObject("TestBootstrap");
            go.SetActive(false);
            try
            {
                var bootstrap = go.AddComponent<AppBootstrap>();
                bootstrap.InitializeIfNeeded(_tempSaveDir);
                go.SetActive(true);
                yield return null;

                Assert.IsNotEmpty(bootstrap.SaveRepo.RecoveryBannerMessage);
                Assert.AreEqual(0, bootstrap.SaveRepo.Data.records.Length);
                Assert.AreEqual(41, bootstrap.Catalog.GetSet("f2l").Count);
                Assert.AreEqual(57, bootstrap.Catalog.GetSet("oll").Count);
                Assert.AreEqual(21, bootstrap.Catalog.GetSet("pll").Count);

                bootstrap.DismissRecoveryBanner();
                Assert.IsEmpty(bootstrap.SaveRepo.RecoveryBannerMessage);
            }
            finally
            {
                UnityEngine.Object.Destroy(go);
            }
        }

        [UnityTest]
        public IEnumerator Bootstrap_SavePreferencesAndResetLocalData()
        {
            var go = new GameObject("TestBootstrapPrefs");
            go.SetActive(false);
            try
            {
                var bootstrap = go.AddComponent<AppBootstrap>();
                bootstrap.InitializeIfNeeded(_tempSaveDir);
                go.SetActive(true);
                yield return null;

                Assert.IsFalse(bootstrap.SaveRepo.Data.preferences.hasCompletedOnboarding);
                bootstrap.SavePreferences(OnboardingPolicy.BuildPreferences("IntermediateCFOP", "ImproveF2L", true));
                Assert.IsTrue(bootstrap.SaveRepo.Data.preferences.hasCompletedOnboarding);
                Assert.AreEqual("f2l", bootstrap.SaveRepo.Data.preferences.recommendedSetId);

                bootstrap.ResetLocalData();
                Assert.IsFalse(bootstrap.SaveRepo.Data.preferences.hasCompletedOnboarding);
                Assert.AreEqual(0, bootstrap.SaveRepo.Data.records.Length);
            }
            finally
            {
                UnityEngine.Object.Destroy(go);
            }
        }
    }
}
