using UnityEngine;

public enum ElementType { None, Fire, Water, Wind, Earth }

// 캐릭터별 방어 유형
public enum DefenseType
{
    Dodge,          // 무적 회피형
    Guard,          // 일반 가드형
    SpecialGuard    // 특수 방어형 (추후 구현)
}

[CreateAssetMenu(fileName = "CharacterData", menuName = "Survival/Character Data")]
public class CharacterData : ScriptableObject
{
    [Header("이동 및 회전")]
    public float moveSpeed = 6f;
    public float acceleration = 40f;
    public float turnSpeed = 720f;

    [Header("체력 및 전투")]
    public float maxHp = 100f;
    public float meleeDamage = 20f;
    public float meleeCooldown = 0.4f;

    public float rangedDamage = 12f;
    public float rangedCooldown = 0.6f;
    public float projectileSpeed = 14f;

    [Header("마법진 스킬")]
    public ElementType equippedElement = ElementType.Fire;
    public float skillCooldown = 3.0f;
    public float magicDamage = 15f;
    public float magicProjectileSpeed = 12f;
    public float fireKnockbackForce = 12f;
    public float waterSlowMultiplier = 0.5f;
    public float waterSlowDuration = 2f;

    [Header("캐릭터 방어 유형")]
    public DefenseType defenseType = DefenseType.Dodge;

    [Header("타이밍 회피 (회피형 캐릭터)")]
    public float dodgeDuration = 0.22f;
    public float dodgeInvulnTime = 0.18f;
    public float dodgeBackSpeed = 6f;
    public float dodgeCooldown = 0f;

    [Header("일반 가드 (가드형 캐릭터)")]

    [Tooltip("기본 가드 활성 시간")]
    [Min(0f)]
    public float guardDuration = 0.5f;

    [Tooltip("가드 종료 후 행동 제한 시간")]
    [Min(0f)]
    public float guardRecoveryTime = 0.15f;

    [Tooltip("방패 미장착 시 기본 가드 피해 감소율")]
    [Range(0f, 1f)]
    public float guardDamageReduction = 0.5f;

    [Tooltip("가드 동작 종료 후 추가 재사용 대기 시간")]
    [Min(0f)]
    public float guardCooldown = 0f;
}