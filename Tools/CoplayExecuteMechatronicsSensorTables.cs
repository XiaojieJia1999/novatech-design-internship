#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

public static class CoplayExecuteMechatronicsSensorTables
{
    public static string Execute()
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        string validation = SetupEditableTeachingScreens.ValidateMechatronicsSensorTableText();
        Debug.Log(validation);
        return validation;
    }

    public static string Validate()
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        return SetupEditableTeachingScreens.ValidateMechatronicsSensorTableText();
    }
}
#endif
