using System;
using RubiksCubeTrainer.Core;
using UnityEngine;

namespace RubiksCubeTrainer.Runtime
{
    public static class CatalogLoader
    {
        public static AlgorithmCatalog LoadAllFromResources(IJsonSerializer serializer, out string error)
        {
            error = string.Empty;
            var catalog = new AlgorithmCatalog();
            string[] sets = { "beginner", "f2l", "oll", "pll" };
            int loaded = 0;

            for (int i = 0; i < sets.Length; i++)
            {
                string setId = sets[i];
                TextAsset asset = Resources.Load<TextAsset>($"Algorithms/{setId}");
                if (asset == null)
                {
                    // Stage 3 may ship before Stage 4 populates f2l/oll/pll; require beginner always.
                    if (setId == "beginner")
                    {
                        error = $"Missing required algorithm catalog: Resources/Algorithms/{setId}.json";
                    }
                    continue;
                }

                try
                {
                    catalog.LoadSet(asset.text, serializer);
                    loaded++;
                }
                catch (Exception ex)
                {
                    error = $"Failed to parse algorithm catalog '{setId}': {ex.Message}";
                }
            }

            if (loaded == 0 && string.IsNullOrEmpty(error))
            {
                error = "No algorithm catalogs could be loaded from Resources/Algorithms.";
            }
            return catalog;
        }
    }
}
