using System;
using UnityEditor;
using UnityEngine;

namespace Orangutan.Playtest.Editor
{
    public static class CheckCloudRouting
    {
        [MenuItem("Tools/Orangutan/Check cloud routing")]
        public static void Check()
        {
            var config = ScriptableObject.CreateInstance<PlaytestCloudConfig>();
            try
            {
                var serialized = new SerializedObject(config);
                var toggle = serialized.FindProperty("enablePrivateRelay");
                var expected = serialized.FindProperty("expectedProjectId");
                var name = serialized.FindProperty("environmentName");
                string id = Guid.NewGuid().ToString();
                expected.stringValue = id;
                name.stringValue = "playtest";
                toggle.boolValue = false;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                AssertGate(config, id, false);
                toggle.boolValue = true;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                AssertGate(config, "", false);
                AssertGate(config, Guid.NewGuid().ToString(), false);
                AssertGate(config, id, true);
                foreach (var invalid in new[] { "", "prod", "production", "Production", "live", "default",
                             "release", "qa:bad", "play test", new string('a', 28) })
                {
                    name.stringValue = invalid;
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                    AssertGate(config, id, false);
                }
                name.stringValue = "orangutan-playtest";
                serialized.ApplyModifiedPropertiesWithoutUndo();
                AssertGate(config, id, true);
                if (config.TestProfile != "os_orangutan-playtest")
                {
                    throw new InvalidOperationException("Unexpected playtest profile.");
                }
                Debug.Log("Cloud routing checks passed on temporary data. No network or billing check was performed.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(config);
            }
        }

        private static void AssertGate(PlaytestCloudConfig config, string project, bool allow)
        {
            if ((config.BlockReason(project) == null) != allow)
            {
                throw new InvalidOperationException("Playtest Cloud routing check failed.");
            }
        }
    }
}
