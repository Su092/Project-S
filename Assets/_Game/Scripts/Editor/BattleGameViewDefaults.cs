using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;

// Unity stores the Game view's selected resolution in a per-user window layout.
[InitializeOnLoad]
internal static class BattleGameViewDefaults
{
    const BindingFlags Members = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.FlattenHierarchy;
    static string Key => "Battle.FullHD.GameView." + Application.dataPath;
    static BattleGameViewDefaults()
    {
        if (!Application.isBatchMode && !EditorPrefs.GetBool(Key)) EditorApplication.update += ApplyWhenReady;
    }

    static void ApplyWhenReady()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        var asm = typeof(Editor).Assembly;
        var type = asm.GetType("UnityEditor.GameView");
        var windows = Resources.FindObjectsOfTypeAll(type);
        if (windows.Length == 0) return;
        EditorApplication.update -= ApplyWhenReady;
        try
        {
            var sizesType = asm.GetType("UnityEditor.GameViewSizes");
            var sizes = sizesType.GetProperty("instance", Members).GetValue(null);
            var group = sizesType.GetProperty("currentGroup", Members).GetValue(sizes);
            var getSize = group.GetType().GetMethod("GetGameViewSize", Members);
            int count = (int)group.GetType().GetMethod("GetTotalCount", Members).Invoke(group, null);
            int index = 0;
            for (; index < count; index++)
            {
                var size = getSize.Invoke(group, new object[] { index });
                var t = size.GetType();
                if ((int)t.GetProperty("width", Members).GetValue(size) == 1920 &&
                    (int)t.GetProperty("height", Members).GetValue(size) == 1080) break;
            }
            if (index == count)
            {
                var fixedSize = Enum.Parse(asm.GetType("UnityEditor.GameViewSizeType"), "FixedResolution");
                var size = Activator.CreateInstance(asm.GetType("UnityEditor.GameViewSize"), Members, null,
                    new object[] { fixedSize, 1920, 1080, "Battle Full HD" }, null);
                group.GetType().GetMethod("AddCustomSize", Members).Invoke(group, new[] { size });
                sizesType.GetMethod("SaveToHDD", Members)?.Invoke(sizes, null);
            }
            foreach (var window in windows)
            {
                type.GetProperty("selectedSizeIndex", Members).SetValue(window, index);
                ((EditorWindow)window).Repaint();
            }
            EditorPrefs.SetBool(Key, true);
        }
        catch (Exception e) { Debug.LogWarning("Could not select Full HD in Game view: " + e.Message); }
    }
}
