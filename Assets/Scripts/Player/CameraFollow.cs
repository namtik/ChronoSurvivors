using UnityEngine;

// 플레이어를 따라가는 카메라 (화면 흔들림 포함)
public class CameraFollow : MonoBehaviour
{
    [SerializeField] private Transform _target;
    [SerializeField] private float _smoothing = 10f;

    private Vector3 _follow; // 흔들림을 뺀 추적 위치
    private bool _initialized;

    private void LateUpdate()
    {
        if (_target == null)
        {
            if (PlayerController.Instance == null) return;
            _target = PlayerController.Instance.transform;
        }
        if (!_initialized)
        {
            _follow = transform.position;
            _initialized = true;
        }

        Vector3 goal = new Vector3(_target.position.x, _target.position.y, _follow.z);
        float t = 1f - Mathf.Exp(-_smoothing * Time.unscaledDeltaTime);
        _follow = Vector3.Lerp(_follow, goal, t);
        transform.position = _follow + GameFeel.ShakeOffset;
    }
}
