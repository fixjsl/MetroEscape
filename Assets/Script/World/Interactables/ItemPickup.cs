using UnityEngine;

public class ItemPickup : InteractableBase
{
    [SerializeField] private ItemBase item;
    [SerializeField] private int count = 1;

    public ItemBase Item => item;
    public int Count => count;
    public event System.Action<ItemPickup> Changed;   // 개수가 바뀌거나 다 주웠을 때 (몬스터 드롭 세이브가 받음)

    public override string InteractMessage => Prompt(item != null ? $"{item.name} 줍기" : "줍기");

    // 세이브: SaveId가 붙은(씬에 미리 놓은) 아이템만. 다 주웠나 + 남은 개수
    protected override void Start()
    {
        base.Start();
        if (!WorldState.TryGet(SaveId.Of(this), out var o)) return;
        if (o.flag) gameObject.SetActive(false);
        else if (o.number > 0) count = o.number;
    }

    void SaveState(bool taken)
    {
        string id = SaveId.Of(this);
        if (id != null) WorldState.Set(new ObjectSave { id = id, flag = taken, number = count });
    }

    public void Setup(ItemBase item, int count)
    {
        this.item = item;
        this.count = count;
    }

    protected override void OnInteractInternal(Vector3 interacterPosition)
    {
        if (item == null) return;
        int added = PlayerStateMachine.Instance.inventory.AddUpTo(item, count);
        if (added >= count) { count = 0; SaveState(true); Changed?.Invoke(this); gameObject.SetActive(false); return; }
        count -= added;            // 일부만 들어갔으면 남은 개수로 바닥에 남김
        if (added > 0) { SaveState(false); Changed?.Invoke(this); }
        RefreshPrompt();
    }
}
