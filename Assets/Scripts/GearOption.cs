using UnityEngine;

[System.Serializable]
public struct GearOption
{
    public enum Kind { None, Speed, Power, Push, Mana, Critical, Reduction, Recovery, Sway,
        RecoverySway, GuardTime, GuardRecovery, HP, MP, BP, All, Accel, MaxSpeed, Drain, AccelDrain }
    public Kind kind;
    public float percent;

    public static GearOption Roll(EquipmentType type)
    {
        if (type == EquipmentType.None) return default;
        GearOption Pick(Kind k,float min,float max) => new GearOption {
            kind = k, percent = Random.Range(Mathf.RoundToInt(min*10),Mathf.RoundToInt(max*10)+1)/10f
        };
        int i = Random.Range(type == EquipmentType.Bow ? 1 : 0, (int)type <= 4 ? 5 : 4);
        return type switch
        {
            EquipmentType.Armor => i switch {
                0 => Pick(Kind.Reduction,1,1), 1 => Pick(Kind.Recovery,1.5f,3),
                2 => Pick(Kind.Sway,1.5f,3), _ => Pick(Kind.RecoverySway,1,2) },
            EquipmentType.Shield => Pick(i switch {
                0 => Kind.GuardTime, 1 => Kind.GuardRecovery, 2 => Kind.Reduction, _ => Kind.Sway },1,3),
            EquipmentType.Pendant => i == 3 ? Pick(Kind.All,1,2) :
                Pick(i==0 ? Kind.HP : i==1 ? Kind.MP : Kind.BP,1.5f,3),
            EquipmentType.Boots => i == 3 ? Pick(Kind.AccelDrain,1,3) :
                Pick(i==0 ? Kind.Accel : i==1 ? Kind.MaxSpeed : Kind.Drain,1,5),
            _ => i switch {
                0 => Pick(Kind.Speed,1.5f,3), 1 => Pick(Kind.Power,3,6),
                2 => Pick(Kind.Push,6.5f,8.5f), 3 => Pick(Kind.Mana,3,6),
                _ => new GearOption { kind=Kind.Critical, percent=Random.Range(6,11)*5 } }
        };
    }

    private float Value(int level) => kind == Kind.Critical ? percent : percent*level;
    public string Describe(int level)
    {
        string name = kind switch {
            Kind.Speed => "공격 시간 감소", Kind.Power => "공격력 증가", Kind.Push => "공격 밀림 증가",
            Kind.Mana => "MP 소모 감소", Kind.Critical => "크리티컬 피해 증가", Kind.Reduction => "피해 감소",
            Kind.Recovery => "피격 후 지연 감소", Kind.Sway => "흔들림 감소", Kind.RecoverySway => "피격 지연 / 흔들림 감소",
            Kind.GuardTime => "방어 시간 증가", Kind.GuardRecovery => "방어 후 지연 감소",
            Kind.HP => "HP 회복 증가", Kind.MP => "MP 회복 증가", Kind.BP => "BP 회복 증가", Kind.All => "모든 회복 증가",
            Kind.Accel => "가속도 증가", Kind.MaxSpeed => "최대 속도 증가", Kind.Drain => "BP 소모 감소",
            Kind.AccelDrain => "가속도 증가 / BP 절약", _ => ""
        };
        return kind == Kind.None ? "부여된 스킬 없음" : $"{name}  {Value(level):0.#}%";
    }

    public EquipmentStatBonus Apply(EquipmentStatBonus b, int level)
    {
        float v = Value(level)/100f;
        switch (kind)
        {
            case Kind.Speed: b.attackTime -= v; break;
            case Kind.Power: b.attackDamage += v; break;
            case Kind.Push: b.attackKnockback += v; break;
            case Kind.Mana: b.manaCost = Mathf.Max(-1,b.manaCost-v); break;
            case Kind.Critical: b.criticalDamage += v; break;
            case Kind.Reduction: b.damageReduction += v; break;
            case Kind.Recovery: b.hitRecovery -= v; break;
            case Kind.Sway: b.receivedKnockback -= v; break;
            case Kind.RecoverySway: b.hitRecovery -= v; b.receivedKnockback -= v; break;
            case Kind.GuardTime: b.defenseTime += v; break;
            case Kind.GuardRecovery: b.defenseRecovery -= v; break;
            case Kind.HP: b.hpRegen += v; break;
            case Kind.MP: b.mpRegen += v; break;
            case Kind.BP: b.bpRegen += v; break;
            case Kind.All: b.hpRegen += v; b.mpRegen += v; b.bpRegen += v; break;
            case Kind.Accel: b.acceleration += v; break;
            case Kind.MaxSpeed: b.maxSpeed += v; break;
            case Kind.Drain: b.bpCost -= v; break;
            case Kind.AccelDrain: b.acceleration += v; b.bpCost -= v; break;
        }
        return b;
    }
}
