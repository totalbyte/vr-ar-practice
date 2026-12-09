using UnityEngine;

/// приглушує зовнішнє джерело (музика на терасі), коли слухач у приміщенні:
/// звук стає тихішим і «глухішим», ніби чути крізь двері (фільтр низьких частот).
/// Працює разом з MaxDistanceFade: той щокадру в Update виставляє гучність,
/// а цей скрипт у LateUpdate множить її на коефіцієнт приміщення.
[RequireComponent(typeof(AudioSource), typeof(AudioLowPassFilter), typeof(MaxDistanceFade))]
public class IndoorMuffle : MonoBehaviour
{
    [SerializeField] private Bounds[] indoorZones;                       // приміщення у світових координатах
    [SerializeField, Range(0f, 1f)] private float indoorVolume = 0.35f;  // множник гучності всередині
    [SerializeField] private float indoorCutoff = 1800f;                 // зріз частот усередині, Гц
    [SerializeField] private float outdoorCutoff = 22000f;               // назовні фільтр нічого не зрізає
    [SerializeField] private float fadeTime = 1f;                        // час переходу двері ↔ зал, с

    private AudioSource audioSource;
    private AudioLowPassFilter lowPass;
    private Transform listener;
    private float indoorBlend; // 0 — надворі, 1 — у приміщенні

    private void Awake()
    {
        audioSource = GetComponent<AudioSource>();
        lowPass = GetComponent<AudioLowPassFilter>();
    }

    private void Start()
    {
        // «вуха» гравця — AudioListener на камері XR Origin
        AudioListener audioListener = FindFirstObjectByType<AudioListener>();
        if (audioListener != null) listener = audioListener.transform;
        indoorBlend = IsInside() ? 1f : 0f; // без переходу на старті
    }

    private void LateUpdate()
    {
        float target = IsInside() ? 1f : 0f;
        indoorBlend = Mathf.MoveTowards(indoorBlend, target, Time.deltaTime / Mathf.Max(fadeTime, 0.01f));

        audioSource.volume *= Mathf.Lerp(1f, indoorVolume, indoorBlend);
        // частоту інтерполюємо в логарифмічному масштабі — так перехід звучить рівномірно
        lowPass.cutoffFrequency = Mathf.Exp(Mathf.Lerp(Mathf.Log(outdoorCutoff), Mathf.Log(indoorCutoff), indoorBlend));
    }

    private bool IsInside()
    {
        if (listener == null || indoorZones == null) return false;
        foreach (Bounds zone in indoorZones)
        {
            if (zone.Contains(listener.position)) return true;
        }
        return false;
    }

    // межі приміщень видно у Scene View при виділенні об'єкта
    private void OnDrawGizmosSelected()
    {
        if (indoorZones == null) return;
        Gizmos.color = new Color(1f, 0.6f, 0.2f, 0.8f);
        foreach (Bounds zone in indoorZones) Gizmos.DrawWireCube(zone.center, zone.size);
    }
}
