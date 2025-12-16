using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;

/// <summary>
/// Audio system with dynamic BGM pitch control.
/// </summary>
public class AudioManager : MonoBehaviour
{
    public static AudioManager instance;

    public AudioMixer myMixer;
    public Slider SFXSlider, BGMSlider;
    public Toggle BGMToggle, SFXToggle;

    public Sprite SFXOnSprite, SFXOffSprite;
    public Sprite BGMOnSprite, BGMOffSprite;

    [Header("#BGM")]
    public AudioClip bgmClip;
    AudioSource bgmPlayer;
    AudioHighPassFilter bgmEffect;

    [Header("#SFX")]
    public AudioClip[] sfxClips;
    public int channels;
    AudioSource[] sfxPlayers;
    int channelIndex;

    public enum Sfx { Dead, Hit, LevelUp = 3, Lose, Melee, Range = 7, Select, Win }

    [Header("#BGM Pitch Control")]
    public float normalPitch = 1.0f;
    public float battlePitch = 1.2f;  //   
    public float dangerPitch = 1.4f;  //  

    public int battleThreshold = 10;
    public int dangerThreshold = 30;

    void Start()
    {
        InitVolumeAndMute();
    }


    void Awake()
    {
        if (instance == null)
        {
            instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
            return;
        }
        Init();
    }

    void Init()
    {
        GameObject bgmObject = new GameObject("BgmPlayer");
        bgmObject.transform.parent = transform;
        bgmPlayer = bgmObject.AddComponent<AudioSource>();
        bgmPlayer.playOnAwake = false;
        bgmPlayer.loop = true;
        bgmPlayer.clip = bgmClip;
        bgmPlayer.outputAudioMixerGroup = myMixer.FindMatchingGroups("BGM")[0];
        bgmEffect = Camera.main.GetComponent<AudioHighPassFilter>();

        GameObject sfxObject = new GameObject("SfxPlayer");
        sfxObject.transform.parent = transform;
        sfxPlayers = new AudioSource[channels];

        for (int index = 0; index < sfxPlayers.Length; index++)
        {
            sfxPlayers[index] = sfxObject.AddComponent<AudioSource>();
            sfxPlayers[index].playOnAwake = false;
            sfxPlayers[index].bypassEffects = true;
            sfxPlayers[index].outputAudioMixerGroup = myMixer.FindMatchingGroups("SFX")[0];
        }

        BGMSlider.onValueChanged.AddListener(delegate { SetBGMVolume(BGMSlider.value); });
        SFXSlider.onValueChanged.AddListener(delegate { SetSFXVolume(SFXSlider.value); });

        BGMToggle.onValueChanged.AddListener(delegate { ToggleBGM(); });
        SFXToggle.onValueChanged.AddListener(delegate { ToggleSFX(); });

        InitVolumeAndMute();
    }

    void OnBGMToggleValueChanged(bool isOn)
    {
        ToggleBGM();
    }

    void OnSFXToggleValueChanged(bool isOn)
    {
        ToggleSFX();
    }

    void InitVolumeAndMute()
    {
        BGMSlider.value = PlayerPrefs.GetFloat("BGMVolume", 0.75f);
        SFXSlider.value = PlayerPrefs.GetFloat("SFXVolume", 0.75f);

        bool isBGMMuted = PlayerPrefs.GetInt("BGMMuted", 0) == 1;
        bool isSFXMuted = PlayerPrefs.GetInt("SFXMuted", 0) == 1;

        BGMToggle.onValueChanged.RemoveListener(OnBGMToggleValueChanged);
        SFXToggle.onValueChanged.RemoveListener(OnSFXToggleValueChanged);

        BGMToggle.isOn = !isBGMMuted;
        SFXToggle.isOn = !isSFXMuted;

        BGMToggle.onValueChanged.AddListener(OnBGMToggleValueChanged);
        SFXToggle.onValueChanged.AddListener(OnSFXToggleValueChanged);

        ToggleBGM();
        ToggleSFX();
    }

    public void SetBGMPitch(float pitch)
    {
        if (bgmPlayer != null)
        {
            bgmPlayer.pitch = pitch;
        }
    }

    public float GetBGMPitch()
    {
        return bgmPlayer != null ? bgmPlayer.pitch : 1.0f;
    }

    public void PlayBgm(bool isPlay)
    {
        if (isPlay)
        {
            bgmPlayer.Play();
        }
        else
        {
            bgmPlayer.Stop();
        }
    }

    public void EfectBgm(bool isPlay)
    {
        if (bgmEffect != null)
        {
            bgmEffect.enabled = isPlay;
        }
        else
        {
            Debug.LogWarning("[AudioManager] bgmEffect(AudioHighPassFilter) nullԴϴ.   õմϴ.");

            var cam = Camera.main;
            if (cam != null)
            {
                bgmEffect = cam.GetComponent<AudioHighPassFilter>();
                if (bgmEffect != null)
                    bgmEffect.enabled = isPlay;
            }
        }
    }


    public void PlayerSfx(Sfx sfx)
    {
        for (int index = 0; index < sfxPlayers.Length; index++)
        {
            int loopIndex = (index + channelIndex) % sfxPlayers.Length;

            if (sfxPlayers[loopIndex].isPlaying)
            {
                continue;
            }

            int ranIndex = 0;
            if (sfx == Sfx.Hit || sfx == Sfx.Melee)
            {
                ranIndex = Random.Range(0, 2);
            }

            channelIndex = loopIndex;
            sfxPlayers[loopIndex].clip = sfxClips[(int)sfx];
            sfxPlayers[loopIndex].Play();
            break;
        }
    }

    public void SetBGMVolume(float volume)
    {
        if (volume <= 0.0001f)
        {
            myMixer.SetFloat("BGMVolume", -80);
        }
        else
        {
            myMixer.SetFloat("BGMVolume", Mathf.Log10(volume) * 20);
        }
        PlayerPrefs.SetFloat("BGMVolume", volume);
    }

    public void SetSFXVolume(float volume)
    {
        if (volume <= 0.0001f)
        {
            myMixer.SetFloat("SFXVolume", -80);
        }
        else
        {
            myMixer.SetFloat("SFXVolume", Mathf.Log10(volume) * 20);
        }
        PlayerPrefs.SetFloat("SFXVolume", volume);
    }

    public void ToggleSFX()
    {
        bool isMuted = !SFXToggle.isOn;
        foreach (var sfxPlayer in sfxPlayers)
        {
            sfxPlayer.mute = isMuted;
        }
        SFXToggle.image.sprite = isMuted ? SFXOffSprite : SFXOnSprite;

        if (isMuted)
        {
            myMixer.SetFloat("SFXVolume", -80);
        }
        else
        {
            SetSFXVolume(SFXSlider.value);
        }

        PlayerPrefs.SetInt("SFXMuted", isMuted ? 1 : 0);
    }

    public void ToggleBGM()
    {
        bool isMuted = !BGMToggle.isOn;
        bgmPlayer.mute = isMuted;
        BGMToggle.image.sprite = isMuted ? BGMOffSprite : BGMOnSprite;

        if (isMuted)
        {
            myMixer.SetFloat("BGMVolume", -80);
        }
        else
        {
            SetBGMVolume(BGMSlider.value);
        }

        PlayerPrefs.SetInt("BGMMuted", isMuted ? 1 : 0);
    }
}