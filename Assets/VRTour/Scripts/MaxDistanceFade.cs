using UnityEngine;

/// З Volume Rolloff = Logarithmic Unity перестає згасати звук на Max Distance
/// і далі відтворює його на сталій гучності (≈ Min Distance / Max Distance від Volume).
/// Скрипт плавно глушить джерело, коли слухач відходить за Max Distance,
/// тож за межею звук справді зникає. Сама крива затухання лишається логарифмічною.
[RequireComponent(typeof(AudioSource))]
public class MaxDistanceFade : MonoBehaviour
{
    [SerializeField] private float fadeLength = 1f; // за скільки метрів після Max Distance звук стихає до нуля

    private AudioSource audioSource;
    private Transform listener;
    private float baseVolume;

    private void Awake()
    {
        audioSource = GetComponent<AudioSource>();
        baseVolume = audioSource.volume; // гучність з Inspector
    }

    private void Start()
    {
        // «вуха» гравця — AudioListener на камері XR Origin
        AudioListener audioListener = FindFirstObjectByType<AudioListener>();
        if (audioListener != null) listener = audioListener.transform;
    }

    private void Update()
    {
        if (listener == null) return;

        float distance = Vector3.Distance(listener.position, transform.position);
        float beyondMax = distance - audioSource.maxDistance;
        float factor = beyondMax <= 0f ? 1f : 1f - Mathf.Clamp01(beyondMax / Mathf.Max(fadeLength, 0.01f));
        audioSource.volume = baseVolume * factor;
    }

    // сіра сфера — межа, за якою звук повністю стихає (Max Distance + fadeLength)
    private void OnDrawGizmosSelected()
    {
        AudioSource source = GetComponent<AudioSource>();
        if (source == null) return;
        Gizmos.color = new Color(0.6f, 0.6f, 0.6f, 0.5f);
        Gizmos.DrawWireSphere(transform.position, source.maxDistance + fadeLength);
    }
}
