using UnityEngine;

// Усі звукові ефекти гри. Скрипти викликають, наприклад: AudioManager.Play(Sfx.DoorOpen, transform.position);
public enum Sfx
{
    Pickup,
    TreeHit,
    TreeFell,
    StoneHit,
    DoorOpen,
    DoorClose,
    ChestOpen,
    Craft,
    MeleeHit,
    ZombieScream,
    ZombieHit,
    ZombieDeath,
    FlareShot,
    PistolShot,
    PistolReload,
    EmptyClick
}

// Один екземпляр на сцені (порожній об'єкт AudioManager).
// У кожну категорію можна покласти кілька варіантів звуку: гра обере випадковий.
// Якщо менеджера на сцені немає або поле порожнє, звук просто не грає (помилок не буде).
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("Гучність")]
    [Range(0f, 1f)] public float sfxVolume = 1f;
    [Range(0f, 1f)] public float musicVolume = 0.3f;

    [Header("Музика (необов'язково)")]
    public AudioClip music;

    [Header("Світ і предмети")]
    public AudioClip[] pickup;
    public AudioClip[] treeHit;
    public AudioClip[] treeFell;     // останній удар по дереву
    public AudioClip[] stoneHit;
    public AudioClip[] doorOpen;
    public AudioClip[] doorClose;
    public AudioClip[] chestOpen;
    public AudioClip[] craft;

    [Header("Бій")]
    public AudioClip[] meleeHit;     // удар ближньою зброєю
    public AudioClip[] zombieScream; // зомбі помітив гравця
    public AudioClip[] zombieHit;    // зомбі вдарив гравця
    public AudioClip[] zombieDeath;  // смерть зомбі
    public AudioClip[] flareShot;
    public AudioClip[] pistolShot;
    public AudioClip[] pistolReload;
    public AudioClip[] emptyClick;   // клац порожнього магазину

    [Header("Об'ємні звуки (3D): дальність чутності")]
    public float minDistance = 3f;
    public float maxDistance = 50f;

    private AudioSource sfxSource;

    void Awake()
    {
        Instance = this;

        sfxSource = gameObject.AddComponent<AudioSource>();
        sfxSource.playOnAwake = false;
        sfxSource.spatialBlend = 0f;    // 2D
    }

    void Start()
    {
        if (music == null) return;

        var musicSource = gameObject.AddComponent<AudioSource>();
        musicSource.clip = music;
        musicSource.loop = true;
        musicSource.volume = musicVolume;
        musicSource.spatialBlend = 0f;
        musicSource.Play();
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    // Звук "у вухах" гравця (інтерфейс, власні дії)
    public static void Play(Sfx sfx, float volume = 1f)
    {
        if (Instance == null) return;

        AudioClip clip = Instance.Pick(sfx);
        if (clip == null) return;

        Instance.sfxSource.PlayOneShot(clip, volume * Instance.sfxVolume);
    }

    // Звук у світі: чутно тим краще, чим ближче гравець
    public static void Play(Sfx sfx, Vector3 position, float volume = 1f)
    {
        if (Instance == null) return;

        AudioClip clip = Instance.Pick(sfx);
        if (clip == null) return;

        var go = new GameObject("SFX_" + sfx);
        go.transform.position = position;

        var source = go.AddComponent<AudioSource>();
        source.clip = clip;
        source.volume = volume * Instance.sfxVolume;
        source.pitch = Random.Range(0.95f, 1.05f);
        source.spatialBlend = 1f;
        source.rolloffMode = AudioRolloffMode.Linear;
        source.minDistance = Instance.minDistance;
        source.maxDistance = Instance.maxDistance;
        source.Play();

        Destroy(go, clip.length + 0.2f);
    }

    AudioClip Pick(Sfx sfx)
    {
        AudioClip[] clips = null;

        switch (sfx)
        {
            case Sfx.Pickup: clips = pickup; break;
            case Sfx.TreeHit: clips = treeHit; break;
            case Sfx.TreeFell: clips = treeFell.Length > 0 ? treeFell : treeHit; break;
            case Sfx.StoneHit: clips = stoneHit; break;
            case Sfx.DoorOpen: clips = doorOpen; break;
            case Sfx.DoorClose: clips = doorClose; break;
            case Sfx.ChestOpen: clips = chestOpen; break;
            case Sfx.Craft: clips = craft; break;
            case Sfx.MeleeHit: clips = meleeHit; break;
            case Sfx.ZombieScream: clips = zombieScream; break;
            case Sfx.ZombieHit: clips = zombieHit; break;
            case Sfx.ZombieDeath: clips = zombieDeath; break;
            case Sfx.FlareShot: clips = flareShot; break;
            case Sfx.PistolShot: clips = pistolShot; break;
            case Sfx.PistolReload: clips = pistolReload; break;
            case Sfx.EmptyClick: clips = emptyClick; break;
        }

        if (clips == null || clips.Length == 0) return null;
        return clips[Random.Range(0, clips.Length)];
    }
}