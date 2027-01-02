using System.Linq; using System.Reflection; using UnityEngine; using ConceptGames.FourMages;
public static class BossWall {
 static object F(object o,string n)=>o.GetType().GetField(n,BindingFlags.NonPublic|BindingFlags.Instance).GetValue(o);
 public static string Go(){ UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Games/FourMages/NorthWalk.unity"); var g=Object.FindObjectsByType<FourMagesGame>(FindObjectsInactive.Include)[0];
  var mage=((MageConfig)F(g,"mageConfig")).ToSettings(); var enemy=((EnemyConfig)F(g,"enemyConfig")).ToSettings(); var war=((WarriorConfig)F(g,"warriorConfig")).ToSettings(); var floors=(FloorConfig[])F(g,"floorConfigs"); var fl=floors.Last().ToSettings();
  var area=fl.Areas.First(a=>a.title=="Bell court").rect; string o="court "+area; int through=0,runs=0; var swarm=((SwarmConfig)F(g,"swarmConfig")).ToSettings();
  var hero=new HeroSettings(HeroClass.Warrior,mage);
  for(int c=0;c<4;c++) for(int seed=0;seed<12;seed++){ runs++; var rnd=new System.Random(seed*7+c); var arena=new Arena(swarm.Rooms[0],fl.Grid); var crowd=new EnemyCrowd(enemy,arena,new BattleScore(4),new System.Random(seed));
   var corner=new Vector2(c%2==0?area.xMax-2.5f:area.xMin+2.5f,c<2?area.yMax-2.5f:area.yMin+2.5f); crowd.TrySpawn(corner,EnemyKind.Boss); int b=crowd.FindBoss();
   var heroes=new[]{new Mage(0,true,hero,arena.KeepInside(area.center,.4f,true)),new Mage(1,true,hero,arena.KeepInside(area.center+Vector2.right,.4f,true))}; var aim=new Vector2[2]; var keep=typeof(EnemyCrowd).GetMethod("KeepApart",BindingFlags.NonPublic|BindingFlags.Instance);
   Vector2 last=crowd.Enemies[b].Position; for(int i=0;i<10000;i++){ for(int h=0;h<2;h++){ if(i%25==0) aim[h]=(rnd.NextDouble()<.7?crowd.Enemies[b].Position:corner)+new Vector2((float)rnd.NextDouble()*3-1.5f,(float)rnd.NextDouble()*3-1.5f); var d=Vector2.ClampMagnitude(aim[h]-heroes[h].Position,1)*.1f; heroes[h].Place(arena.KeepInside(heroes[h].Position+d,.4f,true)); }
    keep.Invoke(crowd,new object[]{heroes}); var p=crowd.Enemies[b].Position; bool outside=!arena.CanSee(last,p)||(p-last).magnitude>2.2f; if(outside){ through++; if(through<8) o+=$"\n corner {c} seed {seed} after {i*.02f:0}s from {last} to {p}"; break; } last=p; } }
  return o+$"\n through {through} of {runs}"; } }
