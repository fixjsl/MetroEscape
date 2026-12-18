using System;
using UnityEngine;
[CreateAssetMenu(fileName = "NewMonsterStatus", menuName = "MonsterStatus")]
public class MonsterStatus : ScriptableObject
{
    public string Name;
    public float Maxhp;
    private float hp;
    public float Hp
    {
        get => hp;
        set
        {
            bool wasAlive = hp > 0;
            hp = Mathf.Clamp(value, 0, Maxhp);
            ChangeHP?.Invoke(hp);
            if (wasAlive && hp <= 0) OnDie?.Invoke();
        }
    }
    public float speed;
    public float chasespeed;
    public float atk;
    public float atk_range;
    public float atkdelay;
    [Range(0f, 100f)] public float bleedChance;   // 플레이어에게 출혈을 걸 확률 (%). 지금은 모두 0

    public float cryThreshold;
    public Vector3 detectHalfExtents;
    private float _detection_gauge;
    public float detection_gauge
    {
        get => _detection_gauge;
        set => _detection_gauge = Mathf.Clamp(value, 0, 100);
    }
    public float recovery;
    public float detectionSpeed = 10f;
    public float senseTime = 2.5f;   // 손전등으로 비춰서 감지(윤곽선 다 참)까지 걸리는 시간(초). 기획 2~3초
    public float senseKeepTime = 10f; // 감지된 뒤 이 시간(초) 동안 다시 안 비추면 감지가 풀림
    public AudioClip crysound;
    public Vector3 battleHalfExtents;
    public float stunTime;

    public float knockbackForce;
    public float minSeparation = 20f;
    public float maxSeparation = 25f;
    public float battleWalkSpeed = 2f;
    public string[] attackAnimNames = { "attack1", "attack2", "attack3" };
    private int[] _attackHashes;
    public int[] AttackHashes => _attackHashes ??= System.Array.ConvertAll(attackAnimNames, UnityEngine.Animator.StringToHash);

    public event Action<float> ChangeHP;
    public event Action OnDie;

    // 밤 강화: 최대 HP·공격력에 배율 (낮이면 1 = 원래 값). HP는 비율을 유지해서 늘고 줆
    [NonSerialized] float baseMaxhp, baseAtk;   // 배율 전 원래 값
    public void CaptureBase() { baseMaxhp = Maxhp; baseAtk = atk; }   // Instantiate 직후 한 번
    public void ApplyPower(float k)
    {
        float ratio = Maxhp > 0 ? Hp / Maxhp : 1f;   // Maxhp를 바꾸기 전에 비율부터 (Hp setter가 Maxhp로 Clamp함)
        Maxhp = baseMaxhp * k;
        atk = baseAtk * k;
        if (Hp > 0) Hp = Maxhp * ratio;   // 죽은 몬스터는 그대로 (살아나면 안 됨)
    }
}