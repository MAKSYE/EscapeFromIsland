using System.Collections.Generic;
using UnityEngine;

// Набір звуків для однієї поверхні (трава, пісок, скеля...)
[System.Serializable]
public class FootstepSurface
{
    public string name = "Grass";

    [Tooltip("Номер шару в списку Terrain Layers: 0 = перший, 1 = другий...")]
    public int terrainLayerIndex = 0;

    public AudioClip[] walkClips;
    public AudioClip[] runClips;
    public AudioClip[] jumpClips;   // відштовхування (Jump_Start)
    public AudioClip[] landClips;   // приземлення (Jump_Land)
}

// Вішається на Player. Визначає, по чому ходить гравець (за шаром Terrain під ногами),
// і відтворює відповідні кроки. Звук залежить від ходьби, бігу чи присідання.
[RequireComponent(typeof(CharacterController), typeof(FirstPersonController))]
public class FootstepSystem : MonoBehaviour
{
    [Header("Поверхні (перша = за замовчуванням, також для не-Terrain об'єктів)")]
    public FootstepSurface[] surfaces;

    [Header("Відстань між кроками (метри)")]
    public float walkStepDistance = 2.2f;
    public float runStepDistance = 2.8f;
    public float crouchStepDistance = 1.6f;

    [Header("Гучність")]
    [Range(0f, 1f)] public float walkVolume = 0.5f;
    [Range(0f, 1f)] public float runVolume = 0.8f;
    [Range(0f, 1f)] public float crouchVolume = 0.2f;
    [Range(0f, 1f)] public float landVolume = 0.7f;

    [Header("Різноманітність")]
    public float pitchVariation = 0.05f;

    private CharacterController controller;
    private FirstPersonController movement;
    private AudioSource audioSource;

    private float distanceWalked;
    private float airTime;
    private bool wasGrounded = true;

    // Щоб один і той самий звук не повторювався двічі поспіль
    private readonly Dictionary<AudioClip[], int> lastIndex = new Dictionary<AudioClip[], int>();

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        movement = GetComponent<FirstPersonController>();

        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0f;   // 2D: власні кроки гравця
    }

    void Update()
    {
        // Коли відкрите меню чи інвентар, гравець не рухається
        if (Cursor.lockState != CursorLockMode.Locked) return;

        bool grounded = controller.isGrounded;
        Vector3 velocity = controller.velocity;

        // Стрибок
        if (wasGrounded && !grounded && velocity.y > 1f)
            Play(GetSurface()?.jumpClips, walkVolume);

        // Приземлення
        if (!grounded)
        {
            airTime += Time.deltaTime;
        }
        else
        {
            if (!wasGrounded && airTime > 0.2f)
                Play(GetSurface()?.landClips, landVolume);
            airTime = 0f;
        }
        wasGrounded = grounded;

        // Кроки
        if (!grounded) return;

        float speed = new Vector2(velocity.x, velocity.z).magnitude;
        if (speed < 0.5f) return;

        // Режим руху визначаємо за швидкістю
        bool running = speed >= (movement.walkSpeed + movement.runSpeed) / 2f;
        bool crouching = speed <= (movement.crouchSpeed + movement.walkSpeed) / 2f;

        float stride = running ? runStepDistance : (crouching ? crouchStepDistance : walkStepDistance);

        distanceWalked += speed * Time.deltaTime;
        if (distanceWalked < stride) return;
        distanceWalked = 0f;

        var surface = GetSurface();
        if (surface == null) return;

        if (running) Play(surface.runClips, runVolume);
        else Play(surface.walkClips, crouching ? crouchVolume : walkVolume);
    }

    // Що під ногами? Для Terrain дивимось, який шар текстури там переважає
    FootstepSurface GetSurface()
    {
        if (surfaces == null || surfaces.Length == 0) return null;

        Vector3 origin = transform.position + Vector3.up * 0.5f;
        if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, 3f, ~0, QueryTriggerInteraction.Ignore))
        {
            Terrain terrain = hit.collider.GetComponent<Terrain>();
            if (terrain != null)
            {
                int layer = GetDominantLayer(terrain, hit.point);
                foreach (var surface in surfaces)
                    if (surface.terrainLayerIndex == layer)
                        return surface;
            }
        }

        return surfaces[0];
    }

    static int GetDominantLayer(Terrain terrain, Vector3 worldPos)
    {
        TerrainData data = terrain.terrainData;
        Vector3 terrainPos = terrain.transform.position;

        int mapX = Mathf.Clamp(
            Mathf.RoundToInt((worldPos.x - terrainPos.x) / data.size.x * data.alphamapWidth),
            0, data.alphamapWidth - 1);
        int mapZ = Mathf.Clamp(
            Mathf.RoundToInt((worldPos.z - terrainPos.z) / data.size.z * data.alphamapHeight),
            0, data.alphamapHeight - 1);

        float[,,] weights = data.GetAlphamaps(mapX, mapZ, 1, 1);

        int best = 0;
        float max = 0f;
        for (int i = 0; i < weights.GetLength(2); i++)
        {
            if (weights[0, 0, i] > max)
            {
                max = weights[0, 0, i];
                best = i;
            }
        }
        return best;
    }

    void Play(AudioClip[] clips, float volume)
    {
        if (clips == null || clips.Length == 0) return;

        int index = Random.Range(0, clips.Length);
        if (clips.Length > 1 && lastIndex.TryGetValue(clips, out int last) && index == last)
            index = (index + 1) % clips.Length;
        lastIndex[clips] = index;

        audioSource.pitch = 1f + Random.Range(-pitchVariation, pitchVariation);
        audioSource.PlayOneShot(clips[index], volume);
    }
}
