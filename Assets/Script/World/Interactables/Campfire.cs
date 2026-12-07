using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Campfire : InteractableBase
{
    [SerializeField] private ParticleSystem fireParticle;
    [SerializeField] private Light fireLight;
    [SerializeField] private ScreenPointLight screenLight;
    [SerializeField] private AudioSource fireAudioSource;
    [SerializeField] private Sprite fuelIcon;
    [SerializeField] private int requiredFuelCount = 3;
    [SerializeField] private ItemBase lighterItem;

    public bool IsBurning { get; private set; }
    public Sprite FuelIcon => fuelIcon;
    public int RequiredFuelCount => requiredFuelCount;
    public ItemBase LighterItem => lighterItem;

    public event Action Changed;

    protected override void Start()
    {
        base.Start();
        if (screenLight != null) screenLight.enabled = false;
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
        if (fireParticle != null) fireParticle.Play();
        if (fireLight != null) fireLight.enabled = true;
        if (screenLight != null) screenLight.enabled = true;
        if (fireAudioSource != null) fireAudioSource.Play();
        RefreshPrompt();
        StartCoroutine(BurnRoutine());
        Changed?.Invoke();
    }

    private IEnumerator BurnRoutine()
    {
        yield return new WaitForSecondsRealtime(60f);
        IsBurning = false;
        if (fireParticle != null) fireParticle.Stop();
        if (fireLight != null) fireLight.enabled = false;
        if (screenLight != null) screenLight.enabled = false;
        if (fireAudioSource != null) fireAudioSource.Stop();
        RefreshPrompt();
        Changed?.Invoke();
    }
}
