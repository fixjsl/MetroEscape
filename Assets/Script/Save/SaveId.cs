using UnityEngine;

// 월드 오브젝트를 세이브에서 구분하는 고유 ID. 에디터에서 붙이면 자동으로 만들어지고, 복사해서 겹치면 새로 만듦
[DisallowMultipleComponent]
public class SaveId : MonoBehaviour
{
    [SerializeField] private string id;
    public string Id => id;

    // 붙어 있으면 ID, 없으면 null (SaveId 없는 오브젝트는 저장 안 함)
    public static string Of(Component c) => c != null && c.TryGetComponent<SaveId>(out var s) && !string.IsNullOrEmpty(s.id) ? s.id : null;

#if UNITY_EDITOR
    void OnValidate()
    {
        if (Application.isPlaying) return;
        if (UnityEditor.PrefabUtility.IsPartOfPrefabAsset(this)) { if (!string.IsNullOrEmpty(id)) id = ""; return; }   // 프리팹 원본엔 ID 없음 (씬에 놓을 때 생김)
        if (string.IsNullOrEmpty(id) || IsDuplicate())
        {
            id = System.Guid.NewGuid().ToString("N");
            UnityEditor.EditorUtility.SetDirty(this);
        }
    }

    bool IsDuplicate()
    {
        foreach (var other in FindObjectsByType<SaveId>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (other != this && other.id == id && other.gameObject.scene == gameObject.scene) return true;
        return false;
    }
#endif
}
