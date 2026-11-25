
using System.Collections;
using UnityEngine;
using UnityEngine.Audio;

public class AudioManager : MonoBehaviour
{
    public static AudioManager instance;

    public AudioMixerSnapshot normalSnapshot;
    public AudioMixerSnapshot pausedSnapshot;

    public AudioMixer mixer;
    public AudioMixerGroup musicGroup;
    public AudioMixerGroup sfxGroup;

    public AudioClip menuMusic;
    public AudioClip levelMusic;
    public AudioClip bossMusic;
    public AudioClip clickSound;
    public AudioClip winSound;
    public AudioClip loseSound;
    public AudioClip deathSound;

    private AudioSource music1;
    private AudioSource music2;
    private AudioSource sounds;

    void Awake()
    {
        if (instance != null)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);

        music1 = gameObject.AddComponent<AudioSource>();
        music2 = gameObject.AddComponent<AudioSource>();
        sounds = gameObject.AddComponent<AudioSource>();

        music1.outputAudioMixerGroup = musicGroup;
        music2.outputAudioMixerGroup = musicGroup;
        sounds.outputAudioMixerGroup = sfxGroup;

        music1.loop = true;
        music2.loop = true;

        music1.playOnAwake = false;
        music2.playOnAwake = false;
        sounds.playOnAwake = false;
    }
    void Start()
    {
        SetMusicVolume(SaveManager.instance.data.musicVol);
        SetSFXVolume(SaveManager.instance.data.sfxVol);
    }

    public void PlaySound(AudioClip clip)
    {
        if (clip == null) return;

        sounds.pitch = Random.Range(0.92f, 1.08f);
        sounds.PlayOneShot(clip);
    }

    public void PlayMenuMusic()
    {
        PlayMusic(menuMusic);
    }

    public void PlayLevelMusic()
    {
        PlayMusic(levelMusic);
    }

    public void PlayBossMusic()
    {
        PlayMusic(bossMusic);
    }

    public void PlayClick()
    {
        PlaySound(clickSound);
    }

    public void PlayWin()
    {
        PlaySound(winSound);
    }

    public void PlayLose()
    {
        PlaySound(loseSound);
    }

    public void PlayDeath()
    {
        PlaySound(deathSound);
    }

    public void PlayMusic(AudioClip clip)
    {
        if (clip == null) return;

        if (music1.isPlaying && music1.clip == clip) return;
        if (music2.isPlaying && music2.clip == clip) return;

        StopAllCoroutines();
        StartCoroutine(FadeMusic(clip));
    }

    IEnumerator FadeMusic(AudioClip clip)
    {
        AudioSource newMusic = music1.isPlaying ? music2 : music1;
        AudioSource oldMusic = newMusic == music1 ? music2 : music1;

        newMusic.clip = clip;
        newMusic.volume = 0;
        newMusic.Play();

        float oldVolume = oldMusic.volume;

        for (float i = 0; i < 1; i += Time.unscaledDeltaTime)
        {
            newMusic.volume = i;
            oldMusic.volume = Mathf.Lerp(oldVolume, 0, i);

            yield return null;
        }

        newMusic.volume = 1;
        oldMusic.Stop();
        oldMusic.volume = 0;
    }

    public void SetMusicVolume(float volume)
    {
        float db = Mathf.Log10(Mathf.Max(volume, 0.0001f)) * 20;
        mixer.SetFloat("MusicVolume", db);
    }

    public void SetSFXVolume(float volume)
    {
        float db = Mathf.Log10(Mathf.Max(volume, 0.0001f)) * 20;
        mixer.SetFloat("SFXVolume", db);
    }

    public void PauseMusic()
    {
        pausedSnapshot.TransitionTo(0.3f);

        float volume = SaveManager.instance.data.musicVol;
        SetMusicVolume(volume * 0.25f);
    }

    public void ResumeMusic()
    {
        normalSnapshot.TransitionTo(0.3f);

        SetMusicVolume(SaveManager.instance.data.musicVol);
}
}
