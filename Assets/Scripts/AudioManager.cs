using System.Collections;
using UnityEngine;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("Music")]
    public AudioClip backgroundTrack;
    public AudioClip fightTrack;
    [Range(0f, 1f)] public float backgroundVolume = 0.3f;
    [Range(0f, 1f)] public float fightVolume = 0.5f;
    public float fadeTime = 1.5f;

    [Header("Sound effects")]
    public AudioClip gunshot;
    public AudioClip birdDeath;
    public AudioClip loseSound;
    public AudioClip chestFall;
    public AudioClip chestOpen;
    public AudioClip giftSound;

    [Header("Bird death slice")]
    [Tooltip("Length of the random piece to play, in seconds")]
    public float birdSliceLength = 1f;
    [Tooltip("The random start point is picked between these two times in the clip")]
    public float birdSliceStartMin = 0f;
    public float birdSliceStartMax = 3f;
    [Range(0f, 1f)] public float birdVolume = 1f;

    private AudioSource musicA;
    private AudioSource musicB;
    private AudioSource sfx;
    private AudioSource birdSource;
    private Coroutine fadeRoutine;
    private Coroutine birdRoutine;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        musicA = gameObject.AddComponent<AudioSource>();
        musicB = gameObject.AddComponent<AudioSource>();
        sfx = gameObject.AddComponent<AudioSource>();
        birdSource = gameObject.AddComponent<AudioSource>();

        musicA.loop = true;
        musicB.loop = true;
        sfx.playOnAwake = false;
        birdSource.playOnAwake = false;
    }

    void Start()
    {
        PlayMusic(backgroundTrack, backgroundVolume);
    }

    // Background loops all the time. The fight track replaces it while the fight runs.
    public void StartFightMusic()
    {
        CrossFade(fightTrack, fightVolume);
    }

    public void StopFightMusic()
    {
        CrossFade(backgroundTrack, backgroundVolume);
    }

    public void PlayGunshot() { PlaySfx(gunshot); }
    public void PlayLose() { PlaySfx(loseSound); }
    public void PlayChestFall() { PlaySfx(chestFall); }
    public void PlayChestOpen() { PlaySfx(chestOpen); }
    public void PlayGift() { PlaySfx(giftSound); }

    // Plays a random one-second slice of the bird death clip
    public void PlayBirdDeath()
    {
        if (birdDeath == null) return;

        if (birdRoutine != null) StopCoroutine(birdRoutine);
        birdRoutine = StartCoroutine(BirdSliceRoutine());
    }

    IEnumerator BirdSliceRoutine()
    {
        float maxStart = Mathf.Max(0f, birdDeath.length - birdSliceLength);
        float from = Mathf.Clamp(birdSliceStartMin, 0f, maxStart);
        float to = Mathf.Clamp(birdSliceStartMax, from, maxStart);
        float start = Random.Range(from, to);

        birdSource.clip = birdDeath;
        birdSource.volume = birdVolume;
        birdSource.time = start;
        birdSource.Play();

        yield return new WaitForSeconds(birdSliceLength);

        birdSource.Stop();
    }

    void PlaySfx(AudioClip clip)
    {
        if (clip == null) return;
        sfx.PlayOneShot(clip);
    }

    void PlayMusic(AudioClip clip, float volume)
    {
        if (clip == null) return;
        musicA.clip = clip;
        musicA.volume = volume;
        musicA.Play();
    }

    void CrossFade(AudioClip clip, float volume)
    {
        if (clip == null) return;
        if (fadeRoutine != null) StopCoroutine(fadeRoutine);
        fadeRoutine = StartCoroutine(CrossFadeRoutine(clip, volume));
    }

    IEnumerator CrossFadeRoutine(AudioClip clip, float volume)
    {
        musicB.clip = clip;
        musicB.volume = 0f;
        musicB.Play();

        float t = 0f;
        float startVolume = musicA.volume;

        while (t < fadeTime)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / fadeTime);
            musicA.volume = Mathf.Lerp(startVolume, 0f, k);
            musicB.volume = Mathf.Lerp(0f, volume, k);
            yield return null;
        }

        musicA.Stop();
        AudioSource temp = musicA;
        musicA = musicB;
        musicB = temp;
    }
}