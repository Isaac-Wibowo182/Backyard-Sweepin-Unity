using UnityEngine;

// Creates itself when the game starts and survives scene changes.
public class AudioManager : MonoBehaviour
{
    private static AudioManager instance;
    private AudioSource music;
    private AudioSource sfx;

    public static float Master
    {
        get => PlayerPrefs.GetFloat("VolMaster", 0.8f);
        set { PlayerPrefs.SetFloat("VolMaster", value); Apply(); }
    }

    public static float Music
    {
        get => PlayerPrefs.GetFloat("VolMusic", 0.6f);
        set { PlayerPrefs.SetFloat("VolMusic", value); Apply(); }
    }

    public static float Sfx
    {
        get => PlayerPrefs.GetFloat("VolSfx", 0.8f);
        set { PlayerPrefs.SetFloat("VolSfx", value); Apply(); }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Create()
    {
        GameObject host = new GameObject("AudioManager");
        DontDestroyOnLoad(host);
        instance = host.AddComponent<AudioManager>();
        instance.music = host.AddComponent<AudioSource>();
        instance.sfx = host.AddComponent<AudioSource>();
        instance.music.clip = Resources.Load<AudioClip>("Audio/Swapin");
        instance.music.loop = true;
        Apply();
        instance.music.Play();
    }

    private static void Apply()
    {
        if (instance == null) return;

        instance.music.volume = Master * Music;
        instance.sfx.volume = Master * Sfx;
    }

    public static void Play(string name, float volume = 1f)
    {
        if (instance == null) return;

        AudioClip clip = Resources.Load<AudioClip>("Audio/" + name);
        if (clip != null) instance.sfx.PlayOneShot(clip, volume);
    }
}
