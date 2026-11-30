using System.Collections.Generic;
using UnityEngine;

// 스프라이트 이펙트와 파티클 프리팹 재생 (풀링)
public class VfxManager : MonoBehaviour
{
    public static VfxManager Instance { get; private set; }

    private class Effect
    {
        public SpriteRenderer Renderer;
        public float Age, Duration, StartScale, EndScale, Spin;
        public Color Color;
        public bool Unscaled;
        public Transform Follow;
        public Vector3 Offset;
    }

    private class Sequence
    {
        public SpriteRenderer Renderer;
        public Sprite[] Frames;
        public float Age, FrameTime, Hold, Fade;
    }

    private readonly List<Effect> _active = new List<Effect>();
    private readonly List<Sequence> _sequences = new List<Sequence>();
    private readonly Stack<SpriteRenderer> _pool = new Stack<SpriteRenderer>();

    private struct Burst
    {
        public ParticleSystem Instance;
        public ParticleSystem Prefab;
        public float EndTime;
        public bool Unscaled;
    }

    private readonly List<Burst> _bursts = new List<Burst>();
    private readonly Dictionary<ParticleSystem, Stack<ParticleSystem>> _burstPools = new Dictionary<ParticleSystem, Stack<ParticleSystem>>();
    private Transform _root;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
        _root = new GameObject("VFX").transform;
        DontDestroyOnLoad(_root.gameObject);
    }

    public static void Spawn(Sprite sprite, Vector3 position, Color color, float startScale, float endScale,
                             float duration, float spin = 0f, bool unscaled = false, Transform follow = null,
                             bool randomRotation = true, Vector3 offset = default)
    {
        if (Instance == null || sprite == null) return;

        SpriteRenderer sr = Instance._pool.Count > 0 ? Instance._pool.Pop() : Instance.CreateRenderer();
        sr.gameObject.SetActive(true);
        sr.sortingOrder = 20;
        sr.flipX = false;
        sr.sprite = sprite;
        sr.color = color;
        Quaternion rot = randomRotation ? Quaternion.Euler(0f, 0f, Random.Range(0f, 360f)) : Quaternion.identity;
        sr.transform.SetPositionAndRotation(position + offset, rot);
        sr.transform.localScale = Vector3.one * startScale;

        Instance._active.Add(new Effect
        {
            Renderer = sr, Duration = Mathf.Max(0.01f, duration), StartScale = startScale, EndScale = endScale,
            Spin = spin, Color = color, Unscaled = unscaled, Follow = follow, Offset = offset
        });
    }

    public static void SpawnSequence(Sprite[] frames, Vector3 position, float frameTime, float hold, float fade,
                                     bool flipX, int sortingOrder)
    {
        if (Instance == null || frames == null || frames.Length == 0) return;

        SpriteRenderer sr = Instance._pool.Count > 0 ? Instance._pool.Pop() : Instance.CreateRenderer();
        sr.gameObject.SetActive(true);
        sr.sprite = frames[0];
        sr.color = Color.white;
        sr.flipX = flipX;
        sr.sortingOrder = sortingOrder;
        sr.transform.SetPositionAndRotation(position, Quaternion.identity);
        sr.transform.localScale = Vector3.one;

        Instance._sequences.Add(new Sequence
        {
            Renderer = sr, Frames = frames, FrameTime = Mathf.Max(0.01f, frameTime), Hold = hold, Fade = Mathf.Max(0.01f, fade)
        });
    }

    // 파티클 프리팹을 풀에서 꺼내 한 번 재생
    public static void PlayBurst(ParticleSystem prefab, Vector3 position, float scale = 1f)
    {
        if (Instance == null || prefab == null) return;
        VfxManager m = Instance;
        if (!m._burstPools.TryGetValue(prefab, out Stack<ParticleSystem> pool))
            m._burstPools[prefab] = pool = new Stack<ParticleSystem>();

        ParticleSystem ps = null;
        while (pool.Count > 0 && ps == null) ps = pool.Pop();
        if (ps == null) ps = Instantiate(prefab, m._root);

        ps.transform.SetPositionAndRotation(position, Quaternion.identity);
        ps.transform.localScale = Vector3.one * scale;
        ps.gameObject.SetActive(true);
        ps.Clear(true);
        ps.Play(true);

        ParticleSystem.MainModule main = ps.main;
        bool unscaled = main.useUnscaledTime;
        float now = unscaled ? Time.unscaledTime : Time.time;
        m._bursts.Add(new Burst { Instance = ps, Prefab = prefab, EndTime = now + main.duration + main.startLifetime.constantMax, Unscaled = unscaled });
    }

    private void ReleaseBurst(Burst b)
    {
        if (b.Instance == null) return;
        b.Instance.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        b.Instance.gameObject.SetActive(false);
        _burstPools[b.Prefab].Push(b.Instance);
    }

    public static void ClearAll()
    {
        if (Instance == null) return;
        foreach (Burst b in Instance._bursts) Instance.ReleaseBurst(b);
        Instance._bursts.Clear();
        foreach (Effect e in Instance._active) Instance.Release(e.Renderer);
        foreach (Sequence s in Instance._sequences) Instance.Release(s.Renderer);
        Instance._active.Clear();
        Instance._sequences.Clear();
    }

    private SpriteRenderer CreateRenderer()
    {
        var go = new GameObject("Effect");
        go.transform.SetParent(_root, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sortingOrder = 20;
        return sr;
    }

    private void Release(SpriteRenderer sr)
    {
        sr.gameObject.SetActive(false);
        _pool.Push(sr);
    }

    private void LateUpdate()
    {
        for (int i = _bursts.Count - 1; i >= 0; i--)
        {
            Burst b = _bursts[i];
            if ((b.Unscaled ? Time.unscaledTime : Time.time) < b.EndTime) continue;
            ReleaseBurst(b);
            _bursts.RemoveAt(i);
        }

        for (int i = _sequences.Count - 1; i >= 0; i--)
        {
            Sequence s = _sequences[i];
            s.Age += Time.deltaTime;
            float playTime = s.Frames.Length * s.FrameTime;
            int frame = Mathf.Min((int)(s.Age / s.FrameTime), s.Frames.Length - 1);
            s.Renderer.sprite = s.Frames[frame];

            float fadeT = (s.Age - playTime - s.Hold) / s.Fade;
            if (fadeT >= 1f)
            {
                Release(s.Renderer);
                _sequences.RemoveAt(i);
                continue;
            }
            s.Renderer.color = new Color(1f, 1f, 1f, 1f - Mathf.Clamp01(fadeT));
        }

        for (int i = _active.Count - 1; i >= 0; i--)
        {
            Effect e = _active[i];
            e.Age += e.Unscaled ? Time.unscaledDeltaTime : Time.deltaTime;
            float t = e.Age / e.Duration;
            if (t >= 1f)
            {
                Release(e.Renderer);
                _active.RemoveAt(i);
                continue;
            }

            Transform tr = e.Renderer.transform;
            if (e.Follow != null) tr.position = e.Follow.position + e.Offset;
            float eased = 1f - (1f - t) * (1f - t);
            tr.localScale = Vector3.one * Mathf.Lerp(e.StartScale, e.EndScale, eased);
            tr.Rotate(0f, 0f, e.Spin * (e.Unscaled ? Time.unscaledDeltaTime : Time.deltaTime));
            Color c = e.Color;
            c.a *= 1f - t;
            e.Renderer.color = c;
        }
    }
}
