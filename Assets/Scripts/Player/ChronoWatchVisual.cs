using UnityEngine;

// 시간 능력 사용 중 회중시계를 드는 연출
public class ChronoWatchVisual : MonoBehaviour
{
    private enum Phase { Hidden, Appearing, Held, Disappearing }

    [SerializeField] private float _handOffsetX = 0.38f;  // 시계를 드는 손 위치
    [SerializeField] private float _handOffsetY = -0.05f;
    [SerializeField] private float _heldScale = 0.85f;
    [SerializeField] private float _appearTime = 0.35f;
    [SerializeField] private float _disappearTime = 0.45f;

    private SpriteRenderer _watch;
    private SpriteRenderer _body;
    private PlayerController _player;
    private Phase _phase = Phase.Hidden;
    private float _phaseTime;
    private bool _wasActive;

    private void Awake()
    {
        _body = GetComponent<SpriteRenderer>();
        _player = GetComponent<PlayerController>();

        var go = new GameObject("Pocket Watch");
        go.transform.SetParent(transform, false);
        _watch = go.AddComponent<SpriteRenderer>();
        _watch.sortingOrder = 2;
        _watch.enabled = false;
    }

    private void Update()
    {
        GameAssets assets = GameAssets.Instance;
        Sprite[] frames = assets != null ? assets.WatchFrames : null;
        if (frames == null || frames.Length == 0) return;

        bool active = TimeCoreSystem.Instance != null && TimeCoreSystem.Instance.IsAbilityActive;
        if (active && !_wasActive) Begin(Phase.Appearing, assets);
        else if (!active && _wasActive && _phase != Phase.Hidden) Begin(Phase.Disappearing, assets);
        _wasActive = active;

        if (_phase == Phase.Hidden) return;
        _phaseTime += Time.deltaTime;

        float scale = _heldScale;
        int frame;
        switch (_phase)
        {
            case Phase.Appearing:
            {
                float t = Mathf.Clamp01(_phaseTime / _appearTime);
                scale = _heldScale * EaseOutBack(t);
                frame = Mod(-(int)(_phaseTime * 24f), frames.Length);
                if (t >= 1f) Begin(Phase.Held, assets);
                break;
            }
            case Phase.Held:
            {
                TimeAbility ability = TimeCoreSystem.Instance != null ? TimeCoreSystem.Instance.ActiveAbility : null;
                WatchMode mode = ability != null ? ability.WatchMode : WatchMode.Frozen;
                frame = mode == WatchMode.Slow ? (int)(_phaseTime * 1.5f) % frames.Length
                      : mode == WatchMode.Reverse ? Mod(-(int)(_phaseTime * 16f), frames.Length)
                      : 0;
                break;
            }
            default:
            {
                float t = Mathf.Clamp01(_phaseTime / _disappearTime);
                scale = _heldScale * (1f - t * t);
                frame = (int)(_phaseTime * 8f) % frames.Length;
                if (t >= 1f)
                {
                    _phase = Phase.Hidden;
                    _watch.enabled = false;
                    return;
                }
                break;
            }
        }

        _watch.sprite = frames[frame];
        float bob = _phase == Phase.Held ? Mathf.Sin(_phaseTime * 4f) * 0.03f : 0f;
        Vector2 hand = _player != null ? _player.OffHandOffset : new Vector2(-_handOffsetX, _handOffsetY);
        _watch.transform.localPosition = new Vector3(hand.x, hand.y + bob, 0f);
        _watch.transform.localScale = Vector3.one * scale;
        _watch.color = _body != null ? _body.color : Color.white;
    }

    private void Begin(Phase phase, GameAssets assets)
    {
        _phase = phase;
        _phaseTime = 0f;
        _watch.enabled = true;

        if (phase == Phase.Appearing && assets.WatchLarge != null)
        {
            VfxManager.Spawn(assets.WatchLarge, transform.position, Color.white, 0.6f, 1.15f, 0.9f,
                follow: transform, randomRotation: false, offset: new Vector3(0f, 1.4f, 0f));
        }
    }

    private static int Mod(int a, int n) => ((a % n) + n) % n;

    private static float EaseOutBack(float t)
    {
        const float c1 = 1.70158f, c3 = c1 + 1f;
        float x = t - 1f;
        return 1f + c3 * x * x * x + c1 * x * x;
    }
}
