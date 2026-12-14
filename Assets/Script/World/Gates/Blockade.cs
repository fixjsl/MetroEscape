using UnityEngine;
//상호작용가능 장애물 코드
public class Blockade : InteractableBase
{
    [SerializeField] private ItemBase keyItem;
    [SerializeField] private string noKeyMessage = "열쇠 필요";
    [SerializeField] private string hasKeyMessage = "다음 구역 해방";
    [Tooltip("열면 풀리는 구역 연결 ID (ZoneGraph의 unlockid). 비우면 없음")]
    [SerializeField] private string unlockId;

    // 세이브: 열쇠로 연 막힌 길은 다시 들어와도 열려 있음
    protected override void Start()
    {
        base.Start();
        if (WorldState.TryGet(SaveId.Of(this), out var o) && o.flag) gameObject.SetActive(false);
    }

     protected bool HasKey => PlayerHas(keyItem);
    public override string InteractMessage
        => Prompt(HasKey ? hasKeyMessage : noKeyMessage);

    protected override void OnInteractInternal(Vector3 interacterPosition)
    {

        if (!HasKey)
        {
            
            RefreshPrompt();
            return;
        }

        BlockadeInteract();
        string id = SaveId.Of(this);
        if (id != null) WorldState.Set(new ObjectSave { id = id, flag = true });
        if (!string.IsNullOrEmpty(unlockId)) WorldState.SetFlag(WorldState.Unlocked(unlockId));
    }

    protected virtual void BlockadeInteract()
    {
        PlayerStateMachine.Instance.inventory.RemoveItem(keyItem, 1);
        gameObject.SetActive(false);
    }
}
