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

    [Header("타이밍 회피")]
    public float dodgeDuration = 0.22f;       // 회피 상태 유지 시간(연타 방지 겸용)
    public float dodgeInvulnTime = 0.18f;     // 실제 무적 판정 시간
    public float dodgeBackSpeed = 10f;        // 뒤로 빠지는 속도
    public float dodgeCooldown = 0.8f;
}
