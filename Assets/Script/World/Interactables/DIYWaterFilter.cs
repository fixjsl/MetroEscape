using System.Collections;
using UnityEngine;

class DIYWaterFilter : InteractableBase
{
    public int fillteringTime;
    public bool isFilltering;
    private bool isFiltered;
    
    [SerializeField] private ItemBase OldWater;
    [SerializeField] private ItemBase Water;

    public override string InteractMessage =>
        isFilltering ? "정수중" :
        Prompt(isFiltered ? "물 얻기" : "물 넣기");

    // 세이브: 0 = 비어 있음, 1 = 정수 중, 2 = 정수 끝(물 받기 전). 정수 중이었으면 다시 처음부터 정수
    protected override void Start()
    {
        base.Start();
        if (!WorldState.TryGet(SaveId.Of(this), out var o)) return;
        if (o.number == 2) { isFiltered = true; RefreshPrompt(); }
        else if (o.number == 1) { isFilltering = true; BeginBusy(); StartCoroutine(FilterRoutine()); }
    }

    void SaveState()
    {
        string id = SaveId.Of(this);
        if (id != null) WorldState.Set(new ObjectSave { id = id, number = isFilltering ? 1 : isFiltered ? 2 : 0 });
    }

    protected override void OnInteractInternal(Vector3 interacterPosition)
    {
        if (isFiltered)
        {
            if (PlayerStateMachine.Instance.inventory.AddItem(Water))
            {
                isFiltered = false;
                SaveState();
                RefreshPrompt();
            }
            return;
        }

        if (!PlayerStateMachine.Instance.inventory.RemoveItem(OldWater))
        {
            return;
        }

        isFilltering = true;
        SaveState();
        RefreshPrompt();
        BeginBusy();
        StartCoroutine(FilterRoutine());
    }

    private IEnumerator FilterRoutine()
    {
        yield return new WaitForSeconds(fillteringTime);
        isFilltering = false;
        isFiltered = true;
        SaveState();
        EndBusy();
        RefreshPrompt();
    }
}
