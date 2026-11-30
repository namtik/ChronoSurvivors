using UnityEngine;

// 시간 배율 변화를 받는 옵저버 인터페이스
public interface ITimeControllable
{
    void OnTimePause();
    void OnTimeResume();
    void OnTimeScaleChanged(float scale);
}