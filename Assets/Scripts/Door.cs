using UnityEngine;

// Двері, що відчиняються на E. Скрипт вішається на порожній об'єкт-ПЕТЛЮ (DoorPivot),
// а сама модель дверей має бути його дочірнім об'єктом.
public class Door : MonoBehaviour, IInteractable
{
    [Header("Налаштування")]
    public float openAngle = 90f;
    public float openSpeed = 180f;   // градусів за секунду
    public bool startOpen = false;

    private Quaternion closedRotation;
    private Quaternion openRotation;
    private bool isOpen;

    void Start()
    {
        closedRotation = transform.localRotation;
        openRotation = closedRotation * Quaternion.Euler(0f, openAngle, 0f);
        isOpen = startOpen;
        transform.localRotation = isOpen ? openRotation : closedRotation;
    }

    void Update()
    {
        Quaternion target = isOpen ? openRotation : closedRotation;
        transform.localRotation = Quaternion.RotateTowards(
            transform.localRotation, target, openSpeed * Time.deltaTime);
    }

    public string GetPrompt(Interactor interactor)
    {
        return isOpen ? "Зачинити двері" : "Відчинити двері";
    }

    public void Interact(Interactor interactor)
    {
        isOpen = !isOpen;
        AudioManager.Play(isOpen ? Sfx.DoorOpen : Sfx.DoorClose, transform.position);
    }
}
