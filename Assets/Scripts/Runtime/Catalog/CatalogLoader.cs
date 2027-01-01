using System;
using System.Collections.Generic;
using RubiksCubeTrainer.Core;
using UnityEngine;

namespace RubiksCubeTrainer.Runtime
{
    public static class CatalogLoader
    {
        public static AlgorithmCatalog LoadAllFromResources(IJsonSerializer serializer, out string error)
        {
            var errors = new List<string>();
            var catalog = new AlgorithmCatalog();
            string[] sets = { "beginner", "f2l", "oll", "pll" };

            for (int i = 0; i < sets.Length; i++)
            {
                string setId = sets[i];
                TextAsset asset = Resources.Load<TextAsset>($"Algorithms/{setId}");
                if (asset == null)
                {
                    errors.Add($"Missing algorithm catalog: Resources/Algorithms/{setId}.json");
                    continue;
                }

                try
                {
                    catalog.LoadSet(asset.text, serializer);
                }
                catch (Exception ex)
                {
                    errors.Add($"Failed to parse '{setId}': {ex.Message}");
                }
            }

            error = errors.Count == 0 ? string.Empty : string.Join(" | ", errors);
            return catalog;
        }
    }
}
