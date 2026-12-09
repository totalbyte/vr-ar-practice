using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

/// головне меню у світовому просторі: з'являється перед користувачем на старті,
/// «Почати» ховає його і вмикає переміщення, «Інфо» показує сторінку про проєкт,
/// «Вихід» закриває застосунок. Кнопка Menu на лівому контролері відкриває меню знову.
public class MainMenu : MonoBehaviour
{
    [Header("Частини меню")]
    [SerializeField] private GameObject menuCanvas;   // весь Canvas меню (ховається кнопкою «Почати»)
    [SerializeField] private GameObject mainPage;     // заголовок + кнопки
    [SerializeField] private GameObject infoPage;     // сторінка «Про проєкт»

    [Header("Розміщення перед користувачем")]
    [SerializeField] private Transform head;          // камера XR Origin (якщо порожньо — Camera.main)
    [SerializeField] private float distance = 1.6f;   // відстань від очей, м
    [SerializeField] private float heightOffset = -0.1f; // трохи нижче очей — зручніше читати
    [SerializeField] private float startDelay = 0.5f; // чекаємо, поки шолом почне трекінг

    [Header("Поки меню відкрите")]
    [SerializeField] private GameObject[] disableWhileOpen; // переміщення (Locomotion), щоб не ходити з меню

    [SerializeField] private bool openOnStart = true;

    private InputAction menuAction;

    public bool IsOpen => menuCanvas != null && menuCanvas.activeSelf;

    private void Awake()
    {
        if (head == null && Camera.main != null) head = Camera.main.transform;

        // кнопка Menu (≡) лівого контролера; B на клавіатурі — для тесту в симуляторі
        menuAction = new InputAction("ToggleMainMenu", InputActionType.Button, "<XRController>{LeftHand}/{MenuButton}");
        menuAction.AddBinding("<Keyboard>/b");
    }

    private void OnEnable()
    {
        menuAction.performed += OnMenuPressed;
        menuAction.Enable();
    }

    private void OnDisable()
    {
        menuAction.performed -= OnMenuPressed;
        menuAction.Disable();
    }

    private void OnDestroy()
    {
        menuAction.Dispose();
    }

    private IEnumerator Start()
    {
        if (!openOnStart) { SetOpen(false); yield break; }

        SetOpen(true);
        PlaceInFrontOfHead();
        // на Quest у перші кадри поза голови ще нульова — перерозміщуємо після старту трекінгу
        yield return new WaitForSecondsRealtime(startDelay);
        PlaceInFrontOfHead();
    }

    private void OnMenuPressed(InputAction.CallbackContext context)
    {
        if (IsOpen) StartExperience();
        else Open();
    }

    // кнопка «Почати» — меню зникає, можна ходити і взаємодіяти з простором
    public void StartExperience()
    {
        SetOpen(false);
        Debug.Log("Меню закрите — старт взаємодії з простором");
    }

    // відкрити меню перед користувачем (кнопкою Menu на контролері)
    public void Open()
    {
        SetOpen(true);
        PlaceInFrontOfHead();
    }

    // кнопка «Інфо»
    public void ShowInfo() => ShowPage(info: true);

    // кнопка «Назад» на сторінці «Про проєкт»
    public void ShowMain() => ShowPage(info: false);

    // кнопка «Вихід»
    public void QuitApp()
    {
        Debug.Log("Вихід із застосунку");
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false; // у редакторі — зупинка Play Mode
#else
        Application.Quit();
#endif
    }

    private void SetOpen(bool open)
    {
        if (open) ShowPage(info: false); // меню завжди відкривається з головної сторінки
        menuCanvas.SetActive(open);
        foreach (var go in disableWhileOpen)
            if (go != null) go.SetActive(!open);
    }

    private void ShowPage(bool info)
    {
        mainPage.SetActive(!info);
        infoPage.SetActive(info);
    }

    // ставимо меню на відстані distance перед поглядом (тільки поворот навколо вертикалі)
    private void PlaceInFrontOfHead()
    {
        if (head == null) return;
        Vector3 forward = Vector3.ProjectOnPlane(head.forward, Vector3.up);
        if (forward.sqrMagnitude < 0.001f) forward = Vector3.ProjectOnPlane(head.up, Vector3.up); // дивимось строго вниз/вгору
        forward.Normalize();

        Vector3 pos = head.position + forward * distance;
        pos.y = head.position.y + heightOffset;
        menuCanvas.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(forward, Vector3.up));
    }
}
