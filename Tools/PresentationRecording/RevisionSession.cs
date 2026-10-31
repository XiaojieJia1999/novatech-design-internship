using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
public static class RevisionSession
{
 static string Root => Path.GetFullPath(Path.Combine(Application.dataPath,"..","output","recordings","presentation-20261027-revised"));
 static readonly string[] Keys = {"GameSave.ActiveSlotId","PlayerAvatar.SelectedAvatarId","PlayerAvatar.SelectedAvatarName","PlayerAvatar.PlayerDisplayName","PlayerAvatar.SelectedAvatarGender"};
 public static string Prepare() {
  if(EditorApplication.isPlaying) throw new InvalidOperationException("Prepare in Edit Mode.");
  Directory.CreateDirectory(Root);
  string path=Path.Combine(Root,"original-preferences.txt");
  if(!File.Exists(path)) File.WriteAllLines(path,Keys.Select(k=>k+"\t"+(PlayerPrefs.HasKey(k)?"1":"0")+"\t"+PlayerPrefs.GetString(k,"")));
  return File.ReadAllText(path);
 }
 public static string Restore() {
  if(EditorApplication.isPlaying) throw new InvalidOperationException("Restore in Edit Mode.");
  foreach(string line in File.ReadAllLines(Path.Combine(Root,"original-preferences.txt"))) {
   var p=line.Split('\t');
   if(p[1]=="1") PlayerPrefs.SetString(p[0],p[2]); else PlayerPrefs.DeleteKey(p[0]);
   if(p[0]=="GameSave.ActiveSlotId") SaveSlotManager.SetActiveSlot(p[2]);
  }
  PlayerPrefs.Save(); return "Restored this revision session's original preferences.";
 }
}
