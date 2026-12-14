using System;
using System.Collections.Generic;
using UnityEngine;

// 플레이어가 입고 있는 방어구 4부위의 업그레이드 단계·갈림길·내구도
public class PlayerArmor
{
    public enum Branch { None, A, B }
    public const int MaxLevel = 2;   // 0 = 시작, 1 = 갈림길, 2 = 마지막

    public class PartState
    {
        public ArmorPartTree tree;
        public int level;
        public Branch branch;
        public float durability;
    }

    readonly Dictionary<ArmorPart, PartState> parts = new();
    readonly PlayerStatus status;
    StatModifier speedModifier;

    public event Action OnArmorChanged;   // HUD·부위 모델 교체용

    public PlayerArmor(IEnumerable<ArmorPartTree> trees, PlayerStatus status = null)
    {
        this.status = status;
        if (trees != null)
            foreach (var t in trees)
                if (t != null) parts[t.part] = new PartState { tree = t, durability = t.maxDurability };
        RefreshSpeed();
    }

    public PartState GetPart(ArmorPart part) => parts.TryGetValue(part, out var s) ? s : null;

    // 내구도 0인 부위는 효과 없음 (최대 내구도 0 = 미정 → 안 닳음)
    public static bool IsWorking(PartState s) => s.tree.maxDurability <= 0f || s.durability > 0f;

    static IEnumerable<ArmorNode> OpenNodes(PartState s)
    {
        yield return s.tree.start;
        if (s.level >= 1) yield return s.branch == Branch.B ? s.tree.branchB : s.tree.branchA;
        if (s.level >= 2) yield return s.tree.final;
    }

    public float Defense
    {
        get
        {
            float sum = 0f;
            foreach (var s in parts.Values)
                if (IsWorking(s)) foreach (var n in OpenNodes(s)) sum += n.defense;
            return sum;
        }
    }

    public float Get(ArmorEffect effect)
    {
        float sum = 0f;
        foreach (var s in parts.Values)
        {
            if (!IsWorking(s)) continue;
            foreach (var n in OpenNodes(s))
                if (n.effects != null)
                    foreach (var e in n.effects) if (e.effect == effect) sum += e.value;
        }
        return sum;
    }

    // 맞을 때: 방어력(고정값)을 빼고 데미지 감소(비율)를 곱함. 최소 1 (원래 1보다 작으면 그대로). 그리고 모든 부위 내구도 감소
    public float ApplyDefense(float damage)
    {
        if (damage <= 0f) return damage;
        float result = Reduce(damage, Defense, Get(ArmorEffect.DamageReduction));
        Wear();
        return result;
    }

    public static float Reduce(float damage, float defense, float reduction)
        => Mathf.Max(Mathf.Min(1f, damage), (damage - defense) * (1f - Mathf.Clamp01(reduction)));

    void Wear()
    {
        bool changed = false;
        foreach (var s in parts.Values)
        {
            if (s.tree.maxDurability <= 0f || s.tree.durabilityLossPerHit <= 0f || s.durability <= 0f) continue;
            bool wasWorking = IsWorking(s);
            s.durability = Mathf.Max(0f, s.durability - s.tree.durabilityLossPerHit);
            if (wasWorking != IsWorking(s)) changed = true;
        }
        if (changed) Changed();
    }

    // 다음 노드: 시작에서는 갈림길 A/B (일자 트리면 A만), 갈림길에서는 마지막
    static ArmorNode NextNode(PartState s, Branch branch)
    {
        if (s.level >= MaxLevel) return null;
        if (s.level == 1) return s.tree.final;
        if (branch == Branch.A) return s.tree.branchA;
        if (branch == Branch.B && s.tree.hasBranch) return s.tree.branchB;
        return null;
    }

    public bool CanUpgrade(ArmorPart part, Branch branch, Inventory bag)
    {
        var s = GetPart(part);
        if (s == null) return false;
        var node = NextNode(s, branch);
        return node != null && RecipeSO.HasAll(node.cost, bag);
    }

    // 갈림길은 한 번 고르면 되돌리기 없음
    public bool Upgrade(ArmorPart part, Branch branch, Inventory bag)
    {
        var s = GetPart(part);
        if (s == null) return false;
        var node = NextNode(s, branch);
        if (node == null || !RecipeSO.Consume(node.cost, bag)) return false;
        if (s.level == 0) s.branch = branch;
        s.level++;
        Changed();
        return true;
    }

    public bool CanRepair(ArmorPart part, Inventory bag)
    {
        var s = GetPart(part);
        return s != null && s.tree.maxDurability > 0f && s.durability < s.tree.maxDurability
            && RecipeSO.HasAll(s.tree.repairCost, bag);
    }

    public bool Repair(ArmorPart part, Inventory bag)
    {
        if (!CanRepair(part, bag)) return false;
        var s = GetPart(part);
        RecipeSO.Consume(s.tree.repairCost, bag);
        s.durability = s.tree.maxDurability;
        Changed();
        return true;
    }

    void Changed()
    {
        RefreshSpeed();
        OnArmorChanged?.Invoke();
    }

    // 이동 속도는 PlayerStatus.SpeedMultiplier가 Modifiers에서 읽음
    // 세이브에서 불러오기
    public void SetPart(ArmorPart part, int level, Branch branch, float durability)
    {
        var s = GetPart(part);
        if (s == null) return;
        s.level = Mathf.Clamp(level, 0, MaxLevel);
        s.branch = s.level >= 1 ? branch : Branch.None;
        s.durability = s.tree.maxDurability > 0f ? Mathf.Clamp(durability, 0f, s.tree.maxDurability) : durability;
        RefreshSpeed();
        OnArmorChanged?.Invoke();
    }

    void RefreshSpeed()
    {
        if (status == null) return;
        if (speedModifier != null) status.Modifiers.Remove(speedModifier);
        speedModifier = null;
        float v = Get(ArmorEffect.MoveSpeed);
        if (v == 0f) return;
        speedModifier = new StatModifier(StatType.Speed, 1f + v, this);
        status.Modifiers.Add(speedModifier);
    }
}
