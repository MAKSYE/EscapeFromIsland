using TMPro;
using UnityEngine;

// Вішається на Canvas. Лічильник патронів унизу праворуч: "12 / 36" (у магазині / у запасі).
// З'являється, лише коли в руці дальня зброя.
public class AmmoHUD : MonoBehaviour
{
    private RangedWeapon weapon;
    private GameObject root;
    private TMP_Text text;

    private int lastLoaded = -1;
    private int lastReserve = -1;
    private bool lastReloading;

    void Start()
    {
        weapon = FindFirstObjectByType<RangedWeapon>();
        if (weapon == null)
        {
            Debug.LogWarning("AmmoHUD: на гравці немає компонента Ranged Weapon.");
            enabled = false;
            return;
        }

        root = new GameObject("AmmoCounter", typeof(RectTransform));
        root.transform.SetParent(transform, false);

        var rect = root.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(1f, 0f);
        rect.anchorMax = new Vector2(1f, 0f);
        rect.pivot = new Vector2(1f, 0f);
        rect.sizeDelta = new Vector2(320f, 70f);
        rect.anchoredPosition = new Vector2(-40f, 40f);

        text = root.AddComponent<TextMeshProUGUI>();
        text.fontSize = 44f;
        text.alignment = TextAlignmentOptions.BottomRight;
        text.color = Color.white;
        text.raycastTarget = false;

        root.SetActive(false);
    }

    void Update()
    {
        bool show = weapon.CurrentWeapon != null
                    && (GameManager.Instance == null || GameManager.Instance.State == GameState.Playing)
                    && !HelicopterRescue.IsEvacuating;

        if (root.activeSelf != show) root.SetActive(show);
        if (!show) return;

        int loaded = weapon.Loaded;
        int reserve = weapon.Reserve;
        bool reloading = weapon.IsReloading;

        if (loaded == lastLoaded && reserve == lastReserve && reloading == lastReloading) return;
        lastLoaded = loaded;
        lastReserve = reserve;
        lastReloading = reloading;

        if (reloading)
        {
            text.text = "Перезарядка...";
            text.color = new Color(1f, 0.85f, 0.2f);
            return;
        }

        text.text = loaded + " / " + reserve;
        text.color = loaded == 0 ? new Color(1f, 0.3f, 0.25f)
                   : loaded <= 3 ? new Color(1f, 0.65f, 0.2f)
                   : Color.white;
    }
}
