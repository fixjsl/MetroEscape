using UnityEngine;

// 감지 진행도: 비추는 동안 senseTime초에 걸쳐 0→1. 다 차기 전에 빛이 빠지면 바로 0.
// 1이 되면 감지 완료(IsSensed). 감지된 뒤 keepTime초 동안 다시 비추지 않으면 풀림(0).
// 전투 중(hold)에는 풀리지 않음. 멀어져서 놓치는 경우는 MonsterDetection이 Reset으로 처리
public class SenseMeter
{
    public float Progress { get; private set; }   // 0~1, MonsterOutline이 읽음
    public bool IsSensed => Progress >= 1f;       // 기습 조건·MonsterReveal이 읽음
    private float unlitTime;                      // 감지된 뒤 비추지 않은 시간

    public void Tick(bool lit, float dt, float senseTime, float keepTime, bool hold = false)
    {
        if (IsSensed)
        {
            unlitTime = lit || hold ? 0f : unlitTime + dt;
            if (unlitTime >= keepTime) Reset();
            return;
        }
        Progress = lit ? Mathf.Min(1f, Progress + dt / Mathf.Max(senseTime, 0.01f)) : 0f;
        unlitTime = 0f;
    }

    public void Reset()
    {
        Progress = 0f;
        unlitTime = 0f;
    }
}
