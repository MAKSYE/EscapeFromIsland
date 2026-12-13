using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// Вішається на Canvas. Сам створює головне меню, меню паузи, екран перемоги
// та коротке повідомлення знизу ("Гру збережено"). Префаби не потрібні.
public class GameMenuUI : MonoBehaviour
{
    private class ButtonDef
    {
        public string label;
        public UnityAction action;
        public Button button;

        public ButtonDef(string label, UnityAction action)
        {
            this.label = label;
            this.action = action;
        }
    }

    private GameManager gm;

    private GameObject mainMenuPanel;
    private GameObject pausePanel;
    private GameObject winPanel;

    private ButtonDef loadMain;
    private ButtonDef loadPause;

    private TMP_Text messageText;
    private Coroutine messageRoutine;

    void Start()
    {
        gm = GameManager.Instance;
        if (gm == null)
        {
            Debug.LogError("GameMenuUI: на сцені немає GameManager!");
            enabled = false;
            return;
        }

        loadMain = new ButtonDef("Завантажити гру", gm.LoadGame);
        mainMenuPanel = BuildPanel("MainMenuPanel", "Escape From Island", "Останній сигнал", 0.7f,
            new ButtonDef("Грати", gm.StartGame),
            loadMain,
            new ButtonDef("Вихід", gm.QuitGame));

        loadPause = new ButtonDef("Завантажити гру", gm.LoadGame);
        pausePanel = BuildPanel("PausePanel", "Пауза", null, 0.75f,
            new ButtonDef("Продовжити", gm.Resume),
            new ButtonDef("Зберегти гру", gm.SaveGame),
            loadPause,
            new ButtonDef("Головне меню", gm.RestartScene),
            new ButtonDef("Вихід", gm.QuitGame));

        winPanel = BuildPanel("WinPanel", "Ви врятувалися!", "Вертоліт забрав вас з острова", 0.85f,
            new ButtonDef("Грати знову", gm.RestartScene),
            new ButtonDef("Вихід", gm.QuitGame));

        BuildMessage();

        gm.OnStateChanged += Apply;
        gm.OnMessage += ShowMessage;
        Apply(gm.State);
    }

    void OnDestroy()
    {
        if (gm == null) return;
        gm.OnStateChanged -= Apply;
        gm.OnMessage -= ShowMessage;
    }

    void Apply(GameState state)
    {
        mainMenuPanel.SetActive(state == GameState.MainMenu);
        pausePanel.SetActive(state == GameState.Paused);
        winPanel.SetActive(state == GameState.Won);

        // Кнопка "Завантажити" активна, лише якщо є збереження
        bool hasSave = SaveSystem.HasSave;
        loadMain.button.interactable = hasSave;
        loadPause.button.interactable = hasSave;

        // Меню мають бути поверх усього інтерфейсу
        if (mainMenuPanel.activeSelf) mainMenuPanel.transform.SetAsLastSibling();
        if (pausePanel.activeSelf) pausePanel.transform.SetAsLastSibling();
        if (winPanel.activeSelf) winPanel.transform.SetAsLastSibling();
        messageText.transform.SetAsLastSibling();
    }

    // ---------- Повідомлення ----------

    void ShowMessage(string text)
    {
        messageText.text = text;
        messageText.gameObject.SetActive(true);
        messageText.transform.SetAsLastSibling();

        if (messageRoutine != null) StopCoroutine(messageRoutine);
        messageRoutine = StartCoroutine(HideMessageLater());
    }

    IEnumerator HideMessageLater()
    {
        yield return new WaitForSecondsRealtime(2f);   // працює й під час паузи
        messageText.gameObject.SetActive(false);
    }

    void BuildMessage()
    {
        var go = new GameObject("Message", typeof(RectTransform));
        go.transform.SetParent(transform, false);

        var rect = go.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0f);
        rect.anchorMax = new Vector2(0.5f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.sizeDelta = new Vector2(700f, 50f);
        rect.anchoredPosition = new Vector2(0f, 140f);

        var text = go.AddComponent<TextMeshProUGUI>();
        text.fontSize = 28f;
        text.alignment = TextAlignmentOptions.Center;
        text.color = Color.white;
        text.raycastTarget = false;

        messageText = text;
        go.SetActive(false);
    }

    // ---------- Побудова панелей ----------

    GameObject BuildPanel(string panelName, string title, string subtitle, float dim, params ButtonDef[] buttons)
    {
        var panel = new GameObject(panelName, typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(transform, false);

        var rect = panel.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        panel.GetComponent<Image>().color = new Color(0f, 0f, 0f, dim);

        CreateLabel(panel.transform, title, 64f, new Vector2(0f, 230f), new Vector2(900f, 90f));
        if (!string.IsNullOrEmpty(subtitle))
            CreateLabel(panel.transform, subtitle, 26f, new Vector2(0f, 160f), new Vector2(900f, 50f));

        float y = 60f;
        foreach (var def in buttons)
        {
            def.button = CreateButton(panel.transform, def.label, y, def.action);
            y -= 76f;
        }

        panel.SetActive(false);
        return panel;
    }

    static void CreateLabel(Transform parent, string text, float size, Vector2 position, Vector2 boxSize)
    {
        var go = new GameObject("Label", typeof(RectTransform));
        go.transform.SetParent(parent, false);

        var rect = go.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = boxSize;
        rect.anchoredPosition = position;

        var label = go.AddComponent<TextMeshProUGUI>();
        label.text = text;
        label.fontSize = size;
        label.alignment = TextAlignmentOptions.Center;
        label.color = Color.white;
        label.raycastTarget = false;
    }

    static Button CreateButton(Transform parent, string label, float y, UnityAction action)
    {
        var go = new GameObject("Button_" + label, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);

        var rect = go.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(340f, 60f);
        rect.anchoredPosition = new Vector2(0f, y);

        go.GetComponent<Image>().color = new Color(0.15f, 0.15f, 0.15f, 0.95f);

        var textGo = new GameObject("Text", typeof(RectTransform));
        textGo.transform.SetParent(go.transform, false);
        var textRect = textGo.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;

        var text = textGo.AddComponent<TextMeshProUGUI>();
        text.text = label;
        text.fontSize = 28f;
        text.alignment = TextAlignmentOptions.Center;
        text.color = Color.white;
        text.raycastTarget = false;

        var button = go.GetComponent<Button>();
        button.onClick.AddListener(action);
        return button;
    }
}
