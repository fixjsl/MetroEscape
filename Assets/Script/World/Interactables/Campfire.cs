using System;
using System.Collections.Generic;
using UnityEngine;

public class Campfire : InteractableBase
{
    [SerializeField] private ParticleSystem fireParticle;
    [SerializeField] private Light fireLight;
    [SerializeField] private AudioSource fireAudioSource;
    [SerializeField] private Sprite fuelIcon;
    [SerializeField] private int requiredFuelCount = 3;
    [SerializeField] private ItemBase lighterItem;
    [SerializeField] private int burnMinutes = 180;   // 타는 시간 (게임 분). 기획: 게임 시간 3시간

    private GameClock clock;
    private int burnEndMinute;

    public bool IsBurning { get; private set; }
    public Sprite FuelIcon => fuelIcon;
    public int RequiredFuelCount => requiredFuelCount;
    public ItemBase LighterItem => lighterItem;

    public event Action Changed;

    // 세이브: 불 붙었나 + 꺼지는 시각(게임 분). 다시 들어왔을 때 아직 안 꺼질 시각이면 이어서 탐
    protected override void Start()
    {
        base.Start();
        if (!WorldState.TryGet(SaveId.Of(this), out var o) || !o.flag) return;
        var c = GameManager.Instance != null ? GameManager.Instance.clock : null;
        if (c == null || c.TotalMinutes >= o.number) { SaveState(); return; }   // 이미 꺼졌을 시각
        SetFireVisual(true);
        IsBurning = true;
        clock = c;
        burnEndMinute = o.number;
        clock.ChangeTime += OnClockChanged;
        RefreshPrompt();
        Changed?.Invoke();
    }

    void SaveState()
    {
        string id = SaveId.Of(this);
        if (id != null) WorldState.Set(new ObjectSave { id = id, flag = IsBurning, number = burnEndMinute });
    }

    void SetFireVisual(bool on)
    {
        if (fireParticle != null) { if (on) fireParticle.Play(); else fireParticle.Stop(); }
        if (fireLight != null) fireLight.enabled = on;
        if (fireAudioSource != null) { if (on) fireAudioSource.Play(); else fireAudioSource.Stop(); }
    }

    public override string InteractMessage =>
        Prompt(IsBurning ? "요리하기" : "불피우기");

    // 불이 꺼져 있으면 불 피우기 창, 붙어 있으면 요리 레시피 창 (제작 창을 화로 모드로)
    protected override void OnInteractInternal(Vector3 interacterPosition)
    {
        if (IsBurning) { ToggleCooking(); return; }
        var window = GameUI.Campfire;
        if (window == null) return;
        if (window.IsOpen) window.Close();
        else window.Open(this);
    }

    public void ToggleCooking()
    {
        var cooking = GameUI.Cooking;
        if (cooking == null) return;
        if (cooking.IsOpen) cooking.Close();
        else cooking.OpenAt(CraftStation.Campfire, () => IsBurning);
    }

    protected override void OnPlayerExited(PlayerStateMachine player)
    {
        GameUI.Campfire?.Close();
        if (GameUI.Cooking != null && GameUI.Cooking.IsOpen) GameUI.Cooking.Close();
    }

    public static int CountFuel(Inventory inv)
    {
        int total = 0;
        foreach (var (code, count) in inv.slots)
        {
            if (!ItemManager.TryGet(code, out var item)) continue;
            if (item.canBurnAsFuel) total += count;
        }
        return total;
    }
    public bool CanLight(Inventory inv)
    {
        if (IsBurning) return false;
        if (CountFuel(inv) < requiredFuelCount) return false;
        if (lighterItem == null) return true;
        inv.slots.TryGetValue(lighterItem.itemcode, out int have);
        return have >= 1;
    }
    // 연료 소비 순서: 인벤토리 획득 순서(맨 위)부터 차례로 소비됨
    private bool ConsumeFuel(int amount)
    {
        var inv = PlayerStateMachine.Instance.inventory;
        int remaining = amount;
        var toRemove = new List<(ItemBase item, int count)>();
        foreach (var (code, count) in inv.slots)
        {
            if (remaining <= 0) break;
            if (!ItemManager.TryGet(code, out var item)) continue;
            if (!item.canBurnAsFuel) continue;
            int take = Mathf.Min(count, remaining);
            toRemove.Add((item, take));
            remaining -= take;
        }
        if (remaining > 0) return false;
        foreach (var (item, count) in toRemove)
            inv.RemoveItem(item, count);
        return true;
    }

    public void LightFire()
    {
        var inv = PlayerStateMachine.Instance.inventory;
        if (!CanLight(inv)) return;
        if (lighterItem != null && !inv.RemoveItem(lighterItem, 1)) return;
        if (!ConsumeFuel(requiredFuelCount)) return;

        IsBurning = true;
        SetFireVisual(true);
        RefreshPrompt();
        StartBurnTimer(GameManager.Instance != null ? GameManager.Instance.clock : null);
        SaveState();
        Changed?.Invoke();
    }

    // 게임 시계 기준으로 burnMinutes 뒤 꺼짐. ESC 일시정지 중엔 시계도 멈춰서 같이 멈춤
    public void StartBurnTimer(GameClock gameClock)
    {
        StopBurnTimer();
        if (gameClock == null) { Debug.LogWarning("[Campfire] 게임 시계가 없어 불이 꺼지지 않음", this); return; }
        clock = gameClock;
        burnEndMinute = clock.TotalMinutes + burnMinutes;
        clock.ChangeTime += OnClockChanged;
    }

    private void StopBurnTimer()
    {
        if (clock != null) clock.ChangeTime -= OnClockChanged;
        clock = null;
    }

    private void OnClockChanged(int hour, int minute)
    {
        if (clock.TotalMinutes >= burnEndMinute) PutOut();
    }

    private void OnDestroy() => StopBurnTimer();

    private void PutOut()
    {
        StopBurnTimer();
        IsBurning = false;
        SetFireVisual(false);
        RefreshPrompt();
        SaveState();
        Changed?.Invoke();
    }
}
