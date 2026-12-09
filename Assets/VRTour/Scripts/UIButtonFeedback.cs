using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Haptics;
using UnityEngine.XR.Interaction.Toolkit.UI;

/// фідбек кнопки UI у VR: при наведенні променя — збільшення, тихий звук і легка вібрація,
/// при натисканні — клік і сильніша вібрація контролера, яким натиснули.
/// Колір (Normal/Highlighted/Pressed) задає сам Button через Color Tint.
[RequireComponent(typeof(Button))]
public class UIButtonFeedback : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler
{
    [Header("Візуал")]
    [SerializeField] private float hoverScale = 1.06f;    // у скільки разів збільшувати при наведенні
    [SerializeField] private float scaleSpeed = 14f;      // швидкість зміни масштабу

    [Header("Звук")]
    [SerializeField] private AudioSource audioSource;     // 3D-джерело на кнопці
    [SerializeField] private AudioClip clickClip;         // звук натискання
    [SerializeField, Range(0f, 1f)] private float clickVolume = 0.8f;
    [SerializeField] private AudioClip hoverClip;         // звук наведення (якщо порожньо — clickClip тихіше й вище)
    [SerializeField, Range(0f, 1f)] private float hoverVolume = 0.25f;

    [Header("Вібрація контролера")]
    [SerializeField, Range(0f, 1f)] private float hoverHaptic = 0.15f;
    [SerializeField, Range(0f, 1f)] private float clickHaptic = 0.5f;
    [SerializeField] private float hapticDuration = 0.05f;

    private Button button;
    private Vector3 baseScale;
    private Vector3 targetScale;
    private HapticImpulsePlayer lastHaptics; // контролер, яким востаннє навели на кнопку

    private void Awake()
    {
        button = GetComponent<Button>();
        baseScale = transform.localScale;
        targetScale = baseScale;
        if (audioSource == null) audioSource = GetComponent<AudioSource>();
        button.onClick.AddListener(OnClicked);
    }

    private void OnDestroy()
    {
        button.onClick.RemoveListener(OnClicked);
    }

    private void OnDisable()
    {
        // панель сховали, поки промінь був на кнопці — повертаємо розмір
        targetScale = baseScale;
        transform.localScale = baseScale;
    }

    private void Update()
    {
        transform.localScale = Vector3.Lerp(transform.localScale, targetScale, 1f - Mathf.Exp(-scaleSpeed * Time.unscaledDeltaTime));
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!button.IsInteractable()) return;
        targetScale = baseScale * hoverScale;
        lastHaptics = FindHaptics(eventData);

        if (hoverClip != null) PlaySound(hoverClip, hoverVolume, 1f);
        else PlaySound(clickClip, hoverVolume, 1.6f);
        Haptic(lastHaptics, hoverHaptic);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        targetScale = baseScale;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        lastHaptics = FindHaptics(eventData) ?? lastHaptics;
    }

    // подія On Click — тільки якщо кнопка справді спрацювала
    private void OnClicked()
    {
        PlaySound(clickClip, clickVolume, 1f);
        Haptic(lastHaptics, clickHaptic);
    }

    private void PlaySound(AudioClip clip, float volume, float pitch)
    {
        if (audioSource == null || clip == null) return;
        audioSource.pitch = pitch;
        audioSource.PlayOneShot(clip, volume);
    }

    private void Haptic(HapticImpulsePlayer haptics, float amplitude)
    {
        if (haptics != null && amplitude > 0f) haptics.SendHapticImpulse(amplitude, hapticDuration);
    }

    // XR UI Input Module передає, який інтерактор (промінь якого контролера) навели на кнопку
    private static HapticImpulsePlayer FindHaptics(PointerEventData eventData)
    {
        if (eventData is TrackedDeviceEventData tracked && tracked.interactor is Component interactor)
            return interactor.GetComponentInParent<HapticImpulsePlayer>();
        return null;
    }
}
