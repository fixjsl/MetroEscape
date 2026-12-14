using System;
using System.Collections.Generic;
using UnityEngine;

public class ContainerObject : InteractableBase
{
    [SerializeField] private LootTable lootTable;
    private bool open = false;
    private bool hasBeenOpened = false;
    private List<(ItemBase item, int count)> contents;

    public IReadOnlyList<(ItemBase item, int count)> Contents => contents;
    [SerializeField] private Transform RotatePivot;
    [SerializeField] private string openMessage = "열기";
    [SerializeField] private string closeMessage = "닫기";
    [SerializeField] private bool disappearAfterOpen = false;
    [SerializeField] private bool excludeFromCycle = false;
    [Header("Storage (창고)")]
    [SerializeField] private bool allowDeposit = false;   // 아이템을 넣을 수 있나 (창고만 켬)
    [SerializeField] private int maxSlots = 0;            // 칸 수. 0은 제한 없음 (칸 계산은 인벤토리처럼 아이템 최대 묶음 기준)
    public bool AllowDeposit => allowDeposit;
    public int MaxSlots => maxSlots;

    [Header("Sound")]
    [SerializeField] private AudioClip firstOpenSound;
    [SerializeField] private AudioClip openSound;
    [SerializeField] private AudioClip closeSound;

    public event Action ContentsChanged;

    public override string InteractMessage => Prompt(open ? closeMessage : openMessage);

    // 세이브: SaveId가 붙은 상자만. 연 적 있나 + 내용
    protected override void Start()
    {
        base.Start();
        RestoreState();
        ContentsChanged += SaveState;
    }

    public void RestoreState()
    {
        if (!WorldState.TryGet(SaveId.Of(this), out var o)) return;
        hasBeenOpened = o.flag;
        if (o.flag || (o.items != null && o.items.Count > 0)) contents = WorldState.FromCounts(o.items);   // 열었거나 넣어 둔 게 있으면 그 내용 그대로
        if (disappearAfterOpen && hasBeenOpened) gameObject.SetActive(false);
    }

    public void SaveState()
    {
        string id = SaveId.Of(this);
        if (id == null) return;
        WorldState.Set(new ObjectSave { id = id, flag = hasBeenOpened, items = WorldState.ToCounts(contents) });
    }

    protected override void OnInteractInternal(Vector3 interacterPosition)
    {

        if (open)
        {
            open = false;
            GameUI.Container?.Close();
            if (disappearAfterOpen && hasBeenOpened)
            {
                gameObject.SetActive(false);
                return;
            }
            RefreshPrompt();
            PlaySound(closeSound);
            return;
        }

        if (contents == null)
        {
            contents = lootTable != null ? lootTable.Roll() : new List<(ItemBase, int)>();
            ContentsChanged?.Invoke();   // 처음 굴린 내용도 알림 (몬스터 시체 세이브가 받음)
        }

        open = true;
        hasBeenOpened = true;
        SaveState();
        GameUI.Container?.Open(this);
        RefreshPrompt();
        PlayInteractSound(firstOpenSound, openSound);
    }

    protected override void OnPlayerExited(PlayerStateMachine player)
    {
        // 내가 연 창일 때만 닫기 (옆 상자 창을 닫지 않게)
        if (open)
        {
            open = false;
            GameUI.Container?.CloseKeepingInventory();
        }

        // ESC로 먼저 닫았어도 한 번 연 1회용 상자는 떠날 때 사라짐
        if (disappearAfterOpen && hasBeenOpened)
            gameObject.SetActive(false);
    }

    // 창이 어떤 경로로든 닫히면(상호작용·범위 벗어남·ESC·다른 상자 열기) ContainerUI가 불러 줌
    public void WindowClosed()
    {
        open = false;
        RefreshPrompt();
    }

    // 정해진 내용으로 채움 (사망 드롭처럼 LootTable 없이 쓰는 경우)
    public void SetContents(List<(ItemBase item, int count)> items)
    {
        contents = items;
        ContentsChanged?.Invoke();
    }

    public void CycleReset()
    {
        if (excludeFromCycle) return;
        if (disappearAfterOpen && !gameObject.activeSelf)
            gameObject.SetActive(true);
        open = false;
        hasBeenOpened = false;
        contents = null;
        WorldState.Remove(SaveId.Of(this));
    }
    public bool UseAt(int index, PlayerStateMachine p)
    {
        if (contents == null || (uint)index >= (uint)contents.Count)
        {
            Debug.LogWarning($"[Container] 잘못된 칸 {index}", this);
            return false;
        }
        var (item, count) = contents[index];

        if (!item.OnUse(p)) return false;
        if (count <= 1) contents.RemoveAt(index);
        else contents[index] = (item, count - 1);
        ContentsChanged?.Invoke();
        return true;
    }

    // 인벤토리에서 이 상자로 넣기 (창고). 같은 아이템은 한 줄에 합침. 넣은 개수를 돌려줌
    public int PutFrom(Inventory inv, ItemBase item, int count)
    {
        if (!allowDeposit || item == null || count <= 0) return 0;
        if (!inv.slots.TryGetValue(item.itemcode, out int have)) return 0;
        contents ??= lootTable != null ? lootTable.Roll() : new List<(ItemBase, int)>();

        int n = Mathf.Min(count, have);
        int idx = contents.FindIndex(c => c.item == item);
        int already = idx >= 0 ? contents[idx].count : 0;
        while (n > 0 && !FitsSlots(contents, item, already + n, maxSlots)) n--;
        if (n <= 0) return 0;
        if (!inv.RemoveItem(item, n)) return 0;

        if (idx >= 0) contents[idx] = (item, already + n);
        else contents.Add((item, n));
        ContentsChanged?.Invoke();
        return n;
    }

    // 아이템 하나가 차지하는 칸 수 (인벤토리 표시와 같음: 최대 묶음 0이면 한 칸에 전부)
    public static int SlotsFor(ItemBase item, int count)
    {
        if (count <= 0) return 0;
        int stack = item.maxamount > 0 ? item.maxamount : count;
        return (count + stack - 1) / stack;
    }

    // item을 newCount개로 바꿨을 때 칸 수 안에 들어가나
    public static bool FitsSlots(List<(ItemBase item, int count)> list, ItemBase item, int newCount, int maxSlots)
    {
        if (maxSlots <= 0) return true;
        int used = SlotsFor(item, newCount);
        foreach (var (it, c) in list)
            if (it != item) used += SlotsFor(it, c);
        return used <= maxSlots;
    }

    public int TakeAt(int index, Inventory inv)
    {
        if (contents == null || (uint)index >= (uint)contents.Count)
        {
            Debug.LogWarning($"[Container] 잘못된 칸 {index}", this);
            return 0;
        }
        var (item, count) = contents[index];
        int added = inv.AddUpTo(item, count);
        if (added <= 0) return 0;

        if (added >= count) contents.RemoveAt(index);
        else contents[index] = (item, count - added);

        ContentsChanged?.Invoke();
        return added;
    }
}
