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

    [Header("Sound")]
    [SerializeField] private AudioClip firstOpenSound;
    [SerializeField] private AudioClip openSound;
    [SerializeField] private AudioClip closeSound;

    public event Action ContentsChanged;

    public override string InteractMessage => Prompt(open ? closeMessage : openMessage);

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
            contents = lootTable != null ? lootTable.Roll() : new List<(ItemBase, int)>();

        open = true;
        hasBeenOpened = true;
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
