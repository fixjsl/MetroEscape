using System;

public class GameClock
{
    bool running;
    float tick = 2.5f;
    public int Day { get; private set; } = 1;  //진행 일
    public int Hour { get; private set; } = 0; // 시간
    public int Minute { get; private set; } = 0; //분
    public int TotalMinutes => ((Day - 1) * 24 + Hour) * 60 + Minute;   // 1일 0시 0분부터 흐른 게임 분

    IntervalTimer Timer = new();
    public event Action<int, int> ChangeTime; // hour, minute
    public event Action<int, int> ChangeDay; // day, hour

    public void Restart() { Set(1, 0, 0); running = true; }
    public void Set(int day, int hour, int minute) { Day = day; Hour = hour; Minute = minute; Timer.Reset(); }
    public void Stop() => running = false;
    public void Tick() => Tick(UnityEngine.Time.deltaTime);

    // 지나간 시간을 직접 넣는 버전 (테스트용, 게임에서는 위 버전을 씀)
    public void Tick(float dt)
    {
        if (running && Timer.Timer(tick, dt))
        {
            Minute += 1;
            if (Minute >= 60)
            {
                Minute = 0;
                Hour += 1;
            }
            if (Hour >= 24)
            {
                Hour = 0;
                Day += 1;
                ChangeDay?.Invoke(Day, Hour);
            }
            ChangeTime?.Invoke(Hour, Minute);

        }
    }
}
