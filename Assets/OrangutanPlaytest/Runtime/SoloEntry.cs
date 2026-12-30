using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Orangutan.Playtest
{
    // Leaves the playtest room for the offline game. Nothing here waits for a network or a service.
    public sealed class SoloEntry : MonoBehaviour
    {
#if UNITY_EDITOR
        [SerializeField, Tooltip("The offline game scene. It must also be in the scene list of the build")]
        private UnityEditor.SceneAsset offlineScene;
#endif
        [SerializeField, HideInInspector] private string offlineScenePath = "";
        [SerializeField, Tooltip("The network root of this scene. It outlives scene changes, so solo removes it first")]
        private NetworkManager manager;

        private bool isLoading;

        public string OfflineScenePath => offlineScenePath;

        public void PlayOffline()
        {
            if (isLoading)
            {
                return;
            }
            if (string.IsNullOrEmpty(offlineScenePath) || !Application.CanStreamedLevelBeLoaded(offlineScenePath))
            {
                Debug.LogError($"SoloEntry on {name}: Offline Scene '{offlineScenePath}' is not in the scene list. Assign it and add it to the build profile.", this);
                return;
            }
            isLoading = true;
            if (manager != null)
            {
                // Unity Netcode marks its manager DontDestroyOnLoad. Left alone it would sit in the solo game.
                Destroy(manager.gameObject);
            }
            SceneManager.LoadSceneAsync(offlineScenePath, LoadSceneMode.Single);
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            // Players cannot hold a scene asset, so its path is stored next to it.
            offlineScenePath = offlineScene != null ? UnityEditor.AssetDatabase.GetAssetPath(offlineScene) : "";
        }
#endif
    }
}
