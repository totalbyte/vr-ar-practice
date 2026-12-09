using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// звуки предмета, який можна взяти: тихий тік, коли його схопили,
/// і стук, коли він ударяється об стіл чи підлогу (гучність залежить від сили удару).
[RequireComponent(typeof(XRGrabInteractable), typeof(AudioSource))]
public class GrabSounds : MonoBehaviour
{
    [Header("Захоплення")]
    [SerializeField] private AudioClip grabClip;
    [SerializeField, Range(0f, 1f)] private float grabVolume = 0.6f;

    [Header("Удар")]
    [SerializeField] private AudioClip impactClip;
    [SerializeField] private float minImpactSpeed = 0.8f;   // повільніше — тиша (предмет просто лежить або ковзає), м/с
    [SerializeField] private float loudImpactSpeed = 4f;    // з такої швидкості удар звучить на повну, м/с
    [SerializeField] private float impactCooldown = 0.12f;  // щоб відскоки не зливалися в тріск, с

    private XRGrabInteractable grabInteractable;
    private AudioSource audioSource;
    private float lastImpactTime = float.NegativeInfinity;

    private void Awake()
    {
        grabInteractable = GetComponent<XRGrabInteractable>();
        audioSource = GetComponent<AudioSource>();
    }

    private void OnEnable()
    {
        grabInteractable.selectEntered.AddListener(OnGrabbed);
    }

    private void OnDisable()
    {
        grabInteractable.selectEntered.RemoveListener(OnGrabbed);
    }

    private void OnGrabbed(SelectEnterEventArgs args)
    {
        // сокет теж «вибирає» предмет — для нього є власний звук (SocketFeedback)
        if (args.interactorObject is UnityEngine.XR.Interaction.Toolkit.Interactors.XRSocketInteractor) return;
        audioSource.pitch = Random.Range(0.95f, 1.05f); // щоб однакові предмети звучали не зовсім однаково
        audioSource.PlayOneShot(grabClip, grabVolume);
    }

    private void OnCollisionEnter(Collision collision)
    {
        float speed = collision.relativeVelocity.magnitude;
        if (speed < minImpactSpeed || Time.time - lastImpactTime < impactCooldown) return;

        lastImpactTime = Time.time;
        float strength = Mathf.InverseLerp(minImpactSpeed, loudImpactSpeed, speed);
        audioSource.pitch = Random.Range(0.9f, 1.1f);
        audioSource.PlayOneShot(impactClip, Mathf.Lerp(0.15f, 1f, strength));
    }
}
