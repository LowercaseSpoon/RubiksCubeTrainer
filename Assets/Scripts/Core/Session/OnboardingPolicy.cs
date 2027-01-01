namespace RubiksCubeTrainer.Core
{
    /// <summary>
    /// Deterministic onboarding personalization policy.
    /// Picking a Skill pre-selects its matching Goal; if the user manually diverges,
    /// Goal determines recommendedSetId while Skill determines guidanceLevel and highlightEnabled.
    /// </summary>
    public static class OnboardingPolicy
    {
        public static readonly string[] SkillLevels =
        {
            "CompleteBeginner",
            "IntermediateCFOP",
            "AdvancedCFOP"
        };

        public static readonly string[] LearningGoals =
        {
            "SolveFirstCube",
            "ImproveF2L",
            "LearnLastLayer"
        };

        public static string GetSkillLabel(string skill)
        {
            switch (skill)
            {
                case "CompleteBeginner": return "Complete Beginner";
                case "IntermediateCFOP": return "Intermediate (Can Solve)";
                case "AdvancedCFOP": return "Advanced (Speedcubing)";
                default: return "Complete Beginner";
            }
        }

        public static string GetGoalLabel(string goal)
        {
            switch (goal)
            {
                case "SolveFirstCube": return "Learn First Solve (For Fun)";
                case "ImproveF2L": return "Improve Times (F2L)";
                case "LearnLastLayer": return "Learn New Algs (OLL & PLL)";
                default: return "Learn First Solve (For Fun)";
            }
        }

        public static string SkillToDefaultGoal(string skill)
        {
            switch (skill)
            {
                case "IntermediateCFOP": return "ImproveF2L";
                case "AdvancedCFOP": return "LearnLastLayer";
                default: return "SolveFirstCube";
            }
        }

        public static string GoalToRecommendedSet(string goal)
        {
            switch (goal)
            {
                case "ImproveF2L": return "f2l";
                case "LearnLastLayer": return "oll";
                default: return "beginner";
            }
        }

        public static string SkillToGuidanceLevel(string skill)
        {
            switch (skill)
            {
                case "IntermediateCFOP": return "Standard";
                case "AdvancedCFOP": return "Minimal";
                default: return "Guided";
            }
        }

        public static bool SkillToDefaultHighlight(string skill)
        {
            return skill != "AdvancedCFOP";
        }

        public static string GetSetDisplayLabel(string setId)
        {
            switch (setId)
            {
                case "f2l": return "F2L (41)";
                case "oll": return "OLL (57)";
                case "pll": return "PLL (21)";
                default: return "Beginner Method";
            }
        }

        public static UserPreferencesDto BuildPreferences(string skill, string goal, bool completed = true)
        {
            string normalizedSkill = NormalizeSkill(skill);
            string normalizedGoal = NormalizeGoal(goal);
            return new UserPreferencesDto
            {
                hasCompletedOnboarding = completed,
                skillLevel = normalizedSkill,
                learningGoal = normalizedGoal,
                recommendedSetId = GoalToRecommendedSet(normalizedGoal),
                guidanceLevel = SkillToGuidanceLevel(normalizedSkill),
                highlightEnabled = SkillToDefaultHighlight(normalizedSkill)
            };
        }

        public static UserPreferencesDto BuildSkipDefaults()
        {
            return BuildPreferences("CompleteBeginner", "SolveFirstCube", true);
        }

        private static string NormalizeSkill(string skill)
        {
            switch (skill)
            {
                case "IntermediateCFOP":
                case "KnowsBeginner":
                    return "IntermediateCFOP";
                case "AdvancedCFOP":
                    return "AdvancedCFOP";
                default:
                    return "CompleteBeginner";
            }
        }

        private static string NormalizeGoal(string goal)
        {
            switch (goal)
            {
                case "ImproveF2L":
                case "ImproveSubTimes":
                    return "ImproveF2L";
                case "LearnLastLayer":
                case "LearnNewAlgorithms":
                case "LearnOLL":
                case "LearnPLL":
                case "FullCFOP":
                    return "LearnLastLayer";
                default:
                    return "SolveFirstCube";
            }
        }
    }
}
