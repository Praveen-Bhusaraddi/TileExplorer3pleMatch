using System;
using UnityEngine;

namespace TileExplorer.Backend
{
    /// <summary>
    /// Client-safe Supabase configuration. Stores ONLY Project URL and public Publishable Key.
    /// Never store service_role or sb_secret keys here.
    /// </summary>
    [CreateAssetMenu(fileName = "SupabaseConfig", menuName = "TileExplorer/Backend/Supabase Config")]
    public sealed class SupabaseConfigSO : ScriptableObject
    {
        [SerializeField]
        private string projectUrl = string.Empty;

        [SerializeField]
        private string publishableKey = string.Empty;

        public string ProjectUrl => (projectUrl ?? string.Empty).Trim().TrimEnd('/');
        public string PublishableKey => (publishableKey ?? string.Empty).Trim();

        public bool IsConfigured =>
            !string.IsNullOrEmpty(ProjectUrl) &&
            !string.IsNullOrEmpty(PublishableKey) &&
            IsKeyClientSafe(PublishableKey);

        public void ConfigureEditorData(string url, string clientPublishableKey)
        {
            if (!IsKeyClientSafe(clientPublishableKey))
            {
                throw new InvalidOperationException("Refusing to store a service_role or sb_secret key in client SupabaseConfigSO.");
            }

            projectUrl = (url ?? string.Empty).Trim().TrimEnd('/');
            publishableKey = (clientPublishableKey ?? string.Empty).Trim();
        }

        public static bool IsKeyClientSafe(string key)
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                return false;
            }

            string trimmed = key.Trim();
            if (trimmed.StartsWith("sb_secret_", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            if (trimmed.IndexOf("service_role", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return false;
            }

            return true;
        }

        private void OnValidate()
        {
            projectUrl = (projectUrl ?? string.Empty).Trim().TrimEnd('/');
            publishableKey = (publishableKey ?? string.Empty).Trim();
            if (!string.IsNullOrEmpty(publishableKey) && !IsKeyClientSafe(publishableKey))
            {
                Debug.LogError("[SupabaseConfigSO] Secret/service_role keys must never be placed in Unity client assets. Clearing invalid key.");
                publishableKey = string.Empty;
            }
        }
    }
}
