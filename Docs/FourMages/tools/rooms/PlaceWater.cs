using System; using System.Collections.Generic; using System.Globalization; using System.IO; using System.Linq; using System.Reflection;
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine.SceneManagement; using ConceptGames.FourMages;
/// <summary>Puts the maps of the water and the turning wheel into the rooms of NorthWalk, in place of the painted water.</summary>
public static class PlaceWater {
  const string Art="Assets/Games/FourMages/Art/"; static readonly Dictionary<string,string> Rooms=new(){{"NorthWalk","The North Walk"},{"Ossuary","The Ossuary"},{"DrownedWorks","The Drowned Works"}};
  static void Import(string path,bool map){ var i=(TextureImporter)AssetImporter.GetAtPath(path); i.textureType=TextureImporterType.Sprite; i.spritePixelsPerUnit=16; i.filterMode=FilterMode.Point; i.mipmapEnabled=false; i.textureCompression=TextureImporterCompression.Uncompressed; i.sRGBTexture=!map; i.alphaIsTransparency=!map; i.npotScale=TextureImporterNPOTScale.None; i.wrapMode=TextureWrapMode.Clamp;
    var s=new TextureImporterSettings(); i.ReadTextureSettings(s); s.spriteMeshType=SpriteMeshType.FullRect; s.spriteAlignment=(int)SpriteAlignment.BottomLeft; s.spriteGenerateFallbackPhysicsShape=false; i.SetTextureSettings(s);
    i.spriteImportMode=SpriteImportMode.Single;
    i.SaveAndReimport(); }
  static Material Mat(string name){ string p=Art+name+".mat"; var m=AssetDatabase.LoadAssetAtPath<Material>(p); if(m==null){ m=new Material(AssetDatabase.LoadAssetAtPath<Shader>(Art+name+".shader")); AssetDatabase.CreateAsset(m,p); } return m; }
  public static string Go(){ AssetDatabase.Refresh(); string dir=Art+"Floors/Water/"; foreach(var f in Directory.GetFiles(dir,"*.png")){ string p=f.Replace('\\','/'); Import(p,!p.Contains("/wheel_turn")); }
    var scene=EditorSceneManager.OpenScene("Assets/Games/FourMages/NorthWalk.unity"); var level=scene.GetRootGameObjects().First(g=>g.name=="Level").transform; var water=Mat("Water"); var lit=AssetDatabase.LoadAssetAtPath<Material>(Art+"SpriteLit.mat"); int gone=0,made=0;
    foreach(var room in Rooms.Values){ var moving=level.Find(room+"/Moving"); foreach(var t in moving.Cast<Transform>().Where(t=>t.name=="Water"||t.name=="Water wheel").ToArray()){ gone++; UnityEngine.Object.DestroyImmediate(t.gameObject); } }
    foreach(var line in File.ReadAllLines(Application.dataPath+"/../../env/places.txt")){ var c=line.Split(';'); if(c.Length<5) continue; var moving=level.Find(Rooms[c[0]]+"/Moving"); int kind=int.Parse(c[4]);
      var g=new GameObject(kind==2?"Water wheel":"Water"); g.transform.SetParent(moving,false); g.transform.localPosition=new Vector3(float.Parse(c[2],CultureInfo.InvariantCulture),float.Parse(c[3],CultureInfo.InvariantCulture)); var r=g.AddComponent<SpriteRenderer>(); made++;
      if(kind==2){ var all=Enumerable.Range(0,16).Select(k=>AssetDatabase.LoadAssetAtPath<Sprite>(dir+"wheel_turn"+k.ToString("00")+".png")).ToArray(); r.sprite=all[0]; r.sharedMaterial=lit; r.sortingOrder=-99; var l=g.AddComponent<LoopingSprite>(); var so=new SerializedObject(l); var fr=so.FindProperty("strip.frames"); fr.arraySize=all.Length; for(int i=0;i<all.Length;i++) fr.GetArrayElementAtIndex(i).objectReferenceValue=all[i]; so.FindProperty("framesPerSecond").floatValue=8; so.ApplyModifiedPropertiesWithoutUndo(); }
      else { r.sprite=AssetDatabase.LoadAssetAtPath<Sprite>(dir+c[1]+".png"); r.sharedMaterial=water; r.sortingOrder=kind==1?-97:-98; } }
    EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets(); return $"gone {gone} made {made}"; }
}
