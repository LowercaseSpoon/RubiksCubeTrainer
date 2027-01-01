using RubiksCubeTrainer.Core;
using UnityEngine;

namespace RubiksCubeTrainer.Runtime
{
    /// <summary>
    /// Single outbound URL gate for the entire application.
    /// Strictly validates and reconstructs canonical HTTPS YouTube URLs through
    /// UrlAllowlistPolicy before invoking Application.OpenURL.
    /// </summary>
    public static class ExternalLinkHandler
    {
        public static bool CanOpen(string rawUrl, UrlAllowlistPolicy policy = null)
        {
            UrlAllowlistPolicy activePolicy = policy ?? UrlAllowlistPolicy.Default;
            return activePolicy.TryGetCanonicalUrl(rawUrl, out _);
        }

        public static bool TryOpen(string rawUrl, UrlAllowlistPolicy policy = null)
        {
            UrlAllowlistPolicy activePolicy = policy ?? UrlAllowlistPolicy.Default;
            if (!activePolicy.TryGetCanonicalUrl(rawUrl, out string canonicalUrl))
            {
                return false;
            }

            Application.OpenURL(canonicalUrl);
            return true;
        }
    }
}
