using UnityEngine;

/// амбієнт зони: фоновий 2D-звук, гучність якого плавно змінюється
/// залежно від того, чи гравець (AudioListener) перебуває всередині зони.
/// Приклад: гомін кав'ярні голосний у приміщенні й ледь чутний на терасі.
[RequireComponent(typeof(AudioSource))]
public class AmbientZone : MonoBehaviour
{
    [SerializeField] private Bounds[] zones;                          // межі зони у світових координатах
    [SerializeField, Range(0f, 1f)] private float insideVolume = 0.5f;  // гучність, коли гравець у зоні
    [SerializeField, Range(0f, 1f)] private float outsideVolume = 0.1f; // гучність поза зоною (чути «через двері»)
    [SerializeField] private float fadeTime = 1.5f;                   // час повного переходу гучності, с

    private AudioSource audioSource;
    private Transform listener;

    private void Awake()
    {
        audioSource = GetComponent<AudioSource>();
    }

    private void Start()
    {
        // «вуха» гравця — AudioListener на камері XR Origin
        AudioListener audioListener = FindFirstObjectByType<AudioListener>();
        if (audioListener != null) listener = audioListener.transform;
        audioSource.volume = TargetVolume(); // без фейду на старті
    }

    private void Update()
    {
        float step = Time.deltaTime / Mathf.Max(fadeTime, 0.01f);
        audioSource.volume = Mathf.MoveTowards(audioSource.volume, TargetVolume(), step);
    }

    private float TargetVolume()
    {
        if (listener == null) return insideVolume;
        foreach (Bounds zone in zones)
        {
            if (zone.Contains(listener.position)) return insideVolume;
        }
        return outsideVolume;
    }

    // межі зон видно у Scene View при виділенні об'єкта
    private void OnDrawGizmosSelected()
    {
        if (zones == null) return;
        Gizmos.color = new Color(0.2f, 0.7f, 1f, 0.8f);
        foreach (Bounds zone in zones) Gizmos.DrawWireCube(zone.center, zone.size);
    }
}
