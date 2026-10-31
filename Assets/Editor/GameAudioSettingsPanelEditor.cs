using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(GameAudioSettingsPanel))]
public sealed class GameAudioSettingsPanelEditor : Editor
{
    public const string DefaultsAssetPath = "Assets/Resources/Audio/GameAudioSettingsDefaults.asset";

    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Shared First-launch Voice Defaults", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox("These defaults apply in every scene only when the corresponding player preference has not been saved. Changing the visible UI Toggle values does not change the defaults.", MessageType.Info);
        var defaults = AssetDatabase.LoadAssetAtPath<GameAudioSettingsDefaults>(DefaultsAssetPath);
        if (defaults == null)
        {
            if (GUILayout.Button("Create Shared Voice Defaults")) CreateSharedDefaults();
            return;
        }

        using (new EditorGUI.DisabledScope(true))
            EditorGUILayout.ObjectField("Shared Defaults", defaults, typeof(GameAudioSettingsDefaults), false);
        using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
        {
            var settings = new SerializedObject(defaults);
            settings.Update();
            EditorGUILayout.PropertyField(settings.FindProperty("humanVoiceEnabled"), new GUIContent("Human Voice"));
            EditorGUILayout.PropertyField(settings.FindProperty("humanVoiceVolume"), new GUIContent("Voice Volume"));
            EditorGUILayout.PropertyField(settings.FindProperty("offlineMode"), new GUIContent("Offline Mode"));
            EditorGUILayout.PropertyField(settings.FindProperty("voiceEngine"), new GUIContent("Voice Engine"));
            settings.ApplyModifiedProperties();
        }
    }

    // Explicit, idempotent creation. Never overwrites an existing configuration or scene.
    public static GameAudioSettingsDefaults CreateSharedDefaults()
    {
        var defaults = AssetDatabase.LoadAssetAtPath<GameAudioSettingsDefaults>(DefaultsAssetPath);
        if (defaults != null) return defaults;
        EnsureFolder("Assets/Resources");
        EnsureFolder("Assets/Resources/Audio");
        defaults = CreateInstance<GameAudioSettingsDefaults>();
        AssetDatabase.CreateAsset(defaults, DefaultsAssetPath);
        AssetDatabase.SaveAssetIfDirty(defaults);
        return defaults;
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        int separator = path.LastIndexOf('/');
        AssetDatabase.CreateFolder(path.Substring(0, separator), path.Substring(separator + 1));
    }

    [MenuItem("Tools/Audio/Edit Shared Voice Defaults")]
    public static void EditSharedDefaults()
    {
        Selection.activeObject = CreateSharedDefaults();
        EditorGUIUtility.PingObject(Selection.activeObject);
    }
}
