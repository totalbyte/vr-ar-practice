using UnityEngine;
using UnityEngine.Rendering;

/// один запечений стан освітлення зали (увімкнено або вимкнено):
/// копії лайтмап, значення light probes і кубмапи reflection probes.
/// Заповнюється інструментом Lab10.5 → Bake Hall Lighting (On + Off), вручну не редагується.
public class HallLightingSet : ScriptableObject
{
    public Texture2D[] lightmapColor;    // Lightmap-N_comp_light
    public Texture2D[] shadowMask;       // Lightmap-N_comp_shadowmask
    public float[] probeCoefficients;    // 27 чисел (SH L2: 3 кольори x 9) на кожен light probe
    public Texture[] reflections;        // у тому ж порядку, що й reflectionProbes у HallLightSwitch

    public LightmapData[] ToLightmaps()
    {
        var data = new LightmapData[lightmapColor.Length];
        for (int i = 0; i < data.Length; i++)
            data[i] = new LightmapData
            {
                lightmapColor = lightmapColor[i],
                shadowMask = shadowMask != null && i < shadowMask.Length ? shadowMask[i] : null
            };
        return data;
    }

    public SphericalHarmonicsL2[] ToProbes()
    {
        int n = probeCoefficients.Length / 27;
        var probes = new SphericalHarmonicsL2[n];
        for (int p = 0; p < n; p++)
            for (int c = 0; c < 3; c++)
                for (int k = 0; k < 9; k++)
                    probes[p][c, k] = probeCoefficients[p * 27 + c * 9 + k];
        return probes;
    }

    public static float[] FromProbes(SphericalHarmonicsL2[] probes)
    {
        var f = new float[probes.Length * 27];
        for (int p = 0; p < probes.Length; p++)
            for (int c = 0; c < 3; c++)
                for (int k = 0; k < 9; k++)
                    f[p * 27 + c * 9 + k] = probes[p][c, k];
        return f;
    }
}
