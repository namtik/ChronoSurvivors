using System.Collections;
using UnityEngine;

// 능력 사용 중 회중시계 바늘의 움직임
public enum WatchMode { Frozen, Slow, Reverse }

// 캐릭터별 시간 능력의 공통 틀 (Strategy 패턴)
public abstract class TimeAbility : ScriptableObject
{
    [Tooltip("표에 이름이 없을 때 표시할 이름")]
    public string DisplayName;
    [TextArea] public string Description;

    [Header("Cost / Duration")]
    public float Cost = 30f;
    [Tooltip("지속 시간(초). 되감기는 몇 초 전으로 돌아갈지")]
    public float Duration = 3f;

    [Header("Presentation")]
    public WatchMode WatchMode = WatchMode.Frozen;
    [Tooltip("능력 사용 중 화면과 캐릭터에 입힐 색")]
    public Color Tint = new Color(0.6f, 0.8f, 1f);

    public abstract IEnumerator Run(TimeAbilityContext ctx);

}

public class TimeAbilityContext
{
    public TimeCoreSystem Core;
    public PlayerController Player;
    public float Duration;
    public int PowerLevel; // 이 능력 전용 강화 레벨
}
