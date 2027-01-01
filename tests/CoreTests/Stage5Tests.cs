using System;
using RubiksCubeTrainer.Core;

namespace RubiksCubeTrainer.CoreTests
{
    internal static class Stage5Tests
    {
        public static void RegisterAll(Action<string, Action> run)
        {
            run("T-CORE-10: Onboarding mapping, Skill->Goal auto-select, Goal override, Skip defaults", TestOnboardingPolicy);
        }

        private static void TestOnboardingPolicy()
        {
            // Default mappings
            UserPreferencesDto beg = OnboardingPolicy.BuildPreferences("CompleteBeginner", OnboardingPolicy.SkillToDefaultGoal("CompleteBeginner"));
            TestAssert.Equal("beginner", beg.recommendedSetId, "Beginner -> beginner set");
            TestAssert.Equal("Guided", beg.guidanceLevel, "Beginner -> Guided");
            TestAssert.True(beg.highlightEnabled, "Beginner -> Highlight ON");
            TestAssert.True(beg.hasCompletedOnboarding, "Completed flag true");

            UserPreferencesDto inter = OnboardingPolicy.BuildPreferences("IntermediateCFOP", OnboardingPolicy.SkillToDefaultGoal("IntermediateCFOP"));
            TestAssert.Equal("f2l", inter.recommendedSetId, "Intermediate -> f2l set");
            TestAssert.Equal("Standard", inter.guidanceLevel, "Intermediate -> Standard");
            TestAssert.True(inter.highlightEnabled, "Intermediate -> Highlight ON");

            UserPreferencesDto adv = OnboardingPolicy.BuildPreferences("AdvancedCFOP", OnboardingPolicy.SkillToDefaultGoal("AdvancedCFOP"));
            TestAssert.Equal("oll", adv.recommendedSetId, "Advanced -> oll set");
            TestAssert.Equal("Minimal", adv.guidanceLevel, "Advanced -> Minimal");
            TestAssert.False(adv.highlightEnabled, "Advanced -> Highlight OFF");

            // Mismatch override rule: Goal chooses recommended set, Skill chooses guidance & highlight.
            UserPreferencesDto mix = OnboardingPolicy.BuildPreferences("CompleteBeginner", "LearnLastLayer");
            TestAssert.Equal("oll", mix.recommendedSetId, "Override Goal sets recommendedSetId");
            TestAssert.Equal("Guided", mix.guidanceLevel, "Skill still controls guidance");
            TestAssert.True(mix.highlightEnabled, "Skill still controls highlight default");

            // Skip defaults -> Beginner
            UserPreferencesDto skipped = OnboardingPolicy.BuildSkipDefaults();
            TestAssert.Equal("beginner", skipped.recommendedSetId, "Skip -> beginner");
            TestAssert.Equal("Guided", skipped.guidanceLevel, "Skip -> Guided");
            TestAssert.True(skipped.highlightEnabled, "Skip -> Highlight ON");
            TestAssert.True(skipped.hasCompletedOnboarding, "Skip marks onboarding completed");
        }
    }
}
