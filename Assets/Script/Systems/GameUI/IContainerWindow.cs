// 상자·시체 내용물 창 (ContainerUI가 구현)
public interface IContainerWindow
{
    void Open(ContainerObject contents);
    void Close();
    void CloseKeepingInventory();
    bool TryDeposit(ItemBase item, int count);   // 창고가 열려 있으면 인벤토리 아이템을 넣음
}
