using System.Collections;
using UnityEngine;

/// кавомашина на стійці: промінь + Grip (як у дзвіночка й вимикача) запускає приготування кави —
/// звучить машина, індикатор світиться зеленим, а коли кава готова, звук стихає і колір повертається.
public class CoffeeMachineBrewer : MonoBehaviour
{
    [Header("Звук")]
    [SerializeField] private AudioSource brewSource;        // 3D-джерело зі звуком кавомашини (петля, без Play On Awake)
    [SerializeField] private float brewDuration = 6f;       // скільки готується кава, с
    [SerializeField] private float fadeOutTime = 0.6f;      // за скільки секунд звук стихає в кінці

    [Header("Індикатор")]
    [SerializeField] private Renderer indicator;            // лампочка на корпусі
    [SerializeField] private Color brewingColor = new Color(0.2f, 1f, 0.3f); // колір під час приготування

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    private Material indicatorMaterial;
    private Color idleColor;
    private float baseVolume;
    private Coroutine brewing;

    public bool IsBrewing => brewing != null;

    private void Awake()
    {
        indicatorMaterial = indicator.material;
        idleColor = indicatorMaterial.GetColor(BaseColorId);
        baseVolume = brewSource.volume;
    }

    // подія Select Entered — навели промінь і натиснули Grip
    public void Brew()
    {
        if (IsBrewing) return; // поки кава готується, повторне натискання ігноруємо
        brewing = StartCoroutine(BrewRoutine());
    }

    private IEnumerator BrewRoutine()
    {
        indicatorMaterial.SetColor(BaseColorId, brewingColor);
        brewSource.volume = baseVolume;
        brewSource.time = 0f;
        brewSource.Play();
        Debug.Log("Кавомашина: готую каву");

        yield return new WaitForSeconds(brewDuration - fadeOutTime);

        // плавно глушимо, щоб петля не обривалася клацанням.
        // MaxDistanceFade на тому ж джерелі задає гучність у своєму Update, а корутина виконується після Update,
        // тому беремо мінімум: затухання за відстанню і наше затухання не перебивають одне одного
        for (float t = 0f; t < fadeOutTime; t += Time.deltaTime)
        {
            brewSource.volume = Mathf.Min(brewSource.volume, baseVolume * (1f - t / fadeOutTime));
            yield return null;
        }

        brewSource.Stop();
        brewSource.volume = baseVolume;
        indicatorMaterial.SetColor(BaseColorId, idleColor);
        brewing = null;
        Debug.Log("Кавомашина: кава готова");
    }
}
