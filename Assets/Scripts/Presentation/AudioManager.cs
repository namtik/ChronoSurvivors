using System.Collections.Generic;
using UnityEngine;

// 효과음 재생 (AudioSource 풀링)
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    private const int VoiceCount = 16;
    private AudioSource[] _voices;
    private int _nextVoice;
    private readonly Dictionary<AudioClip, float> _lastPlayed = new Dictionary<AudioClip, float>();

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;

        _voices = new AudioSource[VoiceCount];
        for (int i = 0; i < VoiceCount; i++)
        {
            var src = gameObject.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            _voices[i] = src;
        }
    }

    public static void Play(AudioClip clip, float volume = 1f, float minInterval = 0.04f, float pitchJitter = 0.06f, float pitch = 1f)
    {
        if (Instance == null || clip == null) return;
        Instance.PlayInternal(clip, volume, minInterval, pitchJitter, pitch);
    }

    private void PlayInternal(AudioClip clip, float volume, float minInterval, float pitchJitter, float pitch)
    {
        float now = Time.unscaledTime;
        if (_lastPlayed.TryGetValue(clip, out float last) && now - last < minInterval) return;
        _lastPlayed[clip] = now;

        AudioSource src = _voices[_nextVoice];
        _nextVoice = (_nextVoice + 1) % VoiceCount;
        src.pitch = pitch + Random.Range(-pitchJitter, pitchJitter);
        src.PlayOneShot(clip, volume);
    }
}
