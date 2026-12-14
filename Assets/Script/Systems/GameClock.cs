using System;

public class GameClock
{
    bool running;
    float tick = 2.5f;
    public float Speed { get; set; } = 1f;   // 시간 배속. 쉬는 동안만 올림 (한 프레임에 1분까지만 넘어감)
    public int Day { get; private set; } = 1;  //진행 일
    public const int StartHour = 8;   // 게임 시작(1일) 시각. 낮에 시작
    public int Hour { get; private set; } = StartHour; // 시간
    public int Minute { get; private set; } = 0; //분
    public int TotalMinutes => ((Day - 1) * 24 + Hour) * 60 + Minute;   // 1일 0시 0분부터 흐른 게임 분

    // 밤: 20:00 ~ 07:00 (기획 낮밤.md)
    public const int NightStart = 20, NightEnd = 7;
    public static bool IsNightHour(int hour) => hour >= NightStart || hour < NightEnd;
    public bool IsNight => IsNightHour(Hour);

    IntervalTimer Timer = new();
    public event Action<int, int> ChangeTime; // hour, minute
    public event Action<int, int> ChangeDay; // day, hour
    public event Action<bool> ChangeNight;   // 밤이 되거나(true) 낮이 될 때(false) 한 번씩

    public void Restart() { Set(1, StartHour, 0); Speed = 1f; running = true; }
    public void Set(int day, int hour, int minute)
    {
        bool wasNight = IsNight;
        Day = day; Hour = hour; Minute = minute; Timer.Reset();
        if (IsNight != wasNight) ChangeNight?.Invoke(IsNight);
    }
    public void Stop() => running = false;
    public void Resume() => running = true;   // 이어하기: 시각은 세이브대로 두고 흐르게만
    public void Tick() => Tick(UnityEngine.Time.deltaTime);

    // 지나간 시간을 직접 넣는 버전 (테스트용, 게임에서는 위 버전을 씀)
    public void Tick(float dt)
    {
        if (running && Timer.Timer(tick, dt * Speed))
        {
            bool wasNight = IsNight;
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
            if (IsNight != wasNight) ChangeNight?.Invoke(IsNight);

        }
    }
}
