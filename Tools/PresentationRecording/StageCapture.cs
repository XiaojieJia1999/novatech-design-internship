using System;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using Yarn.Unity;
public static class StagePresentationCapture {
 public static string LoadScene(string sceneName) { if(!Application.isPlaying) throw new InvalidOperationException("Requires Play Mode"); SceneManager.LoadSceneAsync(sceneName); return "Staging "+sceneName; }
 public static string StartStory() { var r=UnityEngine.Object.FindFirstObjectByType<DialogueRunner>(); if(r.IsDialogueRunning) throw new InvalidOperationException("Finish dialogue first"); r.StartDialogue("Start_Introduction"); return "Started authored story"; }
 public static string ClearDialogue() { UnityEngine.Object.FindFirstObjectByType<DialogueRunner>()?.Stop(); return "Stopped dialogue between takes"; }
 public static string ScrollReviewMap() {
   var scrolls=UnityEngine.Object.FindObjectsByType<UnityEngine.UI.ScrollRect>(FindObjectsInactive.Exclude,FindObjectsSortMode.None);
   foreach(var scroll in scrolls) if(scroll.vertical && scroll.content!=null && scroll.content.GetComponentsInChildren<TMPro.TMP_Text>().Any(t=>t.text.Contains("Signals & interfacing"))) {
     scroll.verticalNormalizedPosition=.4f;
     return "Scrolled the existing review map to its later submodules.";
   }
   throw new InvalidOperationException("Visible review map not found.");
 }
 public static string ReplaySignalsReview() {
   var flow=UnityEngine.Object.FindFirstObjectByType<TrainingReviewFlow>();
   typeof(TrainingReviewFlow).GetMethod("SelectUnit",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).Invoke(flow,new object[]{"mech_signals"});
   return "Selected Signals & interfacing for another actual practice visit.";
 }
}
