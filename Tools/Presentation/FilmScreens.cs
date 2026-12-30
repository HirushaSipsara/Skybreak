using System;using System.IO;using System.Linq;using System.Text;using System.Collections.Generic;using UnityEngine;using UnityEditor;
using Skybreak.Player;using Skybreak.LocalCombatLab;using Skybreak.Combat;using Skybreak.AI.SawanIS.VaultHound;using Skybreak.AI.RiftWarden;
// Walks through every screen in Play Mode and saves real Game-view screenshots to <temp>/screens/<tag>. Enter Play Mode (muted) first.
public static class FilmScreens{
 static IEnumerator<float> steps;static float until;static string dir;static StringBuilder log;static int errors;static string tag;
 public static string Main(string name){tag=name;dir=Path.Combine(Path.GetTempPath(),"screens",name);Directory.CreateDirectory(dir);foreach(var f in Directory.GetFiles(dir))File.Delete(f);log=new StringBuilder();errors=0;until=0;Application.runInBackground=true;Application.logMessageReceived+=Msg;steps=Script();EditorApplication.update+=Tick;return "filming screens";}
 static void Msg(string m,string s,LogType t){if(t==LogType.Error||t==LogType.Exception){errors++;if(errors<8)log.AppendLine("ERROR "+m+"\n"+s.Split('\n').FirstOrDefault());}}
 static void Tick(){if(!EditorApplication.isPlaying){Done();return;}if(Time.unscaledTime<until)return;try{if(!steps.MoveNext())Done();else until=Time.unscaledTime+steps.Current;}catch(Exception x){log.AppendLine("SCRIPT "+x);Done();}}
 static void Done(){EditorApplication.update-=Tick;Application.logMessageReceived-=Msg;log.AppendLine("errors "+errors+" screen "+Screen.width+"x"+Screen.height);File.WriteAllText(Path.Combine(Path.GetTempPath(),"screens_"+tag+".txt"),log+"DONE\n");}
 static void Shot(string n){ScreenCapture.CaptureScreenshot(Path.Combine(dir,n+".png"));}
 static void Click(string n){var b=UnityEngine.Object.FindObjectsByType<UnityEngine.UI.Button>().FirstOrDefault(x=>x.name==n&&x.isActiveAndEnabled);if(b==null){log.AppendLine("no button "+n);return;}b.onClick.Invoke();}
 static void Place(Transform t,Vector3 at,float yaw){var c=t.GetComponent<CharacterController>();c.enabled=false;t.SetPositionAndRotation(at,Quaternion.Euler(0,yaw,0));c.enabled=true;}
 static IEnumerator<float> Script(){
  while(MissionFlowController.Instance==null||MissionFlowController.Instance.State!=MissionState.MainMenu)yield return .1f;var f=MissionFlowController.Instance;var d=UnityEngine.Object.FindAnyObjectByType<LocalCombatDriver>();
  f.ShowControls();yield return .1f;f.CloseControls();yield return .75f;Shot("01_menu_typing");yield return .5f;Shot("02_menu_typing");yield return 3f;Shot("03_menu");yield return .4f;
  Click("FIELD MANUAL");yield return .6f;Shot("04_manual_typing");yield return 2.5f;Shot("05_manual");yield return .3f;Click("BACK");yield return .3f;Click("START MISSION");
  yield return .9f;Shot("06_intro1");yield return .7f;Shot("07_intro1");yield return 1.8f;Shot("08_intro1");yield return 1.6f;Shot("09_intro2");yield return 1.6f;Shot("10_intro2");yield return 2f;Shot("11_intro3");yield return 2f;Shot("12_intro3");yield return .3f;Click("SKIP  /  SPACE");
  yield return .45f;Shot("13_hud_start");yield return 2f;Shot("14_hud");yield return .3f;
  var court=(DamageSink[])typeof(ChamberReleaseController).GetField("area1Agents",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).GetValue(UnityEngine.Object.FindAnyObjectByType<ChamberReleaseController>());
  foreach(var g in court.Take(2))for(int i=0;i<4&&g.Alive;i++)g.ReceiveDamage(99999,d.transform);
  for(int i=0;i<4;i++){d.ShootFromView();yield return .25f;}d.vitals.ReceiveDamage(28,court.Last().transform);yield return .12f;Shot("15_hit");yield return .5f;for(int i=0;i<12;i++){d.ShootFromView();yield return .24f;}d.vitals.ReceiveDamage(45,court.Last().transform);yield return .7f;Shot("16_low");yield return .2f;
  d.Reload();yield return 1f;Shot("17_reload");yield return .2f;d.SetFirstPerson(false);yield return .5f;Shot("18_third");yield return .2f;d.SetFirstPerson(true);
  f.PauseMission();yield return .5f;Shot("19_pause_typing");yield return 1.5f;Shot("20_pause");yield return .3f;Click("RESUME MISSION");yield return .2f;
  d.vitals.health=100;Place(d.transform,d.boss.arenaCentre+new Vector3(0,.1f,-12),0);yield return 1.7f;Shot("21_boss_title");yield return 1.1f;Shot("22_boss_title");yield return 4f;Shot("23_boss_bar");yield return .2f;d.boss.DamagePart(RiftPart.LeftArm,999);yield return .8f;Shot("24_boss_hurt");yield return .2f;
  for(int i=0;i<30&&d.vitals.Alive;i++){d.vitals.ReceiveDamage(40,d.boss.transform);yield return .15f;}yield return .5f;Shot("25_defeat_typing");yield return 2f;Shot("26_defeat");yield return .3f;
  typeof(MissionFlowController).GetMethod("SetState",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).Invoke(f,new object[]{MissionState.Victory});yield return .9f;Shot("27_victory_typing");yield return 2.5f;Shot("28_victory");yield return .5f;
 }
}
