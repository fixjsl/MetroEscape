using System;
using System.Collections.Generic;
using UnityEngine;

// 세이브 파일 한 개(슬롯 하나)에 들어가는 내용. JsonUtility는 딕셔너리를 못 써서 전부 리스트
[Serializable]
public class SaveData
{
    public int version = 1;

    // 위치
    public string rootScene;     // SceneFlow.Go로 여는 씬
    public string zone;          // 서 있던 구역(스트리밍 씬)
    public Vector3 position;

    // 스탯
    public float hp, stamina;
    public int hunger, thirst;

    // 시간
    public int day, hour, minute;

    // 소지품
    public List<ItemCount> inventory = new();
    public int[] quickSlots = new int[0];
    public int[] weaponSlots = new int[0];   // WeaponItem 코드, 빈 칸은 0
    public int activeSlot;
    public bool lightOn = true;
    public List<ArmorPartSave> armor = new();

    // 월드 (WorldState에서 옮김)
    public List<string> flags = new();            // 들어가 본 구역, 해방 구역, 숏컷·열쇠 문, 보스 처치, 튜토리얼 완료
    public List<ObjectSave> objects = new();      // 상자·창고·바닥 아이템·모닥불·정수기
    public List<ObjectSave> monsters = new();     // 잡은 스폰포인트: 시체 위치·시체 안 아이템·떨어뜨린 아이템 (기지에 돌아가면 비움)
    public List<DeathDropSave> deathDrops = new();
}

[Serializable] public struct ItemCount { public int code; public int count; public ItemCount(int c, int n) { code = c; count = n; } }

[Serializable]
public class ArmorPartSave
{
    public ArmorPart part;
    public int level;
    public PlayerArmor.Branch branch;
    public float durability;
}

// 월드 오브젝트 하나의 상태. 오브젝트마다 쓰는 칸만 씀
[Serializable]
public class ObjectSave
{
    public string id;                            // SaveId
    public bool flag;                            // 열었음·주웠음·불 붙음·잡았음 등
    public int number;                           // 꺼지는 시각(분) 등
    public Vector3 position;                     // 몬스터 시체 위치
    public List<ItemCount> items = new();        // 상자·창고·시체 내용
    public List<DropSave> drops = new();         // 몬스터가 떨어뜨린 아이템
}

[Serializable]
public class DropSave
{
    public Vector3 position;
    public int code;
    public int count;
}

[Serializable]
public class DeathDropSave
{
    public string zone;
    public Vector3 position;
    public List<ItemCount> items = new();
}

// 슬롯 선택 화면에 보여 줄 요약 (본 파일과 따로 저장해서 메뉴에서 이것만 읽음)
[Serializable]
public class SaveInfo
{
    public int day, hour, minute;
    public string zone;
    public string savedAt;   // 실제 저장 시각 (yyyy-MM-dd HH:mm)
}
