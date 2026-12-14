using System.Collections.Generic;

// 방어구 4부위. 처음부터 입고 있고, 바꿔 끼우지 않고 부위별 트리로 업그레이드
public enum ArmorPart { Head, Torso, Arm, Leg }

// 노드가 올려 주는 효과. 값은 모두 비율 (0.1 = 10%). 방어력(고정값)은 ArmorNode.defense로 따로
public enum ArmorEffect
{
    DamageReduction,   // 받는 데미지 비율 감소 (상체 무거움)
    Toughness,         // 강인도: 맞는 모션이 빨리 끝남 (머리)
    BleedResist,       // 출혈 확률 감소 (팔)
    GuardStamina,      // 방어할 때 스태미나 덜 씀 (팔 A)
    AttackSpeed,       // 공격속도 보너스. 무기 배율에 더함, 최대 PlayerCombat.MaxAttackSpeed (팔 B)
    MoveSpeed,         // 이동 속도 (+ 빠름 / − 느림) (상체)
    DodgeCooldown,     // 회피 쿨타임 감소 (다리 A)
    Noise,             // 이동 소음 감소 (다리 B)
}

[System.Serializable]
public struct ArmorEffectValue
{
    public ArmorEffect effect;
    public float value;
}

[System.Serializable]
public class ArmorNode
{
    public float defense;                                       // 열면 오르는 방어력 (데미지에서 고정값으로 뺌)
    public List<ArmorEffectValue> effects = new();              // 기본 효과 증가 또는 갈림길 부가 효과
    public List<RecipeSO.Ingredient> cost = new();              // 업그레이드 재료 (시작 노드는 처음부터 열려 있어 안 씀)
}
