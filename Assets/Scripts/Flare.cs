using UnityEngine;
using UnityEngine.Rendering;

// Сигнальний патрон: летить угору, гальмує, повисає в небі й повільно спускається.
// Створюється кодом (Flare.Launch), префаб не потрібен. За бажанням можна передати свій префаб.
public class Flare : MonoBehaviour
{
    private Vector3 velocity;
    private float age;
    private float riseTime;
    private float burnTime;
    private Light flareLight;
    private float baseIntensity;

    public static void Launch(Vector3 position, Vector3 direction, GameObject prefab = null,
        float launchSpeed = 55f, float riseTime = 2.5f, float burnTime = 45f)
    {
        GameObject go;

        if (prefab != null)
        {
            go = Instantiate(prefab, position, Quaternion.identity);
        }
        else
        {
            Color red = new Color(1f, 0.12f, 0.08f);

            go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "Flare";
            go.transform.position = position;
            go.transform.localScale = Vector3.one * 1.5f;
            Destroy(go.GetComponent<Collider>());

            var renderer = go.GetComponent<Renderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.material.color = red;
            renderer.material.EnableKeyword("_EMISSION");
            renderer.material.SetColor("_EmissionColor", red * 6f);

            // Слід за патроном
            var trail = go.AddComponent<TrailRenderer>();
            trail.time = 1.8f;
            trail.startWidth = 0.5f;
            trail.endWidth = 0f;
            trail.material = renderer.material;
            trail.shadowCastingMode = ShadowCastingMode.Off;

            // Червоне світло
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = red;
            light.range = 120f;
            light.intensity = 40f;
            light.shadows = LightShadows.None;
        }

        var flare = go.AddComponent<Flare>();
        flare.velocity = direction.normalized * launchSpeed;
        flare.riseTime = riseTime;
        flare.burnTime = burnTime;
        flare.flareLight = go.GetComponentInChildren<Light>();
        if (flare.flareLight != null) flare.baseIntensity = flare.flareLight.intensity;

        Destroy(go, burnTime);
    }

    void Update()
    {
        age += Time.deltaTime;

        if (age < riseTime)
        {
            // Підйом із поступовим гальмуванням
            float k = 1f - age / riseTime;
            transform.position += velocity * k * Time.deltaTime;
        }
        else
        {
            // Повисання: повільний спуск і легке погойдування
            Vector3 sway = new Vector3(Mathf.Sin(age * 0.7f), 0f, Mathf.Cos(age * 0.5f)) * 0.6f;
            transform.position += (Vector3.down * 1.2f + sway) * Time.deltaTime;
        }

        if (flareLight != null)
        {
            // Мерехтіння та згасання наприкінці
            float flicker = 0.85f + 0.15f * Mathf.Sin(age * 25f);
            float remaining = burnTime - age;
            float fade = remaining < 3f ? Mathf.Clamp01(remaining / 3f) : 1f;
            flareLight.intensity = baseIntensity * flicker * fade;
        }
    }
}
