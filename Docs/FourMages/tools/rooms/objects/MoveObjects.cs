using System; using System.Collections.Generic; using System.Globalization; using System.IO; using System.Linq; using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using ConceptGames.FourMages;
/// <summary>Moves, removes and adds loose objects in the scene from moves.txt beside the clone (apply.py writes it). A fire takes its lights with it. Run PlaceLight.Go after it, for shadows and reflections.</summary>
public static class MoveObjects {
  const float FireAbove=.76f;
  static readonly Dictionary<string,string> Titles=new Dictionary<string,string>{{"NorthWalk","The North Walk"},{"Ossuary","The Ossuary"},{"DrownedWorks","The Drowned Works"}};
  public static string Go(){
    var lines=File.ReadAllLines(Path.Combine(Application.dataPath,"../../moves.txt")).Where(l=>l.Length>0).ToArray();
    var scene=EditorSceneManager.OpenScene("Assets/Games/FourMages/NorthWalk.unity"); var level=scene.GetRootGameObjects().First(g=>g.name=="Level").transform;
    var rooms=level.GetComponentsInChildren<RoomView>(true); var room=rooms.First(r=>r.name==Titles[lines[0]]); var things=room.transform.Find("Things"); var lights=room.transform.Find("Lights"); int moved=0,removed=0,added=0,fires=0;
    FlameView Fire(Transform t){ var at=(Vector2)t.position+Vector2.up*FireAbove; return lights.GetComponentsInChildren<FlameView>(true).FirstOrDefault(f=>Vector2.Distance(f.transform.position,at)<.1f); }
    bool Burns(Transform t)=>t.GetComponentsInChildren<SpriteRenderer>(true).Any(r=>r.name.StartsWith("fire_"));
    foreach(var l in lines.Skip(1)){ var p=l.Split('|'); Vector3 To()=>new Vector3(Grid(p[2]),Grid(p[3]));
      if(p[0]=="add"){ string kind=p[1].Split(' ')[0]; var from=rooms.OrderByDescending(r=>r==room).SelectMany(r=>r.transform.Find("Things").Cast<Transform>().Select(t=>(r,t))).First(x=>x.t.name.StartsWith(kind+" "));
        var n=UnityEngine.Object.Instantiate(from.t.gameObject,things); n.name=p[1]; n.transform.position=To(); var see=n.GetComponent<SeeThrough>(); if(see!=null) Edit(room,"things",v=>v.Add(see)); added++;
        if(Burns(from.t)){ var at=(Vector2)from.t.position+Vector2.up*FireAbove; var f=from.r.transform.Find("Lights").GetComponentsInChildren<FlameView>(true).First(x=>Vector2.Distance(x.transform.position,at)<.1f); var c=UnityEngine.Object.Instantiate(f.gameObject,lights); c.name=f.name; c.transform.position=To()+Vector3.up*FireAbove; var view=c.GetComponent<FlameView>(); Edit(room,"flames",v=>v.Add(view)); fires++; } continue; }
      var t=things.Find(p[1]); if(t==null) throw new Exception("not found: "+p[1]); var fire=Burns(t)?Fire(t):null; if(Burns(t)&&fire==null) throw new Exception("no light for "+p[1]);
      if(p[0]=="move"){ var d=To()-t.position; d.z=0; t.position+=d; if(fire!=null){ fire.transform.position+=d; fires++; } moved++; }
      else { var see=t.GetComponent<SeeThrough>(); if(see!=null) Edit(room,"things",v=>v.Remove(see)); if(fire!=null){ Edit(room,"flames",v=>v.Remove(fire)); UnityEngine.Object.DestroyImmediate(fire.gameObject); fires++; } UnityEngine.Object.DestroyImmediate(t.gameObject); removed++; } }
    foreach(var n in new[]{"things","flames"}){ var a=new SerializedObject(room).FindProperty(n); for(int i=0;i<a.arraySize;i++) if(a.GetArrayElementAtIndex(i).objectReferenceValue==null) throw new Exception("empty place in "+n); }
    EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); return $"moved {moved} removed {removed} added {added} fires {fires}"; }
  /// <summary>The list has two decimals; objects stand on whole pixels, 16 to a metre.</summary>
  static float Grid(string t)=>Mathf.Round(float.Parse(t,CultureInfo.InvariantCulture)*16f)/16f;
  static void Edit(RoomView room,string list,Action<List<UnityEngine.Object>> change){ var o=new SerializedObject(room); var a=o.FindProperty(list); var v=Enumerable.Range(0,a.arraySize).Select(i=>a.GetArrayElementAtIndex(i).objectReferenceValue).ToList(); change(v); a.arraySize=v.Count; for(int i=0;i<v.Count;i++) a.GetArrayElementAtIndex(i).objectReferenceValue=v[i]; o.ApplyModifiedPropertiesWithoutUndo(); }
}
