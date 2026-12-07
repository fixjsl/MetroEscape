using System;

// 제작 창을 특정 작업대(제작대/화로)용으로 여는 창 (CraftingUI가 구현)
public interface ICraftingWindow
{
    bool IsOpen { get; }
    void OpenAt(CraftStation station, Func<bool> stationReady);   // stationReady: 지금 만들 수 있는 상태인가 (화로: 불이 붙어 있나)
    void Close();
}
