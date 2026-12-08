using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// запікає світло зали двічі — з вимкненими лампами і з увімкненими —
/// і зберігає копії результатів у два набори HallLightingSet для HallLightSwitch.
/// Порядок: спочатку «вимкнено», потім «увімкнено», щоб власні дані сцени лишились у стані «увімкнено».
public static class HallLightingBaker
{
    const string Root = "Assets/Lab10.5/Lighting";

    [MenuItem("Lab10.5/Bake Hall Lighting (On + Off)")]
    public static void BakeBoth()
    {
        var sw = Object.FindAnyObjectByType<HallLightSwitch>();
        if (sw == null) { EditorUtility.DisplayDialog("Hall lighting", "У сцені немає HallLightSwitch.", "OK"); return; }
        if (Lightmapping.isRunning) { EditorUtility.DisplayDialog("Hall lighting", "Запікання вже йде.", "OK"); return; }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        var lights = sw.HallLights;
        var wasEnabled = new bool[lights.Length];
        for (int i = 0; i < lights.Length; i++) wasEnabled[i] = lights[i] != null && lights[i].enabled;

        try
        {
            // 1) вимкнено
            SetLights(lights, false);
            if (!Lightmapping.Bake()) { Debug.LogError("[HallLighting] запікання «вимкнено» не вдалося"); return; }
            var offLayout = Layout();
            var offSet = Capture(sw, "HallOff", copy: true);

            // 2) увімкнено (стан, у якому сцена й лишиться)
            SetLights(lights, true);
            if (!Lightmapping.Bake()) { Debug.LogError("[HallLighting] запікання «увімкнено» не вдалося"); return; }
            var onLayout = Layout();
            var onSet = Capture(sw, "HallOn", copy: false);   // власні дані сцени — без копій, щоб не дублювати текстури в білді

            int mismatch = 0;
            foreach (var kv in onLayout)
                if (!offLayout.TryGetValue(kv.Key, out var o) || o != kv.Value) mismatch++;
            if (mismatch > 0 || onSet.lightmapColor.Length != offSet.lightmapColor.Length
                || onSet.probeCoefficients.Length != offSet.probeCoefficients.Length)
            {
                Debug.LogError($"[HallLighting] розкладка лайтмап у двох запіканнях різна ({mismatch} об'єктів) — набори не сумісні. Запусти ще раз.");
                return;
            }

            var so = new SerializedObject(sw);
            so.FindProperty("onSet").objectReferenceValue = onSet;
            so.FindProperty("offSet").objectReferenceValue = offSet;
            so.ApplyModifiedProperties();
            EditorSceneManager.MarkSceneDirty(sw.gameObject.scene);
            EditorSceneManager.SaveScene(sw.gameObject.scene);
            Debug.Log($"[HallLighting] готово: {onSet.lightmapColor.Length} лайтмап, {onSet.probeCoefficients.Length / 27} light probes, {onSet.reflections.Length} reflection probes у кожному наборі");
        }
        finally
        {
            for (int i = 0; i < lights.Length; i++) if (lights[i] != null) lights[i].enabled = wasEnabled[i];
        }
    }

    static void SetLights(Light[] lights, bool on)
    {
        foreach (var l in lights) if (l != null) l.enabled = on;
    }

    // де кожен статичний об'єкт лежить на лайтмапах — має збігатися в обох запіканнях
    static Dictionary<MeshRenderer, (int, Vector4)> Layout()
    {
        var d = new Dictionary<MeshRenderer, (int, Vector4)>();
        foreach (var r in Object.FindObjectsByType<MeshRenderer>())
            if (r.lightmapIndex >= 0 && r.lightmapIndex < 0xFFFE) d[r] = (r.lightmapIndex, r.lightmapScaleOffset);
        return d;
    }

    static HallLightingSet Capture(HallLightSwitch sw, string name, bool copy)
    {
        string dir = $"{Root}/{name}";
        if (AssetDatabase.IsValidFolder(dir)) AssetDatabase.DeleteAsset(dir);
        if (!AssetDatabase.IsValidFolder(Root)) AssetDatabase.CreateFolder("Assets/Lab10.5", "Lighting");
        AssetDatabase.CreateFolder(Root, name);

        var maps = LightmapSettings.lightmaps;
        var set = ScriptableObject.CreateInstance<HallLightingSet>();
        set.lightmapColor = new Texture2D[maps.Length];
        set.shadowMask = new Texture2D[maps.Length];
        for (int i = 0; i < maps.Length; i++)
        {
            set.lightmapColor[i] = copy ? CopyTexture<Texture2D>(maps[i].lightmapColor, dir) : maps[i].lightmapColor;
            set.shadowMask[i] = copy ? CopyTexture<Texture2D>(maps[i].shadowMask, dir) : maps[i].shadowMask;
        }

        var probes = LightmapSettings.lightProbes;
        set.probeCoefficients = probes != null ? HallLightingSet.FromProbes(probes.bakedProbes) : new float[0];

        var rps = sw.ReflectionProbes;
        set.reflections = new Texture[rps.Length];
        for (int i = 0; i < rps.Length; i++)
            set.reflections[i] = rps[i] == null ? null : copy ? CopyTexture<Texture>(rps[i].bakedTexture, dir) : rps[i].bakedTexture;

        AssetDatabase.CreateAsset(set, $"{dir}/{name}.asset");
        AssetDatabase.SaveAssets();
        return set;
    }

    static T CopyTexture<T>(Texture src, string dir) where T : Texture
    {
        if (src == null) return null;
        string from = AssetDatabase.GetAssetPath(src);
        string to = $"{dir}/{Path.GetFileName(from)}";
        if (!AssetDatabase.CopyAsset(from, to)) { Debug.LogError($"[HallLighting] не вдалося скопіювати {from}"); return null; }
        return AssetDatabase.LoadAssetAtPath<T>(to);
    }
}
