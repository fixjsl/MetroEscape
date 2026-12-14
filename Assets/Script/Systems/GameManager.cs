using System;
using UnityEngine;

using UnityEngine.Audio;

[Serializable]
public class GameSettings
{
    public int resolutionWidth = -1;
    public int resolutionHeight = -1;
    public int windowMode = 0;    // 0=전체화면, 1=보더리스, 2=창모드
    public int qualityLevel = 2;    // 0=낮음, 1=중간, 2=높음
    public float masterVolume = 1f;
    public float bgmVolume = 1f;
    public float sfxVolume = 1f;
    public float ambientVolume = 1f;
}

public class GameManager : SingletonBehaviour<GameManager>
{

    public GameSetting settings { get; private set; }

    public GameClock clock { get; private set; }
    public new GameAudio audio { get; private set; }   // new: 옛 Component.audio(사용 중단됨)를 가림

    protected override bool Persistent => true;

    [SerializeField] private AudioMixer audioMixer;
    [SerializeField] private AudioSource bgmSource;
    [SerializeField] private AudioSource sfxSource;
    [SerializeField] private AudioSource ambientSource;
    [SerializeField] private float autoSaveInterval = 0f;    // 주기 저장 간격(초). 성능 보고 정함 (00) → 0이면 꺼짐
    [SerializeField] private float nightMonsterPower = 1f;   // 밤 몬스터 능력치 배율 (HP·공격력). 미정이라 1 = 강화 없음




    public event Action OnGameClear;


    protected override void Awake()
    {
        base.Awake();
        if (Instance != this) return;
        audio = new GameAudio(audioMixer,bgmSource,sfxSource,ambientSource);
        clock = new GameClock();
        clock.ChangeNight += night => MonsterManager.SetNight(night, nightMonsterPower);
        MonsterManager.SetNight(clock.IsNight, nightMonsterPower);
        settings = new GameSetting(audio);
    }

    public void GameClear()
    {
        OnGameClear?.Invoke();
    }


    private void Update()
    {
        clock.Tick();
        MonsterManager.Tick(Time.deltaTime);
        AutoSave.Tick(Time.deltaTime, autoSaveInterval);
    }

}
