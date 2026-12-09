using System.Collections;
using UnityEngine;

/// відкриває/закриває інформаційну панель у світовому просторі
/// з плавною появою (прозорість + масштаб). Викликається з подій On Click кнопок.
[RequireComponent(typeof(CanvasGroup))]
public class InfoPanelToggle : MonoBehaviour
{
    [SerializeField] private bool startOpen = false;      // стан панелі на старті сцени
    [SerializeField] private float animDuration = 0.2f;   // тривалість появи/зникнення, с
    [SerializeField] private float closedScale = 0.85f;   // масштаб панелі в закритому стані

    private CanvasGroup group;
    private Vector3 baseScale;
    private Coroutine anim;
    private bool initialized;

    public bool IsOpen { get; private set; }

    private void Awake()
    {
        if (initialized) return; // уже ініціалізовано з Open(), коли об'єкт був вимкнений у сцені
        Init();
        SetInstant(startOpen);
    }

    private void Init()
    {
        if (initialized) return;
        initialized = true;
        group = GetComponent<CanvasGroup>();
        baseScale = transform.localScale;
    }

    // кнопка «i» на стіні — перемикає стан
    public void Toggle()
    {
        if (IsOpen) Close();
        else Open();
    }

    public void Open()
    {
        Init();
        if (IsOpen) return;
        IsOpen = true;
        if (!gameObject.activeSelf) Apply(0f); // з'являється з нуля, а не з повного розміру
        gameObject.SetActive(true);
        Play(1f);
    }

    // кнопка «×» на панелі
    public void Close()
    {
        if (!IsOpen) return;
        IsOpen = false;
        Play(0f);
    }

    private void Play(float target)
    {
        if (anim != null) StopCoroutine(anim);
        anim = null;
        if (!gameObject.activeInHierarchy) { SetInstant(target > 0f); return; } // батьківський Canvas вимкнений — без анімації
        anim = StartCoroutine(Animate(target));
    }

    private IEnumerator Animate(float target)
    {
        // поки панель анімується або закрита — промінь крізь неї не натискає кнопки
        group.interactable = false;
        group.blocksRaycasts = target > 0f;

        float start = group.alpha;
        float t = 0f;
        while (t < animDuration)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.SmoothStep(0f, 1f, t / animDuration);
            Apply(Mathf.Lerp(start, target, k));
            yield return null;
        }

        anim = null;
        SetInstant(target > 0f);
    }

    // вимкнули посеред анімації (наприклад, сховали весь Canvas) — фіксуємо кінцевий стан
    private void OnDisable()
    {
        if (anim == null) return;
        anim = null;
        Apply(IsOpen ? 1f : 0f);
        group.interactable = IsOpen;
        group.blocksRaycasts = IsOpen;
    }

    private void SetInstant(bool open)
    {
        IsOpen = open;
        Apply(open ? 1f : 0f);
        group.interactable = open;
        group.blocksRaycasts = open;
        gameObject.SetActive(open); // закрита панель вимкнена — не рендериться і не ловить промінь
    }

    private void Apply(float alpha)
    {
        group.alpha = alpha;
        transform.localScale = baseScale * Mathf.Lerp(closedScale, 1f, alpha);
    }
}
