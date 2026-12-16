using UnityEngine;

// Спальний мішок = точка відродження. На E гравець робить його активною точкою.
// Мішок з галочкою Is Default це стартова точка: з неї гра починається.
public class SleepingBag : MonoBehaviour, IInteractable
{
    // Поточна точка відродження
    public static SleepingBag Active { get; set; }

    [Header("Відродження")]
    public Transform spawnPoint;     // порожній об'єкт НА ПІДЛОЗІ; його синя стрілка = куди дивитиметься гравець
    public bool isDefault = false;   // true = гра починається біля цього мішка (зазвичай не потрібно)

    public Transform SpawnTransform => spawnPoint != null ? spawnPoint : transform;

    // Скидаємо статичне посилання при кожному запуску гри в редакторі
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        Active = null;
    }

    void Awake()
    {
        if (isDefault) Active = this;
    }

    public string GetPrompt(Interactor interactor)
    {
        return Active == this
            ? "Точка відродження збережена"
            : "Спати (зробити точкою відродження)";
    }

    public void Interact(Interactor interactor)
    {
        Active = this;
        Debug.Log("Точку відродження змінено");

        if (GameManager.Instance != null)
            GameManager.Instance.Message("Точку відродження збережено");
    }
}
