using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

// 세이브 슬롯 3개. 자동 저장은 지금 플레이 중인 슬롯(CurrentSlot)에
public static class SaveSystem
{
    public const int SlotCount = 3;

    // 저장 폴더. 테스트에서 바꿔 씀
    public static string Folder = Path.Combine(Application.persistentDataPath, "Saves");
    public static int CurrentSlot { get; set; } = -1;   // -1 = 아직 슬롯 안 고름 (튜토리얼 직행 등) → 저장 안 함
    public static SaveData Loaded { get; private set; } // 이어하기로 불러온 내용 (씬이 다 올라오면 적용)

    static string DataPath(int slot) => Path.Combine(Folder, $"save_{slot}.json");
    static string InfoPath(int slot) => Path.Combine(Folder, $"save_{slot}_info.json");
    static bool ValidSlot(int slot) => slot >= 0 && slot < SlotCount;

    public static bool HasSave(int slot) => ValidSlot(slot) && File.Exists(DataPath(slot));
    public static bool AnySave()
    {
        for (int i = 0; i < SlotCount; i++) if (HasSave(i)) return true;
        return false;
    }

    // 슬롯 화면용 요약. 없으면 null
    public static SaveInfo ReadInfo(int slot) =>
        File.Exists(InfoPath(slot)) ? JsonFileStore.LoadorDefault<SaveInfo>(InfoPath(slot)) : null;

    public static bool Write(int slot, SaveData data)
    {
        if (!ValidSlot(slot) || data == null) return false;
        if (!JsonFileStore.Save(DataPath(slot), data)) return false;
        JsonFileStore.Save(InfoPath(slot), new SaveInfo
        {
            day = data.day, hour = data.hour, minute = data.minute, zone = data.zone,
            savedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm"),
        });
        return true;
    }

    public static SaveData Read(int slot) => HasSave(slot) ? JsonFileStore.LoadorDefault<SaveData>(DataPath(slot)) : null;

    public static void Delete(int slot)
    {
        if (!ValidSlot(slot)) return;
        if (File.Exists(DataPath(slot))) File.Delete(DataPath(slot));
        if (File.Exists(InfoPath(slot))) File.Delete(InfoPath(slot));
    }

    // 새 게임: 슬롯을 비우고 그 슬롯으로 시작
    public static void BeginNew(int slot) { Delete(slot); CurrentSlot = slot; Loaded = null; WorldState.Clear(); }

    // 이어하기: 슬롯을 읽어 두고 그 슬롯으로 시작. 실패하면 false
    public static bool BeginContinue(int slot)
    {
        var data = Read(slot);
        if (data == null) return false;
        CurrentSlot = slot;
        Loaded = data;
        // 씬이 올라오기 전에 월드 상태·시간부터: 상자·보스·모닥불이 씬이 올라올 때(Awake/Start) 이걸 읽음
        WorldState.LoadFrom(data);
        if (GameManager.Instance != null) GameManager.Instance.clock.Set(data.day, data.hour, data.minute);
        return true;
    }
    public static void ClearLoaded() => Loaded = null;

    // 도메인 리로드가 꺼져 있어서 플레이 시작마다 비움
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { CurrentSlot = -1; Loaded = null; }

    // 지금 상태 전체를 세이브 한 개로 (플레이어 + 월드)
    public static SaveData Capture(PlayerStateMachine p, GameClock clock, string rootScene, string zone)
    {
        var d = new SaveData { rootScene = rootScene, zone = zone };
        if (p != null) CapturePlayer(d, p, clock);
        WorldState.CaptureTo(d);
        return d;
    }

    // ── 플레이어 상태 ↔ 세이브 ──

    public static void CapturePlayer(SaveData d, PlayerStateMachine p, GameClock clock)
    {
        var s = p.status;
        d.position = p.transform.position;
        d.hp = s.Hp; d.stamina = s.Stamina; d.hunger = s.Hungry; d.thirst = s.Water;

        if (clock != null) { d.day = clock.Day; d.hour = clock.Hour; d.minute = clock.Minute; }

        d.inventory.Clear();
        foreach (var (code, count) in p.inventory.slots) d.inventory.Add(new ItemCount(code, count));
        d.quickSlots = (int[])p.inventory.QuickSlots.Clone();

        if (p.equip != null)
        {
            d.weaponSlots = new int[PlayerEquipment.WeaponSlotCount];
            for (int i = 0; i < d.weaponSlots.Length; i++)
            {
                var w = p.equip.GetWeapon(i);
                d.weaponSlots[i] = w != null && w.iteminfo != null ? w.iteminfo.itemcode : 0;
            }
            d.activeSlot = p.equip.ActiveSlot;
            d.lightOn = p.equip.IsLightOn;
        }

        d.armor.Clear();
        if (p.armor != null)
            foreach (ArmorPart part in Enum.GetValues(typeof(ArmorPart)))
            {
                var st = p.armor.GetPart(part);
                if (st != null) d.armor.Add(new ArmorPartSave { part = part, level = st.level, branch = st.branch, durability = st.durability });
            }
    }

    public static void RestorePlayer(SaveData d, PlayerStateMachine p, GameClock clock)
    {
        var s = p.status;

        // 소지품 먼저 (무게 → 최대 스태미나가 바뀜)
        var items = new List<(int, int)>();
        foreach (var ic in d.inventory) items.Add((ic.code, ic.count));
        p.inventory.LoadFrom(items);
        for (int i = 0; i < d.quickSlots.Length && i < p.inventory.QuickSlots.Length; i++)
            p.inventory.SetQuickSlot(i, d.quickSlots[i]);

        if (p.equip != null && d.weaponSlots.Length > 0)
        {
            var weapons = new WeaponItem[PlayerEquipment.WeaponSlotCount];
            for (int i = 0; i < weapons.Length && i < d.weaponSlots.Length; i++)
                if (d.weaponSlots[i] != 0 && ItemManager.TryGet(d.weaponSlots[i], out var it)) weapons[i] = it as WeaponItem;
            p.equip.RestoreWeapons(weapons, d.activeSlot);
            p.equip.SetLight(d.lightOn);
        }

        if (p.armor != null)
            foreach (var a in d.armor) p.armor.SetPart(a.part, a.level, a.branch, a.durability);

        s.Hungry = d.hunger; s.Water = d.thirst;
        s.Hp = d.hp; s.Stamina = d.stamina;

        if (clock != null) clock.Set(d.day, d.hour, d.minute);
    }
}
