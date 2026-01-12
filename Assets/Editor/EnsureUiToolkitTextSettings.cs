#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

[InitializeOnLoad]
internal static class EnsureUiToolkitTextSettings
{
    private const string TextSettingsPath = "Assets/Settings/UI/UiToolkitTextSettings.asset";
    private const string PanelSettingsPath = "Assets/Settings/UI/HudPanelSettings.asset";

    static EnsureUiToolkitTextSettings()
    {
        var textSettings = AssetDatabase.LoadAssetAtPath<PanelTextSettings>(TextSettingsPath);
        if (textSettings == null)
        {
            textSettings = ScriptableObject.CreateInstance<PanelTextSettings>();
            AssetDatabase.CreateAsset(textSettings, TextSettingsPath);
        }

        var panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelSettingsPath);
        if (panelSettings != null && panelSettings.textSettings != textSettings)
        {
            panelSettings.textSettings = textSettings;
            EditorUtility.SetDirty(panelSettings);
            AssetDatabase.SaveAssets();
        }
    }
}
#endif
