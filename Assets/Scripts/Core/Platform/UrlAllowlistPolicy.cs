using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace RubiksCubeTrainer.Core
{
    /// <summary>
    /// Fail-closed YouTube URL gate. Ships with an EMPTY verified allowlist so
    /// zero fabricated, dead, or search-query links can ever be opened or shown.
    /// When a human supplies verified 11-character video IDs, reconstructs strictly
    /// canonical https://www.youtube.com/watch?v={id} URLs.
    /// </summary>
    public sealed class UrlAllowlistPolicy
    {
        public static readonly UrlAllowlistPolicy Default = new UrlAllowlistPolicy(Array.Empty<string>());

        private static readonly HashSet<string> AllowedHosts = new HashSet<string>(StringComparer.Ordinal)
        {
            "youtube.com",
            "www.youtube.com",
            "m.youtube.com",
            "youtu.be"
        };

        private static readonly Regex VideoIdRegex = new Regex(@"\A[A-Za-z0-9_-]{11}\z", RegexOptions.Compiled);

        private readonly HashSet<string> _verifiedVideoIds;

        public UrlAllowlistPolicy(IEnumerable<string> verifiedVideoIds)
        {
            _verifiedVideoIds = new HashSet<string>(StringComparer.Ordinal);
            if (verifiedVideoIds != null)
            {
                foreach (string id in verifiedVideoIds)
                {
                    if (!string.IsNullOrEmpty(id) && VideoIdRegex.IsMatch(id))
                    {
                        _verifiedVideoIds.Add(id);
                    }
                }
            }
        }

        public int VerifiedCount => _verifiedVideoIds.Count;

        public bool TryGetCanonicalUrl(string rawUrl, out string canonicalUrl)
        {
            canonicalUrl = string.Empty;
            if (_verifiedVideoIds.Count == 0 || string.IsNullOrWhiteSpace(rawUrl))
            {
                return false;
            }

            // Reject any control chars or whitespace inside the URL.
            for (int i = 0; i < rawUrl.Length; i++)
            {
                if (char.IsControl(rawUrl[i]) || char.IsWhiteSpace(rawUrl[i]))
                {
                    return false;
                }
            }

            // Reject encoded control chars/backslashes or path traversal before URI normalization.
            string lowerRaw = rawUrl.ToLowerInvariant();
            if (lowerRaw.Contains("%00") || lowerRaw.Contains("%0a") || lowerRaw.Contains("%0d") ||
                lowerRaw.Contains("%5c") || lowerRaw.Contains("%2f") || lowerRaw.Contains("%2e") ||
                rawUrl.Contains("\\") || rawUrl.Contains(".."))
            {
                return false;
            }

            if (!Uri.TryCreate(rawUrl, UriKind.Absolute, out Uri uri))
            {
                return false;
            }

            if (!string.Equals(uri.Scheme, "https", StringComparison.Ordinal))
            {
                return false;
            }

            if (uri.Port != 443)
            {
                return false;
            }

            if (!string.IsNullOrEmpty(uri.UserInfo))
            {
                return false;
            }

            string host = uri.Host; // lowercase exact check
            if (!AllowedHosts.Contains(host))
            {
                return false;
            }

            string path = uri.AbsolutePath ?? string.Empty;
            if (path.Contains("..") || path.StartsWith("/results", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            string candidateId = null;
            if (string.Equals(host, "youtu.be", StringComparison.Ordinal))
            {
                if (path.Length == 12 && path[0] == '/')
                {
                    candidateId = path.Substring(1);
                }
            }
            else if (string.Equals(path, "/watch", StringComparison.Ordinal))
            {
                candidateId = ExtractSingleQueryParam(uri.Query, "v");
            }

            if (string.IsNullOrEmpty(candidateId) || !VideoIdRegex.IsMatch(candidateId))
            {
                return false;
            }

            if (!_verifiedVideoIds.Contains(candidateId))
            {
                return false;
            }

            // Strictly reconstruct canonical URL — never forward raw input.
            canonicalUrl = "https://www.youtube.com/watch?v=" + candidateId;
            return true;
        }

        private static string ExtractSingleQueryParam(string query, string key)
        {
            if (string.IsNullOrEmpty(query) || query[0] != '?')
            {
                return null;
            }

            string[] pairs = query.Substring(1).Split('&');
            string found = null;
            for (int i = 0; i < pairs.Length; i++)
            {
                int eq = pairs[i].IndexOf('=');
                if (eq <= 0) continue;
                string k = pairs[i].Substring(0, eq);
                if (string.Equals(k, key, StringComparison.Ordinal))
                {
                    if (found != null)
                    {
                        return null; // duplicate param rejected
                    }
                    found = pairs[i].Substring(eq + 1);
                }
            }
            return found;
        }
    }
}
