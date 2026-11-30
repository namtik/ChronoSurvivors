using System.Collections.Generic;
using UnityEngine;

// 플레이어 주위를 도는 칼날 무기
public class OrbitWeapon : MonoBehaviour
{
    [SerializeField] private float _orbitRadius = 1.9f; // 회전 반경
    [SerializeField] private float _rotateSpeed = 200f; // 회전 속도(도/초)
    [SerializeField] private float _bladeHitRadius = 0.45f;

    private readonly List<DamageArea> _blades = new List<DamageArea>();
    private float _angle;

    public void Configure(int bladeCount, float damagePerSecond, Sprite sprite)
    {
        while (_blades.Count < bladeCount)
        {
            var go = new GameObject("Orbit Blade");
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = 6;
            var area = go.AddComponent<DamageArea>();
            area.Radius = _bladeHitRadius;
            _blades.Add(area);
        }

        foreach (DamageArea blade in _blades)
            blade.DamagePerSecond = damagePerSecond;

        UpdateBlades();
    }

    private void Update()
    {
        if (!GameManager.IsPlaying) return;
        _angle = (_angle + _rotateSpeed * Time.deltaTime) % 360f;
        UpdateBlades();
    }

    private void UpdateBlades()
    {
        Vector3 center = transform.position;
        for (int i = 0; i < _blades.Count; i++)
        {
            float a = (_angle + 360f * i / _blades.Count) * Mathf.Deg2Rad;
            Vector3 dir = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
            _blades[i].transform.SetPositionAndRotation(center + dir * _orbitRadius, Quaternion.FromToRotation(Vector3.up, dir));
        }
    }

    private void OnDestroy()
    {
        foreach (DamageArea blade in _blades)
        {
            if (blade != null) Destroy(blade.gameObject);
        }
        _blades.Clear();
    }
}
