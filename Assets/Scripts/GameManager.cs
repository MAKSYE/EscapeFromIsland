using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public enum GameState
{
    MainMenu,
    Playing,
    Paused,
    Won
}

// Керує станами гри: головне меню, гра, пауза, перемога.
// Один екземпляр на сцені (на порожньому об'єкті GameManager).
// Під час не-ігрових станів зупиняє час, звук і вимикає керування гравцем.
[DefaultExecutionOrder(100)]   // працює після інших скриптів, тож його курсор "перемагає"
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Старт")]
    public bool showMainMenuOnStart = true;   // під час розробки можна вимкнути

    [Tooltip("Вимкнено: меню паузи з'являється поверх гри, а час іде (як у Rust). Увімкнено: справжня пауза.")]
    public bool pauseStopsTime = false;

    public GameState State { get; private set; } = GameState.MainMenu;

    public event Action<GameState> OnStateChanged;
    public event Action<string> OnMessage;    // короткі повідомлення ("Гру збережено")

    private FirstPersonController playerController;
    private PlayerStats playerStats;
    private InventoryUI inventoryUI;

    void Awake()
    {
        Instance = this;
        Time.timeScale = 1f;
        AudioListener.pause = false;
    }

    void Start()
    {
        playerController = FindFirstObjectByType<FirstPersonController>();
        playerStats = FindFirstObjectByType<PlayerStats>();
        inventoryUI = FindFirstObjectByType<InventoryUI>();

        SetState(showMainMenuOnStart ? GameState.MainMenu : GameState.Playing);
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
        Time.timeScale = 1f;
        AudioListener.pause = false;
    }

    void Update()
    {
        if (Keyboard.current == null) return;
        var kb = Keyboard.current;

        if (kb.escapeKey.wasPressedThisFrame)
        {
            if (State == GameState.Playing)
            {
                // Спочатку закриваємо записку, якщо вона відкрита
                if (NoteUI.IsOpen && NoteUI.Instance != null)
                {
                    NoteUI.Instance.Close();
                    return;
                }

                if (HelicopterRescue.IsEvacuating) return;   // під час евакуації паузи немає

                // Спочатку закриваємо інвентар, і лише потім ставимо паузу
                if (InventoryUI.IsOpen && inventoryUI != null)
                    inventoryUI.SetOpen(false);
                else if (playerStats == null || !playerStats.IsDead)
                    Pause();
            }
            else if (State == GameState.Paused)
            {
                Resume();
            }
        }

        // Швидке збереження й завантаження
        if (State == GameState.Playing && !InventoryUI.IsOpen && !HelicopterRescue.IsEvacuating)
        {
            if (kb.f5Key.wasPressedThisFrame) SaveGame();
            if (kb.f9Key.wasPressedThisFrame) LoadGame();
        }
    }

    // ---------- Стани ----------

    void SetState(GameState newState)
    {
        State = newState;
        bool playing = newState == GameState.Playing;

        // Пауза зупиняє час лише з галочкою Pause Stops Time.
        // Головне меню й екран перемоги зупиняють час завжди.
        bool freezeTime = !playing && (newState != GameState.Paused || pauseStopsTime);

        Time.timeScale = freezeTime ? 0f : 1f;
        AudioListener.pause = freezeTime;

        // Поки час іде, контролер гравця лишається увімкненим (гравітація тощо).
        // Вводом він не керує, бо в меню курсор вільний.
        bool controllerOn = playing || (newState == GameState.Paused && !pauseStopsTime);
        if (playerController != null)
            playerController.enabled = controllerOn && (playerStats == null || !playerStats.IsDead);

        bool lockCursor = playing && !InventoryUI.IsOpen;
        Cursor.lockState = lockCursor ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !lockCursor;

        OnStateChanged?.Invoke(newState);
    }

    public void StartGame()
    {
        SetState(GameState.Playing);
    }

    public void Pause()
    {
        if (State == GameState.Playing) SetState(GameState.Paused);
    }

    public void Resume()
    {
        if (State == GameState.Paused) SetState(GameState.Playing);
    }

    // Викликається, коли гравець виконав мету (наприклад, прилетів вертоліт)
    public void Win()
    {
        if (State == GameState.Playing || State == GameState.Paused) SetState(GameState.Won);
    }

    // ---------- Збереження ----------

    public void SaveGame()
    {
        if (playerStats != null && playerStats.IsDead)
        {
            Message("Не можна зберегти, коли ви мертві");
            return;
        }

        Message(SaveSystem.Save() ? "Гру збережено" : "Не вдалося зберегти гру");
    }

    public void LoadGame()
    {
        if (!SaveSystem.HasSave)
        {
            Message("Збереження не знайдено");
            return;
        }

        if (SaveSystem.Load())
        {
            SetState(GameState.Playing);
            Message("Гру завантажено");
        }
        else
        {
            Message("Не вдалося завантажити гру");
        }
    }

    // ---------- Інше ----------

    // Перезавантажує сцену (повернення в головне меню / нова гра)
    public void RestartScene()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    public void Message(string text)
    {
        OnMessage?.Invoke(text);
    }

    [ContextMenu("Тест: перемога")]
    void TestWin() => Win();
}
