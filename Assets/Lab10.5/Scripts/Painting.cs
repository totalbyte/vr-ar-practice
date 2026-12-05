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

    [Header("Частини (з префаба)")]
    [SerializeField] private Transform canvas;
    [SerializeField] private Transform backing;
    [SerializeField] private Transform frameTop, frameBottom, frameLeft, frameRight;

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
