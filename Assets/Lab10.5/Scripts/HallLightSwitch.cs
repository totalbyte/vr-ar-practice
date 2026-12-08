using System;
using UnityEngine;
using UnityEngine.Rendering;

/// вимикач світла в залі: підміняє запечені лайтмапи, light probes і відображення
/// між двома наборами (увімкнено / вимкнено) і гасить свічення ламп.
/// Світло тут не рахується в реальному часі — тому для Quest перемикання безкоштовне.
public class HallLightSwitch : MonoBehaviour
{
    [Serializable]
    public struct MaterialSwap
    {
        public Material on;   // матеріал, коли світло горить
        public Material off;  // той самий, але без свічення
    }

    [Header("Запечені стани (створює Lab10.5 → Bake Hall Lighting)")]
    [SerializeField] private HallLightingSet onSet;
    [SerializeField] private HallLightingSet offSet;

    [Header("Що перемикаємо")]
    [SerializeField] private Light[] hallLights;                // лампи зали: вимикаються лише під час запікання «вимкнено»
    [SerializeField] private ReflectionProbe[] reflectionProbes;
    [SerializeField] private Renderer[] glowRenderers;          // лампочки й абажури
    [SerializeField] private MaterialSwap[] materialSwaps;

    [Header("Сам вимикач")]
    [SerializeField] private Transform rocker;                  // клавіша
    [SerializeField] private float rockerAngle = 12f;
    [SerializeField] private AudioSource clickSource;

    [SerializeField] private bool isOn = true;

    private SphericalHarmonicsL2[] onProbes, offProbes;

    public Light[] HallLights => hallLights;
    public ReflectionProbe[] ReflectionProbes => reflectionProbes;
    public bool IsOn => isOn;

    private void Awake()
    {
        if (onSet != null && onSet.probeCoefficients != null) onProbes = onSet.ToProbes();
        if (offSet != null && offSet.probeCoefficients != null) offProbes = offSet.ToProbes();
        Apply(isOn, playSound: false);
    }

    // подія Select Entered у XRSimpleInteractable вимикача
    public void Toggle()
    {
        Apply(!isOn, playSound: true);
    }

    private void Apply(bool on, bool playSound)
    {
        isOn = on;
        var set = on ? onSet : offSet;
        var probes = on ? onProbes : offProbes;

        if (set != null && set.lightmapColor != null && set.lightmapColor.Length > 0)
        {
            LightmapSettings.lightmaps = set.ToLightmaps();

            if (probes != null && LightmapSettings.lightProbes != null && LightmapSettings.lightProbes.count == probes.Length)
                LightmapSettings.lightProbes.bakedProbes = probes;

            for (int i = 0; i < reflectionProbes.Length && i < set.reflections.Length; i++)
            {
                if (reflectionProbes[i] == null || set.reflections[i] == null) continue;
                reflectionProbes[i].mode = ReflectionProbeMode.Custom;
                reflectionProbes[i].customBakedTexture = set.reflections[i];
            }
        }
        else if (Application.isPlaying)
        {
            Debug.LogWarning("HallLightSwitch: освітлення ще не запечене в два набори — перемикаю лише свічення ламп");
        }

        foreach (var r in glowRenderers)
        {
            if (r == null) continue;
            var mats = r.sharedMaterials;
            for (int m = 0; m < mats.Length; m++)
                foreach (var s in materialSwaps)
                    if (mats[m] == s.on || mats[m] == s.off) mats[m] = on ? s.on : s.off;
            r.sharedMaterials = mats;
        }

        if (rocker != null) rocker.localRotation = Quaternion.Euler(on ? -rockerAngle : rockerAngle, 0, 0);
        if (playSound && clickSource != null) clickSource.Play();
    }
}
