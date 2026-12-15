using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// Вішається на Player. Дальня зброя (пістолет): ЛКМ = постріл, R = перезарядка.
// Працює, коли в хотбарі обрано предмет з галочкою Is Ranged.
// Патрони беруться з інвентарю (предмет Ammo Item), у магазині лежить Magazine Size набоїв.
[RequireComponent(typeof(Hotbar), typeof(Inventory))]
public class RangedWeapon : MonoBehaviour
{
    [Header("Посилання")]
    public Transform cameraTransform;     // якщо порожньо, береться Main Camera

    // Зброя, що зараз у руці (або null)
    public ItemData CurrentWeapon { get; private set; }
    public bool IsReloading { get; private set; }

    public int Loaded => CurrentWeapon != null ? GetLoaded(CurrentWeapon) : 0;
    public int Reserve => (CurrentWeapon != null && CurrentWeapon.ammoItem != null)
        ? inventory.GetCount(CurrentWeapon.ammoItem)
        : 0;

    private Hotbar hotbar;
    private Inventory inventory;
    private PlayerStats stats;

    // Скільки набоїв зараз у магазині кожної зброї (знайдена зброя заряджена повністю)
    private readonly Dictionary<ItemData, int> loaded = new Dictionary<ItemData, int>();
    private readonly RaycastHit[] buffer = new RaycastHit[16];

    private Coroutine reloadRoutine;
    private float nextFireTime;

    void Awake()
    {
        hotbar = GetComponent<Hotbar>();
        inventory = GetComponent<Inventory>();
        stats = GetComponent<PlayerStats>();

        if (cameraTransform == null && Camera.main != null)
            cameraTransform = Camera.main.transform;
    }

    void Update()
    {
        // Яка зброя в руці?
        ItemData selected = hotbar.SelectedItem;
        ItemData weapon = (selected != null && selected.isRanged) ? selected : null;

        if (weapon != CurrentWeapon)
        {
            CancelReload();
            CurrentWeapon = weapon;
        }

        if (CurrentWeapon == null) return;
        if (Keyboard.current == null || Mouse.current == null) return;
        if (Cursor.lockState != CursorLockMode.Locked) return;   // меню чи інвентар відкриті
        if (HelicopterRescue.IsEvacuating) return;
        if (stats != null && stats.IsDead) return;

        if (Keyboard.current.rKey.wasPressedThisFrame) StartReload();
        if (Mouse.current.leftButton.wasPressedThisFrame) TryFire();
    }

    int GetLoaded(ItemData weapon)
    {
        if (!loaded.TryGetValue(weapon, out int count))
        {
            count = weapon.magazineSize;
            loaded[weapon] = count;
        }
        return count;
    }

    // ---------- Постріл ----------

    void TryFire()
    {
        ItemData weapon = CurrentWeapon;
        if (IsReloading || Time.time < nextFireTime) return;

        if (GetLoaded(weapon) <= 0)
        {
            // Магазин порожній: клац і автоперезарядка, якщо є патрони
            AudioManager.Play(Sfx.EmptyClick);
            nextFireTime = Time.time + 0.3f;
            StartReload();
            return;
        }

        nextFireTime = Time.time + weapon.attackCooldown;
        loaded[weapon] = GetLoaded(weapon) - 1;

        Shoot(weapon);
    }

    void Shoot(ItemData weapon)
    {
        if (cameraTransform == null) return;

        AudioManager.Play(Sfx.PistolShot);
        hotbar.Kick(-weapon.recoilKick, 0.12f);   // віддача: ствол іде вгору
        SpawnMuzzleFlash();

        // Напрямок: куди дивиться приціл, з невеликим розкидом
        Vector2 offset = Random.insideUnitCircle * weapon.spread;
        Vector3 direction = cameraTransform.rotation * Quaternion.Euler(offset.y, offset.x, 0f) * Vector3.forward;

        int count = Physics.RaycastNonAlloc(cameraTransform.position, direction, buffer,
            weapon.attackRange, ~0, QueryTriggerInteraction.Ignore);

        // Найближче влучання, яке не належить самому гравцеві
        int best = -1;
        float bestDistance = float.MaxValue;
        for (int i = 0; i < count; i++)
        {
            if (buffer[i].collider.transform.IsChildOf(transform)) continue;

            if (buffer[i].distance < bestDistance)
            {
                bestDistance = buffer[i].distance;
                best = i;
            }
        }

        if (best < 0) return;

        RaycastHit hit = buffer[best];
        var target = hit.collider.GetComponentInParent<IDamageable>();
        if (target != null) target.TakeDamage(weapon.damage);

        SpawnImpact(hit.point, target != null);
    }

    // ---------- Перезарядка ----------

    void StartReload()
    {
        ItemData weapon = CurrentWeapon;
        if (IsReloading || weapon == null || weapon.ammoItem == null) return;
        if (GetLoaded(weapon) >= weapon.magazineSize) return;
        if (inventory.GetCount(weapon.ammoItem) <= 0) return;

        reloadRoutine = StartCoroutine(ReloadRoutine(weapon));
    }

    IEnumerator ReloadRoutine(ItemData weapon)
    {
        IsReloading = true;
        AudioManager.Play(Sfx.PistolReload);

        yield return new WaitForSeconds(weapon.reloadTime);

        int needed = weapon.magazineSize - GetLoaded(weapon);
        int take = Mathf.Min(needed, inventory.GetCount(weapon.ammoItem));

        if (take > 0 && inventory.Remove(weapon.ammoItem, take))
            loaded[weapon] = GetLoaded(weapon) + take;

        IsReloading = false;
        reloadRoutine = null;
    }

    void CancelReload()
    {
        if (reloadRoutine != null) StopCoroutine(reloadRoutine);
        reloadRoutine = null;
        IsReloading = false;
    }

    // ---------- Ефекти ----------

    void SpawnMuzzleFlash()
    {
        Vector3 position = cameraTransform.position
                           + cameraTransform.forward * 0.9f
                           + cameraTransform.right * 0.25f
                           - cameraTransform.up * 0.2f;

        var flash = CreateGlow("MuzzleFlash", position, 0.18f, new Color(1f, 0.85f, 0.4f));

        var flashLight = flash.AddComponent<Light>();
        flashLight.type = LightType.Point;
        flashLight.color = new Color(1f, 0.8f, 0.4f);
        flashLight.range = 8f;
        flashLight.intensity = 6f;
        flashLight.shadows = LightShadows.None;

        Destroy(flash, 0.05f);
    }

    void SpawnImpact(Vector3 point, bool hitTarget)
    {
        Color color = hitTarget ? new Color(1f, 0.25f, 0.2f) : new Color(1f, 0.85f, 0.4f);
        var impact = CreateGlow("Impact", point, 0.14f, color);
        Destroy(impact, 0.12f);
    }

    static GameObject CreateGlow(string glowName, Vector3 position, float size, Color color)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = glowName;
        go.transform.position = position;
        go.transform.localScale = Vector3.one * size;
        Destroy(go.GetComponent<Collider>());

        var renderer = go.GetComponent<Renderer>();
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.material.color = color;
        renderer.material.EnableKeyword("_EMISSION");
        renderer.material.SetColor("_EmissionColor", color * 4f);

        return go;
    }
}
