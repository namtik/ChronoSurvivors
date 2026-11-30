using System.Collections.Generic;
using UnityEngine;

// 닿은 적에게 지속 피해를 주는 영역
public class DamageArea : MonoBehaviour
{
    public DamageSource Source = DamageSource.OrbitBlades;
    public static readonly List<DamageArea> Active = new List<DamageArea>();

    public float Radius = 0.5f;
    public float DamagePerSecond = 20f;

    private void OnEnable() => Active.Add(this);
    private void OnDisable() => Active.Remove(this);
}
