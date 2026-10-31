// External recording helper; invokes the existing HUD control without editing scenes.
using System;
using System.Collections;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
public static class FinalShotActions
{
 static void Guard() { if(!Application.isPlaying || SessionState.GetString("NovaTech.PresentationRecording.Learning.slot", "") != SaveSlotManager.ActiveSlotId) throw new InvalidOperationException("Arm the dedicated recording profile first."); }
 static Button Handle() => UnityEngine.Object.FindObjectsByType<Button>(FindObjectsInactive.Exclude,FindObjectsSortMode.None).SingleOrDefault(b=>b.name=="CurtainHandle" && b.IsInteractable());
 static bool Hidden(Button b) => string.Join(" ",b.GetComponentsInChildren<TMP_Text>().Select(t=>t.text)).IndexOf("SHOW HUD",StringComparison.OrdinalIgnoreCase)>=0;
 public static string ShowHUD() { Guard(); var b=Handle(); if(b==null) return "No HUD in this scene."; if(Hidden(b)) b.onClick.Invoke(); return "Native HUD expanded."; }
 public static string HideHUD() { Guard(); var b=Handle(); if(b==null) return "No HUD in this scene."; if(!Hidden(b)) b.onClick.Invoke(); return "Native HUD collapsed."; }
 public static string FilmHideHUD() { Guard(); var b=Handle(); if(b==null) throw new InvalidOperationException("Native HUD button unavailable."); b.StartCoroutine(HideAfter(b)); return "Native HUD close scheduled after 1.4 seconds."; }
 public static string FilmHideHUDDelayed(float seconds) { Guard(); var b=Handle(); if(b==null) throw new InvalidOperationException("Native HUD button unavailable."); b.StartCoroutine(HideAfter(b,seconds)); return "Native HUD close scheduled after "+seconds+" seconds."; }
 static IEnumerator HideAfter(Button b, float seconds=1.4f) { yield return new WaitForSecondsRealtime(seconds); Guard(); if(b!=null && !Hidden(b)) b.onClick.Invoke(); }
 public static string Snapshot() { string p=System.IO.Path.GetFullPath("output/recordings/presentation-20261027-final/current.png"); ScreenCapture.CaptureScreenshot(p); return p; }
 public static string ClearTaskSelection() { Guard(); SessionState.EraseString("NovaTech.PresentationRecording.Learning.taskId"); return "Capture task selection cleared."; }
 public static string VerifyRestoredSession() => VerifySession("output/recordings/presentation-20261027-final");
 public static string VerifySpeechSession() => VerifySession("output/recordings/presentation-20261027-speech");
 public static string VerifyGuideSession() => VerifySession("output/recordings/presentation-20261027-guide");
 public static string VerifyNavigationSession() => VerifySession("output/recordings/presentation-20261027-navigation");
 static string VerifySession(string directory) {
  if(Application.isPlaying) throw new InvalidOperationException("Exit Play Mode first.");
  string root=System.IO.Path.GetFullPath(directory);
  foreach(string line in System.IO.File.ReadAllLines("output/recordings/presentation-20261027-unified/original-preferences.txt")) {
   var p=line.Split('\t'); if(PlayerPrefs.HasKey(p[0]) != (p[1]=="1") || (p[1]=="1" && PlayerPrefs.GetString(p[0],"")!=p[2])) throw new InvalidOperationException("Preference was not restored: "+p[0]);
  }
  var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
  var record=new Verification { verifiedUtc=DateTime.UtcNow.ToString("o"),preferencesRestored=true,playMode=Application.isPlaying,scenePath=scene.path,sceneDirty=scene.isDirty,activeSlot=SaveSlotManager.ActiveSlotId,compiling=EditorApplication.isCompiling };
  string value=JsonUtility.ToJson(record,true); System.IO.File.WriteAllText(System.IO.Path.Combine(root,"session-verification.json"),value); return value;
 }
 [Serializable] public class Verification { public string verifiedUtc,scenePath,activeSlot; public bool preferencesRestored,playMode,sceneDirty,compiling; }
 public static string InspectPlayer() { var p=UnityEngine.Object.FindFirstObjectByType<PlayerController2D>(); var c=p.GetComponent<Collider2D>(); var hits=new Collider2D[20]; int n=c.GetContacts(hits); return "bounds="+c.bounds+" position="+p.transform.position+" input="+p.moveAction?.action?.ReadValue<Vector2>()+" velocity="+p.GetComponent<Rigidbody2D>().linearVelocity+" blocked="+ConceptRoomPauseController.IsGameplayInputBlocked+" history="+DialogueHistoryManager.BlocksGameplayInput+" contacts="+string.Join(" | ",hits.Take(n).Select(h=>h.name+" "+h.bounds)); }
}

