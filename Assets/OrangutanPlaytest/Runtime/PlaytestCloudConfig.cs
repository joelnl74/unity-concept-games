using System;
using System.Text.RegularExpressions;
using UnityEngine;

namespace Orangutan.Playtest
{
    // Store only public routing metadata. Never store an invite, API key or token here.
    [CreateAssetMenu(menuName = "Orangutan/Playtest Cloud Config")]
    public sealed class PlaytestCloudConfig : ScriptableObject
    {
        [SerializeField, Tooltip("Enable only after checking the Unity project, test environment and billing.")]
        private bool enablePrivateRelay;

        [SerializeField, Tooltip("Full Unity Cloud Project ID from the selected project's Settings.")]
        private string expectedProjectId = "";

        [SerializeField, Tooltip("Exact non-production Unity environment name, not the environment ID.")]
        private string environmentName = "playtest";

        public bool EnablePrivateRelay => enablePrivateRelay;
        public string EnvironmentName => environmentName;
        public string TestProfile => "os_" + environmentName;

        public string BlockReason(string linkedProjectId)
        {
            if (!enablePrivateRelay)
            {
                return "Private Relay is off. Solo and local tests are available.";
            }
            if (!Guid.TryParse(expectedProjectId, out var expected) || expected == Guid.Empty ||
                !Guid.TryParse(linkedProjectId, out var linked) || linked != expected)
            {
                return "Cloud project mismatch. Check Services and the playtest config.";
            }
            // A conservative project convention. Never rename an existing environment to fit this gate.
            if (!Regex.IsMatch(environmentName ?? "", @"\A[a-z0-9][a-z0-9_-]{0,26}\z") ||
                Regex.IsMatch(environmentName ?? "", "(prod|live|release|default)"))
            {
                return "Choose a named test environment. Production and ambiguous names are blocked.";
            }
            return null;
        }
    }
}
