using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// 화면 흔들림, 히트스톱, 피해 숫자 같은 타격감 연출
public class GameFeel : MonoBehaviour
{
    public struct DamageText
    {
        public Vector3 Position;
        public float Value;
        public bool Critical;
        public float Age;
    }

    public const float NumberLifetime = 0.7f;
    private const int MaxNumbers = 60;
    private const float HitStopScale = 0.05f;
    // 이 시간과 거리 안에 다시 맞으면 기존 숫자에 더함
    private const float MergeTime = 0.3f;
    private const float MergeDistance = 0.9f;

    public static GameFeel Instance { get; private set; }

    public static Vector3 ShakeOffset { get; private set; }
    public IReadOnlyList<DamageText> Numbers => _numbers;

    private readonly List<DamageText> _numbers = new List<DamageText>();
    private float _shakeStrength;
    private float _shakeTime;
    private float _shakeDuration;
    private Coroutine _hitStop;

    private void Awake() => Instance = this;

    public static void Shake(float strength, float duration)
    {
        if (Instance == null || !GameSettings.ScreenShake) return;
        // 남은 흔들림보다 약하면 무시
        float remaining = Instance._shakeDuration > 0f ? Instance._shakeStrength * (Instance._shakeTime / Instance._shakeDuration) : 0f;
        if (strength < remaining) return;
        Instance._shakeStrength = strength;
        Instance._shakeTime = duration;
        Instance._shakeDuration = duration;
    }

    public static void HitStop(float seconds)
    {
        if (Instance == null || !GameManager.IsPlaying) return;
        if (Instance._hitStop != null) Instance.StopCoroutine(Instance._hitStop);
        Instance._hitStop = Instance.StartCoroutine(Instance.HitStopRoutine(seconds));
    }

    public static void DamageNumber(Vector3 position, float damage, bool critical)
    {
        if (Instance == null || !GameSettings.DamageNumbers || damage < 0.5f) return;
        List<DamageText> list = Instance._numbers;
        Vector3 at = position + new Vector3(0f, 0.4f, 0f);
        for (int i = list.Count - 1; i >= 0; i--)
        {
            DamageText n = list[i];
            if (n.Age > MergeTime) continue;
            if (((Vector2)(n.Position - at)).sqrMagnitude > MergeDistance * MergeDistance) continue;
            n.Value += damage;
            n.Critical |= critical;
            n.Age = 0f;
            list[i] = n;
            return;
        }

        if (list.Count >= MaxNumbers) list.RemoveAt(0);
        list.Add(new DamageText
        {
            Position = at + new Vector3(Random.Range(-0.25f, 0.25f), 0f, 0f),
            Value = damage,
            Critical = critical,
        });
    }

    public void Clear()
    {
        _numbers.Clear();
        _shakeTime = 0f;
        ShakeOffset = Vector3.zero;
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        for (int i = _numbers.Count - 1; i >= 0; i--)
        {
            DamageText n = _numbers[i];
            n.Age += dt;
            if (n.Age >= NumberLifetime) _numbers.RemoveAt(i);
            else _numbers[i] = n;
        }

        if (_shakeTime > 0f && GameManager.IsPlaying)
        {
            _shakeTime -= Time.unscaledDeltaTime;
            float s = _shakeStrength * Mathf.Clamp01(_shakeTime / _shakeDuration);
            ShakeOffset = new Vector3(Random.Range(-s, s), Random.Range(-s, s), 0f);
        }
        else
        {
            ShakeOffset = Vector3.zero;
        }
    }

    private IEnumerator HitStopRoutine(float seconds)
    {
        Time.timeScale = HitStopScale;
        yield return new WaitForSecondsRealtime(seconds);
        if (GameManager.IsPlaying) Time.timeScale = 1f;
        _hitStop = null;
    }
}
