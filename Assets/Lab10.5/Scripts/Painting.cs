using UnityEngine;

/// картина в рамці: обираєш полотно (матеріал) і довжину довшої сторони,
/// а рамка, підкладка й полотно самі підлаштовуються під пропорції зображення.
/// Товщина рамки не залежить від розміру — тому об'єкт не масштабуємо вручну.
/// Усе перебудовується лише в редакторі; у грі розміри вже збережені в дочірніх об'єктах.
public class Painting : MonoBehaviour
{
    [SerializeField] private Material canvasMaterial;              // полотно: матеріал з текстурою картини
    [SerializeField, Min(0.05f)] private float longSide = 0.8f;    // довша сторона полотна, м
    [SerializeField] private Material frameMaterial;               // рамка: дерево / чорна / латунь
    [SerializeField] private Material backingMaterial;             // підкладка за полотном

    [Header("Рамка")]
    [SerializeField, Min(0.005f)] private float frameWidth = 0.045f;
    [SerializeField, Min(0.005f)] private float frameDepth = 0.04f;

    [Header("Підсвітка (бра над картиною)")]
    [SerializeField] private bool pictureLamp = true;
    [SerializeField, Min(0.05f)] private float lampReach = 0.35f;  // наскільки бра виступає від стіни, м

    [Header("Частини (з префаба)")]
    [SerializeField] private Transform canvas;
    [SerializeField] private Transform backing;
    [SerializeField] private Transform frameTop, frameBottom, frameLeft, frameRight;
    [SerializeField] private Transform lampRoot, lampArm, lampBar;
    [SerializeField] private Transform lampGlow;   // світна смужка під планкою — видно, що бра горить
    [SerializeField] private Light lampLight;

    public Vector2 CanvasSize { get; private set; }

#if UNITY_EDITOR
    private void OnValidate()
    {
        // OnValidate не дозволяє змінювати інші об'єкти напряму — відкладаємо на наступний кадр редактора
        UnityEditor.EditorApplication.delayCall += () => { if (this != null) Apply(); };
    }

    /// перебудувати рамку під поточне полотно й розмір
    public void Apply()
    {
        if (canvas == null || backing == null || frameTop == null || frameBottom == null || frameLeft == null || frameRight == null) return;

        float aspect = SourceAspect();
        float w = aspect >= 1f ? longSide : longSide * aspect;
        float h = aspect >= 1f ? longSide / aspect : longSide;
        CanvasSize = new Vector2(w, h);
        float b = frameWidth, d = frameDepth;

        Place(canvas, new Vector3(0, 0, -0.021f), new Vector3(w, h, 1f), canvasMaterial);
        Place(backing, new Vector3(0, 0, -0.01f), new Vector3(w + 2 * b, h + 2 * b, 0.02f), backingMaterial);
        Place(frameTop, new Vector3(0, h / 2 + b / 2, -d / 2), new Vector3(w + 2 * b, b, d), frameMaterial);
        Place(frameBottom, new Vector3(0, -h / 2 - b / 2, -d / 2), new Vector3(w + 2 * b, b, d), frameMaterial);
        Place(frameLeft, new Vector3(-w / 2 - b / 2, 0, -d / 2), new Vector3(b, h, d), frameMaterial);
        Place(frameRight, new Vector3(w / 2 + b / 2, 0, -d / 2), new Vector3(b, h, d), frameMaterial);
        ApplyLamp(w, h, b);
    }

    // бра: тримач від стіни над рамкою, планка-плафон уздовж картини, під нею spot, що світить на полотно
    private void ApplyLamp(float w, float h, float b)
    {
        if (lampRoot == null || lampArm == null || lampBar == null || lampLight == null) return;
        if (lampRoot.gameObject.activeSelf != pictureLamp)
        {
            UnityEditor.Undo.RecordObject(lampRoot.gameObject, "Painting lamp");
            lampRoot.gameObject.SetActive(pictureLamp);
        }
        if (!pictureLamp) return;

        float top = h / 2 + b;              // верхній край рамки
        float y = top + 0.15f;              // висота тримача над рамкою
        float reach = lampReach;
        float barLen = Mathf.Clamp(w * 0.5f, 0.2f, 0.6f);

        // тримач — циліндр (вісь Y), повернутий уздовж Z: від стіни (z 0) до планки (z -reach)
        Place(lampArm, new Vector3(0, y, -reach / 2), new Vector3(0.012f, reach / 2, 0.012f), null);
        SetRotation(lampArm, Quaternion.Euler(90, 0, 0));
        // планка — циліндр уздовж X
        Place(lampBar, new Vector3(0, y - 0.01f, -reach), new Vector3(0.035f, barLen / 2, 0.035f), null);
        SetRotation(lampBar, Quaternion.Euler(0, 0, 90));
        if (lampGlow != null)
            Place(lampGlow, new Vector3(0, y - 0.01f - 0.0185f, -reach), new Vector3(barLen * 0.9f, 0.004f, 0.02f), null);

        // світло трохи нижче планки, цілиться нижче центру полотна, щоб верх не пересвічувався
        // (на вертикальне полотно зблизька світло завжди падає нерівно: вгорі яскравіше, як у справжнього бра)
        var lp = new Vector3(0, y - 0.04f, -reach);
        var target = new Vector3(0, -0.3f * h, -0.021f);
        var aim = (target - lp).normalized;
        float half = 0f, far = 0f;
        foreach (var c in new[] { new Vector3(-w / 2, h / 2, -0.021f), new Vector3(w / 2, h / 2, -0.021f),
                                  new Vector3(-w / 2, -h / 2, -0.021f), new Vector3(w / 2, -h / 2, -0.021f) })
        {
            half = Mathf.Max(half, Vector3.Angle(aim, c - lp));
            far = Mathf.Max(far, (c - lp).magnitude);
        }
        var lt = lampLight.transform;
        Place(lt, lp, Vector3.one, null);
        SetRotation(lt, Quaternion.LookRotation(aim, Vector3.up));
        float outer = Mathf.Clamp(2 * half + 10f, 90f, 150f);
        float range = far * 1.5f;
        if (Mathf.Abs(lampLight.spotAngle - outer) > 0.01f || Mathf.Abs(lampLight.range - range) > 0.001f)
        {
            UnityEditor.Undo.RecordObject(lampLight, "Painting lamp");
            lampLight.spotAngle = outer;
            lampLight.innerSpotAngle = outer * 0.35f;
            lampLight.range = range;
        }
    }

    private static void SetRotation(Transform t, Quaternion q)
    {
        if (Quaternion.Angle(t.localRotation, q) < 0.01f) return;
        UnityEditor.Undo.RecordObject(t, "Painting lamp");
        t.localRotation = q;
    }

    private static void Place(Transform t, Vector3 pos, Vector3 scale, Material m)
    {
        // OnValidate спрацьовує і при відкритті сцени — без змін нічого не записуємо, щоб сцена не ставала «зміненою»
        if ((t.localPosition - pos).sqrMagnitude > 1e-10f || (t.localScale - scale).sqrMagnitude > 1e-10f)
        {
            UnityEditor.Undo.RecordObject(t, "Painting resize");
            t.localPosition = pos;
            t.localScale = scale;
        }
        var r = t.GetComponent<Renderer>();
        if (r != null && m != null && r.sharedMaterial != m)
        {
            UnityEditor.Undo.RecordObject(r, "Painting material");
            r.sharedMaterial = m;
        }
    }

    // пропорції беремо з оригінального файлу: імпортована текстура могла бути зменшена чи доведена до степеня двійки
    private float SourceAspect()
    {
        var tex = canvasMaterial != null ? canvasMaterial.mainTexture : null;
        if (tex == null) return 1f;
        var importer = UnityEditor.AssetImporter.GetAtPath(UnityEditor.AssetDatabase.GetAssetPath(tex)) as UnityEditor.TextureImporter;
        if (importer != null)
        {
            importer.GetSourceTextureWidthAndHeight(out int sw, out int sh);
            if (sw > 0 && sh > 0) return (float)sw / sh;
        }
        return (float)tex.width / Mathf.Max(1, tex.height);
    }
#endif
}
