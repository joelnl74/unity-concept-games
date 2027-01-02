using System; using System.Linq; using System.Reflection; using System.Threading.Tasks; using UnityEngine; using UnityEngine.UIElements; using ConceptGames.FourMages;
/// <summary>One picture per room, calm, and with a few enemies.</summary>
public static class Look {
  static RenderTexture cam; static Texture2D tex; static FourMagesGame G()=>UnityEngine.Object.FindAnyObjectByType<FourMagesGame>();
  static readonly (string,int,Vector2)[] P={("walk",0,new(-5f,8.5f)),("moon",0,new(-7.5f,-13f)),("bell",0,new(23f,-10f)),("sun",1,new(-31.5f,-15)),("nave",1,new(-8f,6.5f)),("lion",1,new(3,-12)),("sluice",2,new(-7f,1.5f)),("channel",2,new(-4f,-9f)),("wheel",2,new(-5f,20f)),("valve",2,new(15f,-11f)),("anchor",2,new(-39,-8.5f)),("falls",2,new(-5.5f,5.5f)),("turning",2,new(-4.5f,26.5f)),("boss",2,new(33.5f,17f))};
  static void Snap(string n){ var o=RenderTexture.active; RenderTexture.active=cam; tex.ReadPixels(new Rect(0,0,1920,1080),0,0); tex.Apply(); RenderTexture.active=o; System.IO.Directory.CreateDirectory(Application.dataPath+"/../../shots"); System.IO.File.WriteAllBytes(Application.dataPath+"/../../shots/"+n+".png",tex.EncodeToPNG()); }
  static async Task To(int f){ var b=G().Battle; if(b.RoomNumber==f) return; typeof(Battle).GetMethod("Travel",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(b,new object[]{f}); float e=Time.time+6; while((b.RoomNumber!=f||b.Phase!=BattlePhase.Exploring)&&Time.time<e) await Awaitable.NextFrameAsync(); }
  static async Task Run(string pre,string[] only,bool fight){ if(cam==null){ cam=new RenderTexture(1920,1080,24); tex=new Texture2D(1920,1080,TextureFormat.RGB24,false); } Camera.main.targetTexture=cam; await Awaitable.WaitForSecondsAsync(2.5f); var b=G().Battle;
    foreach(var (n,f,p) in P){ if(only!=null&&!only.Contains(n)) continue; await To(f); b.Crowd.BeatAll(); foreach(var m in b.Mages) m.Place(p+new Vector2((m.Slot-1.5f)*1.5f,-1f+(m.Slot%2)*.6f)); await Awaitable.WaitForSecondsAsync(1.1f); Snap(pre+n);
      if(fight){ for(int i=0;i<14;i++) b.Crowd.TrySpawn(p+new Vector2(Mathf.Cos(i*.45f)*(4+i%3),Mathf.Sin(i*.45f)*(3+i%3)),i%5==4?EnemyKind.Brute:i%5==3?EnemyKind.Archer:EnemyKind.Skeleton); await Awaitable.WaitForSecondsAsync(.5f); Snap(pre+n+"_f"); b.Crowd.BeatAll(); } } }
  static string Pre()=>System.IO.File.ReadAllText(Application.dataPath+"/../../env/pre.txt").Trim();
  public static async Task<string> All(){ var w=Pre().Split(' '); await Run(w[0],w.Length>1?w[1].Split(','):null,false); return "ok"; }
  public static async Task<string> Fights(){ var w=Pre().Split(' '); await Run(w[0],w.Length>1?w[1].Split(','):null,true); return "ok"; }
  public static async Task<string> Motion(){ var w=Pre().Split(' '); await Run(w[0],new[]{w[1]},false); Time.captureFramerate=10; for(int i=0;i<24;i++){ await Awaitable.NextFrameAsync(); Snap("m_"+w[1]+i.ToString("00")); } Time.captureFramerate=0; return "ok"; }
}
