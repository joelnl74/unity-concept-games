using UnityEditor; using UnityEditor.SceneManagement;
/// <summary>Takes the scene from the disk, so that pictures never show an older one that is still open.</summary>
public static class Open { public static string Go(){ AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport); var s=EditorSceneManager.OpenScene("Assets/Games/FourMages/NorthWalk.unity",OpenSceneMode.Single); return "open "+s.rootCount+" spray "+(UnityEngine.GameObject.Find("Spray")!=null); } }
