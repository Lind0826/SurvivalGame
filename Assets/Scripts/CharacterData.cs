using UnityEngine;

public enum ElementType { None, Fire, Water, Wind, Earth }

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
    public float fireKnockbackForce = 12f;    // 불: 넉백 속도 (0.2초간 적용)
    public float waterSlowMultiplier = 0.5f;  // 물: 이동 속도 배율 (0.5 = 절반)
    public float waterSlowDuration = 2f;      // 물: 둔화 지속 시간

    [Header("타이밍 회피 (피격 직전 입력)")]
    public float dodgeDuration = 0.22f;       // 회피 모션 시간 (끝날 때까지 재발동 불가)
    public float dodgeInvulnTime = 0.18f;     // 모션 시작부터 적용되는 무적 시간
    public float dodgeBackSpeed = 6f;         // 뒤로 빠지는 속도 ("아주 살짝")
    public float dodgeCooldown = 0f;          // 모션 종료 후 추가 대기. 원작은 모션 끝나면 바로 가능 → 0
}
