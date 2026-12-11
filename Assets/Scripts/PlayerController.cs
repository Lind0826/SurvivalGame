using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerController : MonoBehaviour, IStatusReceivable, IResettable
{
    public enum PlayerState
    {
        IdleMove,
        Attack,
        Skill,
        Dodge,
        MagicSkill,
        Charging,
        Guard
    }

    [Header("이동 및 달리기 가속")]
    [SerializeField] private float walkSpeed = 3f;          // 기본 걷기 속도
    [SerializeField] private float maxSprintSpeed = 10.5f;   // 달리기 최대 속도
    [SerializeField] private float sprintAcceleration = 5f;  // 달리는 동안 초당 가속도
    [SerializeField] private float speedDeceleration = 8f;   // 달리기 해제 시 초당 감속량

    [Header("타이밍 회피 (피격 직전에 입력)")]
    [SerializeField] private float dodgeBackSpeed = 6f;      // 뒤로 빠지는 속도 ("아주 살짝")
    [SerializeField] private float dodgeMotionTime = 0.22f;  // 회피 모션 시간 (끝날 때까지 재발동 불가)
    [SerializeField] private float dodgeInvulnTime = 0.18f;  // 입력 순간부터 적용되는 무적 시간
    [SerializeField] private float dodgeRestTime = 0f;       // 모션 종료 후 추가 대기 (원작은 0)

    [Header("검사 일반 가드")]
    [SerializeField, Min(0f)] private float guardDuration = 0.5f;
    [SerializeField, Min(0f)] private float guardRecoveryTime = 0.15f;
    [SerializeField, Range(0f, 1f)] private float guardDamageReduction = 0.5f;
    [SerializeField, Min(0f)] private float guardCooldown = 0f;
    private float guardActiveTimer;

    [Header("스태미나")]
    [SerializeField] private float maxStamina = 200f;
    [SerializeField] private float staminaDrainRate = 28f;     // 달릴 때 초당 소모량
    [SerializeField] private float staminaRegenRate = 18f;     // 마나와 스태미나의 공통 초당 회복량
    [SerializeField] private float minStaminaToSprint = 15f;   // 소진 후 다시 달리기 시작할 최소 스태미나

    private float currentStamina;
    private bool isStaminaExhausted;

    [Header("마나")]
    [SerializeField, Min(1f)] private float maxMana = 100f;
    [SerializeField, Min(0f)] private float attackManaCost = 10f;
    [SerializeField, Min(0f)] private float magicCircleManaCost = 15f;

    private float currentMana;

    private float currentMoveSpeed;
    private bool isSprinting;

    [Header("공격 및 원거리 공격")]
    [SerializeField] private float attackRange = 1.2f;
    [SerializeField] private LayerMask targetLayer;

    [SerializeField] private Transform firePoint;
    [SerializeField] private GameObject projectilePrefab;
    [SerializeField] private GameObject fireballPrefab;
    [SerializeField] private float projectileSpeed = 14f;
    [Header("전투 디버그")]
    [SerializeField] private bool showCombatDebug = true;
    [SerializeField] private bool showDefenseDebug = true;
    [SerializeField] private bool showRegenDebug = true;
    [SerializeField] private bool showBootsDebug = true;
    [SerializeField] private bool showMagicDebug = true;
    private float magicDebugElapsed;
    private float bootsDebugTime;
    private float bootsDebugDrain;
    private float bootsDebugAccelTime;
    private float bootsDebugSpeedGain;
    private float regenDebugTime;
    private Vector3 regenDebugTotal;

    [Header("검사 기본 공격 능력치")]
    [SerializeField, Min(0f)] private float swordsmanMeleeDamage = 25f;
    [SerializeField, Min(0.05f)] private float swordsmanMeleeInterval = 0.35f;
    [SerializeField, Min(0f)] private float swordsmanRangedDamage = 12f;
    [SerializeField, Min(0.05f)] private float swordsmanRangedInterval = 0.8f;

    [Header("화염술사 기본 공격 능력치")]
    [SerializeField, Min(0f)] private float mageMeleeDamage = 12f;
    [SerializeField, Min(0.05f)] private float mageMeleeInterval = 0.6f;
    [SerializeField, Min(0f)] private float mageRangedDamage = 25f;
    [SerializeField, Min(0.05f)] private float mageRangedInterval = 0.45f;

    [Header("마법진 스킬 (장착한 마법진 속성에 따라 달라짐)")]
    [SerializeField] private KeyCode magicSkillKey = KeyCode.Q;
    [SerializeField] private ElementType equippedElement = ElementType.Fire;
    [SerializeField] private float magicSkillCooldown = 3f;
    [SerializeField] private float magicDamage = 15f;
    [SerializeField] private float magicProjectileSpeed = 12f;
    [SerializeField] private float fireKnockbackForce = 12f;   // 불: 강한 넉백
    [SerializeField] private float waterSlowMultiplier = 0.5f; // 물: 이동 속도 배율
    [SerializeField] private float waterSlowDuration = 2f;     // 물: 둔화 지속 시간

    [Header("데이터 연결 (선택, 넣으면 회피·마법진 값이 데이터 에셋 기준으로 덮어씀)")]
    [SerializeField] private CharacterData characterData;

    [Header("체력")]
    [SerializeField] private float maxHp = 100f;
    // 펜던트의 HP 회복률이 적용되는 기본 초당 회복량
    [SerializeField, Min(0f)] private float baseHpRegenRate = 0.5f;

    // 현재 장착 장비의 능력치 보너스
    private EquipmentStatBonus weaponBonus;
    private EquipmentStatBonus armorBonus;
    private EquipmentType weaponType;
    private EquipmentType armorType;
    private float hitRecoveryTimer;
    private bool UsesShield => armorType == EquipmentType.Shield;
    private bool HasMeleeWeapon => weaponType is EquipmentType.Sword or EquipmentType.Axe;
    private bool HasRangedWeapon => weaponType is EquipmentType.Staff or EquipmentType.Bow;
    private EquipmentStatBonus MeleeBonus => HasMeleeWeapon ? weaponBonus : default;
    private EquipmentStatBonus RangedBonus => HasRangedWeapon ? weaponBonus : default;

    private float BaseMeleeDamage => IsSwordsman ? swordsmanMeleeDamage : mageMeleeDamage;
    private float BaseMeleeInterval => IsSwordsman ? swordsmanMeleeInterval : mageMeleeInterval;
    private float BaseRangedDamage => IsSwordsman ? swordsmanRangedDamage : mageRangedDamage;
    private float BaseRangedInterval => IsSwordsman ? swordsmanRangedInterval : mageRangedInterval;

    private const float KnockbackDuration = 0.2f;
    private const float BaseHitKnockback = 5f;

    private Rigidbody2D rb;
    private PlayerState state = PlayerState.IdleMove;

    private float currentHp;
    private Vector2 moveInput;
    private Vector2 lastMoveDir = Vector2.down;
    private float stateTimer;
    private float attackTimer;
    private float skillTimer;
    private float magicTimer;
    private float attackMotionDuration;
    private bool attackReleasePending;
    private Sprite throwingDagger;

    private static bool IsSwordsman =>
        GameFlowManager.Instance != null &&
        GameFlowManager.Instance.selectedCharacter == GameFlowManager.SwordsmanName;
    // 마법진 시전 관련 변수
    private EquipmentCard chargingMagicCard;
    private float chargeTimer;
    private float totalChargeTime;
    private Vector2 chargeDirection;
    private Vector2 chargeVelocity;

    // 외부 UI에서 사용할 시전 정보
    public bool IsCharging => state == PlayerState.Charging;

    public float ChargeProgress =>
        IsCharging && totalChargeTime > 0f
        ? Mathf.Clamp01(1f - chargeTimer / totalChargeTime)
        : 0f;
    private float dodgeCooldownTimer;
    private float dodgeInvulnTimer;
    private Vector2 dodgeDir;
    private Vector3 startPosition;

    private Vector2 knockbackVelocity;
    private float knockbackTimer;
    private float slowMultiplier = 1f;
    private float slowTimer;
    private float SlowMul => slowTimer > 0f ? slowMultiplier : 1f;

    // 무적 중에 공격이 닿아 실제로 피했을 때 (이펙트·효과음 연결용)
    public event System.Action OnDodgeSucceeded;

    public bool IsGuarding => state == PlayerState.Guard && guardActiveTimer > 0f;
    public bool IsInvulnerable => state == PlayerState.Dodge && dodgeInvulnTimer > 0f;
    public bool IsIdleForVisual => rb != null && currentHp > 0f &&
        state == PlayerState.IdleMove && knockbackTimer <= 0f &&
        moveInput.sqrMagnitude < .01f && rb.linearVelocity.sqrMagnitude < .01f;

    internal Vector2 SprintDirection => lastMoveDir;
    internal bool IsSprintingForEffects => isSprinting && knockbackTimer <= 0f && currentHp > 0f;

    public bool IsSprintingForVisual => isSprinting && state == PlayerState.IdleMove &&
        knockbackTimer <= 0f && currentHp > 0f;

    public bool IsWalkingForVisual => rb != null && currentHp > 0f &&
        state == PlayerState.IdleMove && !isSprinting && knockbackTimer <= 0f &&
        moveInput.sqrMagnitude >= .01f && rb.linearVelocity.sqrMagnitude >= .01f;

    public bool TryGetSwordsmanAttack(out bool throwing, out int frame)
    {
        throwing = state == PlayerState.Skill;
        frame = 0;
        if (!IsSwordsman || attackMotionDuration <= 0f || currentHp <= 0f ||
            (state != PlayerState.Attack && !throwing))
            return false;

        float progress = 1f - stateTimer / attackMotionDuration;
        frame = Mathf.Clamp((int)(progress * 4f), 0, 3);
        return true;
    }

    public bool TryGetCasterAttack(out bool ranged, out float progress)
    {
        ranged = state == PlayerState.Skill;
        progress = 0f;
        if (IsSwordsman || attackMotionDuration <= 0f || currentHp <= 0f ||
            (state != PlayerState.Attack && !ranged))
            return false;

        progress = Mathf.Clamp01(1f - stateTimer / attackMotionDuration);
        return true;
    }

    public float HealthRatio => Mathf.Clamp01(currentHp / Mathf.Max(1f, maxHp));
    public float ManaRatio => Mathf.Clamp01(currentMana / maxMana);
    public float StaminaRatio => Mathf.Clamp01(currentStamina / Mathf.Max(1f, maxStamina));

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        startPosition = transform.position;
        ApplyCharacterData();


        RefreshEquipmentBonuses();

        currentHp = maxHp;
        currentStamina = maxStamina;
        currentMana = maxMana;
        gameObject.AddComponent<PlayerResourceBars>();
        gameObject.AddComponent<PlayerSprintDust>();
        throwingDagger = Resources.Load<Sprite>("LindCapeHero/SwordsmanCombat/ThrowingDagger");
    }

    // 새 판 시작 시 GameFlowManager가 호출: 체력·스태미나·타이머·위치를 처음 상태로 되돌린다
    public void ResetState()
    {
        currentHp = maxHp;
        currentStamina = maxStamina;
        currentMana = maxMana;
        isStaminaExhausted = false;
        chargingMagicCard = null;
        chargeTimer = 0f;
        totalChargeTime = 0f;
        chargeVelocity = Vector2.zero;
        currentMoveSpeed = 0f;
        isSprinting = false;

        state = PlayerState.IdleMove;
        stateTimer = 0f;
        attackMotionDuration = 0f;
        attackReleasePending = false;
        attackTimer = 0f;
        skillTimer = 0f;
        magicTimer = 0f;
        dodgeCooldownTimer = 0f;
        dodgeInvulnTimer = 0f;
        guardActiveTimer = 0f;
        regenDebugTime = 0f;
        regenDebugTotal = Vector3.zero;
        ResetBootsDebug();

        knockbackTimer = 0f;
        hitRecoveryTimer = 0f;
        slowTimer = 0f;
        slowMultiplier = 1f;

        moveInput = Vector2.zero;
        lastMoveDir = Vector2.down;
        if (firePoint != null) firePoint.localPosition = lastMoveDir * 0.8f;

        transform.position = startPosition;
        rb.position = startPosition;
        rb.linearVelocity = Vector2.zero;
    }

    private void ApplyCharacterData()
    {
        if (characterData == null) return;

        dodgeMotionTime = characterData.dodgeDuration;
        dodgeInvulnTime = characterData.dodgeInvulnTime;
        dodgeBackSpeed = characterData.dodgeBackSpeed;
        dodgeRestTime = characterData.dodgeCooldown;

        equippedElement = characterData.equippedElement;
        magicSkillCooldown = characterData.skillCooldown;
        magicDamage = characterData.magicDamage;
        magicProjectileSpeed = characterData.magicProjectileSpeed;
        fireKnockbackForce = characterData.fireKnockbackForce;
        waterSlowMultiplier = characterData.waterSlowMultiplier;
        waterSlowDuration = characterData.waterSlowDuration;
    }
    public void RefreshEquipmentBonuses()
    {
        var manager = EquipmentUpgradeManager.Instance;
        var weapon = manager != null ? manager.weapon : null;
        var armor = manager != null ? manager.armor : null;
        weaponType = weapon?.equipmentType ?? EquipmentType.None;
        armorType = armor?.equipmentType ?? EquipmentType.None;
        weaponBonus = weapon == null ? default :
            EquipmentUpgradeManager.GetEquipmentBonus(weaponType, weapon.element, weapon.enhanceLevel);
        armorBonus = armor == null ? default :
            EquipmentUpgradeManager.GetEquipmentBonus(armorType, armor.element, armor.enhanceLevel);
    }

    private void Update()
    {
        if (GameFlowManager.Instance != null && GameFlowManager.Instance.currentState != GameFlowManager.FlowState.Playing)
        {
            currentMoveSpeed = 0f;
            isSprinting = false;
            return;
        }

        if (currentHp > 0f && baseHpRegenRate > 0f)
            currentHp = TrackRegen(currentHp, Mathf.Min(maxHp, currentHp + baseHpRegenRate * (1f + armorBonus.hpRegen) * Time.deltaTime), 0);

        if (hitRecoveryTimer > 0f) hitRecoveryTimer -= Time.deltaTime;

        if (state is PlayerState.IdleMove or PlayerState.Dodge)
        {
            currentMana = TrackRegen(currentMana, Mathf.Min(maxMana, currentMana + staminaRegenRate * (1f + armorBonus.mpRegen) * Time.deltaTime), 1);
        }

        if (attackTimer > 0f) attackTimer -= Time.deltaTime;
        if (skillTimer > 0f) skillTimer -= Time.deltaTime;
        if (magicTimer > 0f) magicTimer -= Time.deltaTime;
        if (dodgeCooldownTimer > 0f) dodgeCooldownTimer -= Time.deltaTime;
        if (dodgeInvulnTimer > 0f) dodgeInvulnTimer -= Time.deltaTime;
        if (guardActiveTimer > 0f) guardActiveTimer = Mathf.Max(0f, guardActiveTimer - Time.deltaTime);
        if (slowTimer > 0f) slowTimer -= Time.deltaTime;

        // 마법진 시전 중
        if (state == PlayerState.Charging)
        {
            UpdateMagicCharge();
            return;
        }

        // 공격 모션 및 검사 타격 타이밍은 이동과 별도로 처리
        if (state is PlayerState.Attack or PlayerState.Skill)
        {
            stateTimer -= Time.deltaTime;
            if (attackReleasePending && stateTimer <= attackMotionDuration * 0.5f)
            {
                attackReleasePending = false;
                if (currentHp > 0f && knockbackTimer <= 0f)
                {
                    if (state == PlayerState.Attack)
                    {
                        if (IsSwordsman)
                        {
                            var weapon = EquipmentCardManager.Instance?.EquippedCards[(int)EquipmentSlotType.Weapon];
                            Vector2 origin = (Vector2)transform.position + Vector2.up * 0.08f;
                            SwordSweepTrail.Show(transform, origin, lastMoveDir, weapon?.element ?? ElementType.None,
                                GetComponentInChildren<SpriteRenderer>());
                        }
                        ResolveMeleeAttack();
                    }
                    else if (state == PlayerState.Skill)
                    {
                        ReleaseRangedAttack(throwingDagger);
                    }
                }
            }

            if (stateTimer <= 0f)
            {
                state = PlayerState.IdleMove;
                attackMotionDuration = 0f;
            }
        }

        if (state is PlayerState.IdleMove or PlayerState.Attack or PlayerState.Skill)
        {
            float h = Input.GetAxisRaw("Horizontal");
            float v = Input.GetAxisRaw("Vertical");
            moveInput = new Vector2(h, v).normalized;

            bool hasMoveInput = moveInput.sqrMagnitude > 0.01f;
            bool wantsSprint = hasMoveInput && (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift));

            if (hasMoveInput)
            {
                lastMoveDir = moveInput;
                if (firePoint != null)
                {
                    firePoint.localPosition = lastMoveDir * 0.8f;
                }
            }

            // 스태미나 소진 여부 판정 (0이 되면 소진, Shift를 떼고 minStaminaToSprint 이상 차오르면 해제)
            if (currentStamina <= 0f)
            {
                currentStamina = 0f;
                isStaminaExhausted = true;
            }
            else if (isStaminaExhausted && !wantsSprint && currentStamina >= minStaminaToSprint)
            {
                isStaminaExhausted = false;
            }

            isSprinting = wantsSprint && !isStaminaExhausted && currentStamina > 0f;

            if (isSprinting)
            {
                float bpBeforeSprint = currentStamina;
                // 달리기 중 스태미나 소모 및 속도 가속
                currentStamina = Mathf.Max(0f, currentStamina - staminaDrainRate * (1f + armorBonus.bpCost) * Time.deltaTime);

                float currentWalkSpeed = walkSpeed;
                float currentMaxSprintSpeed = maxSprintSpeed * (1f + armorBonus.maxSpeed);

                if (currentMoveSpeed < currentWalkSpeed)
                {
                    currentMoveSpeed = currentWalkSpeed;
                }

                float speedBeforeAcceleration = currentMoveSpeed;
                currentMoveSpeed = Mathf.MoveTowards(
                    currentMoveSpeed,
                    currentMaxSprintSpeed,
                    sprintAcceleration * (1f + armorBonus.acceleration) * Time.deltaTime
                );

                TrackBootsSprint(bpBeforeSprint, speedBeforeAcceleration, currentMaxSprintSpeed);

                if (currentStamina <= 0f)
                {
                    isStaminaExhausted = true;
                    isSprinting = false;
                }
            }
            else
            {
                // 걷거나 정지한 동안, 소진 여부와 관계없이 회복
                currentStamina = TrackRegen(currentStamina, Mathf.Min(maxStamina, currentStamina + staminaRegenRate * (1f + armorBonus.bpRegen) * Time.deltaTime), 2);

                // 걷기 상태 감속 또는 정지 감속
                float currentWalkSpeed = walkSpeed;

                if (hasMoveInput)
                {
                    currentMoveSpeed = currentMoveSpeed > currentWalkSpeed
                        ? Mathf.MoveTowards(currentMoveSpeed, currentWalkSpeed, speedDeceleration * Time.deltaTime)
                        : currentWalkSpeed;
                }
                else
                {
                    currentMoveSpeed = Mathf.MoveTowards(currentMoveSpeed, 0f, speedDeceleration * Time.deltaTime);
                }
            }

            // 공격 모션 중에는 이동만 허용하고 새 행동은 기존처럼 제한
            if (state != PlayerState.IdleMove) return;

            if (Input.GetKeyDown(KeyCode.Space) && dodgeCooldownTimer <= 0f)
            {
                if (IsSwordsman) StartGuard();
                else StartDodge();
            }
            else if (hitRecoveryTimer > 0f) return;
            else if (Input.GetKeyDown(magicSkillKey) && magicTimer <= 0f)
            {
                StartMagicSkill();
            }
            else if (Input.GetMouseButtonDown(1) && skillTimer <= 0f)
            {
                StartSkill();
            }
            else if (Input.GetMouseButtonDown(0) && attackTimer <= 0f)
            {
                StartAttack();
            }
        }
        else
        {
            currentMoveSpeed = 0f;
            isSprinting = false;
            stateTimer -= Time.deltaTime;
            if (stateTimer <= 0f)
            {
                state = PlayerState.IdleMove;
                attackMotionDuration = 0f;
            }
        }
    }


    // 실제 회복량만 기록 (피격, 소모, 최대치 제한과 구분)
    private float TrackRegen(float before, float after, int resource)
    {
        if (showRegenDebug && armorType == EquipmentType.Pendant)
            regenDebugTotal[resource] += after - before;
        return after;
    }

    private void ResetBootsDebug()
    {
        bootsDebugTime = 0f;
        bootsDebugDrain = 0f;
        bootsDebugAccelTime = 0f;
        bootsDebugSpeedGain = 0f;
    }

    // 실제 BP 감소량과 가속 구간의 속도 변화량만 측정한다.
    private void TrackBootsSprint(float bpBefore, float speedBefore, float targetSpeed)
    {
        if (!showBootsDebug || armorType != EquipmentType.Boots || currentHp <= 0f ||
            knockbackTimer > 0f || slowTimer > 0f || Time.deltaTime <= 0f)
        {
            ResetBootsDebug();
            return;
        }
        bootsDebugTime += Time.deltaTime;
        bootsDebugDrain += bpBefore - currentStamina;
        // 최대 속도에 도달하는 마지막 프레임은 가속도 평균에서 제외한다.
        if (currentMoveSpeed > speedBefore && currentMoveSpeed < targetSpeed)
        {
            bootsDebugAccelTime += Time.deltaTime;
            bootsDebugSpeedGain += currentMoveSpeed - speedBefore;
        }
        if (bootsDebugTime < 1f) return;
        string measuredAccel = bootsDebugAccelTime > 0f
            ? (bootsDebugSpeedGain / bootsDebugAccelTime).ToString("F4") : "가속 구간 없음";
        Debug.Log($"[신발 - 달리기]\n측정 시간: {bootsDebugTime:F4}초\n" +
            $"최대 속도 증감률: {armorBonus.maxSpeed:P0} / 목표 최대 속도: {targetSpeed:F4}\n" +
            $"현재 이동 속도: {currentMoveSpeed:F4} / Rigidbody 속도: {rb.linearVelocity.magnitude:F4}\n" +
            $"가속도 증감률: {armorBonus.acceleration:P0} / 이론 가속도: {sprintAcceleration * (1f + armorBonus.acceleration):F4} / 실제 가속도: {measuredAccel}\n" +
            $"BP 소모 증감률: {armorBonus.bpCost:P0} / 이론 초당: {staminaDrainRate * (1f + armorBonus.bpCost):F4} / 실제 초당: {bootsDebugDrain / bootsDebugTime:F4}\n" +
            $"현재 BP: {currentStamina:F2}/{maxStamina}");
        ResetBootsDebug();
    }

    private void LateUpdate()
    {
        if (!isSprinting || !showBootsDebug || armorType != EquipmentType.Boots ||
            state == PlayerState.Charging || currentHp <= 0f ||
            (GameFlowManager.Instance != null && GameFlowManager.Instance.currentState != GameFlowManager.FlowState.Playing))
            ResetBootsDebug();
        if (!showRegenDebug || armorType != EquipmentType.Pendant || currentHp <= 0f ||
            (GameFlowManager.Instance != null && GameFlowManager.Instance.currentState != GameFlowManager.FlowState.Playing))
        {
            regenDebugTime = 0f;
            regenDebugTotal = Vector3.zero;
            return;
        }
        regenDebugTime += Time.deltaTime;
        if (regenDebugTime < 1f) return;
        Vector3 rate = regenDebugTotal / regenDebugTime;
        Debug.Log($"[펜던트 - 회복]\n측정 시간: {regenDebugTime:F4}초\n" +
            $"HP 증가율: {armorBonus.hpRegen:P0} / 이론 초당: {baseHpRegenRate * (1f + armorBonus.hpRegen):F4} / 실제 초당: {rate.x:F4}\n" +
            $"MP 증가율: {armorBonus.mpRegen:P0} / 이론 초당: {staminaRegenRate * (1f + armorBonus.mpRegen):F4} / 실제 초당: {rate.y:F4}\n" +
            $"BP 증가율: {armorBonus.bpRegen:P0} / 이론 초당: {staminaRegenRate * (1f + armorBonus.bpRegen):F4} / 실제 초당: {rate.z:F4}\n" +
            $"현재 HP: {currentHp:F2}/{maxHp} / MP: {currentMana:F2}/{maxMana} / BP: {currentStamina:F2}/{maxStamina}");
        regenDebugTime = 0f;
        regenDebugTotal = Vector3.zero;
    }

    private void FixedUpdate()
    {
        if (GameFlowManager.Instance != null &&
            GameFlowManager.Instance.currentState !=
            GameFlowManager.FlowState.Playing)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        // 넉백 중에는 넉백 이동 우선
        if (knockbackTimer > 0f)
        {
            rb.linearVelocity = knockbackVelocity;
            knockbackTimer -= Time.fixedDeltaTime;
            return;
        }

        // 마법진 시전 중 관성 감속
        if (state == PlayerState.Charging)
        {
            chargeVelocity = Vector2.MoveTowards(
                chargeVelocity,
                Vector2.zero,
                speedDeceleration * Time.fixedDeltaTime
            );

            rb.linearVelocity = chargeVelocity;
            return;
        }

        // 기존 일반 이동
        if (state is PlayerState.IdleMove or PlayerState.Attack or PlayerState.Skill)
        {
            Vector2 velDir = moveInput.sqrMagnitude > 0.01f
                ? moveInput
                : (currentMoveSpeed > 0.01f
                    ? lastMoveDir
                    : Vector2.zero);

            rb.linearVelocity =
                velDir * currentMoveSpeed * SlowMul;
        }
        // 기존 회피 이동
        else if (state == PlayerState.Dodge)
        {
            rb.linearVelocity = dodgeDir * dodgeBackSpeed;
        }
        else
        {
            rb.linearVelocity = Vector2.zero;
        }
    }



    private bool TrySpendMana(float amount)
    {
        if (currentMana < amount) return false;

        currentMana -= amount;
        return true;
    }

    private void StartAttack()
    {
        if (!TrySpendMana(attackManaCost * (1f + MeleeBonus.manaCost))) return;

        state = PlayerState.Attack;
        attackTimer = Mathf.Max(0.05f, BaseMeleeInterval * (1f + MeleeBonus.attackTime));
        stateTimer = attackMotionDuration = attackTimer * 0.9f;
        attackReleasePending = true;
        if (showCombatDebug) LogCombatStats(false, attackTimer);
    }

    // 공격 시작 시 계산된 능력치를 출력한다. 실제 전투 수치는 변경하지 않는다.
    private void LogCombatStats(bool ranged, float interval)
    {
        var bonus = ranged ? RangedBonus : MeleeBonus;
        float baseDamage = ranged ? BaseRangedDamage : BaseMeleeDamage;
        float baseInterval = ranged ? BaseRangedInterval : BaseMeleeInterval;
        bool hasWeapon = ranged ? HasRangedWeapon : HasMeleeWeapon;
        string character = IsSwordsman ? "검사" : "화염술사";
        string attack = ranged ? "원거리 공격" : "근접 공격";
        string projectileInfo = ranged
            ? $"\n투사체 속도: {projectileSpeed * (1f + bonus.projectileSpeed):0.#####}"
            : "";

        Debug.Log($"[{character} - {attack}]" +
            $"\n장착 무기: {weaponType} / 보너스 적용: {hasWeapon}" +
            $"\n기본 대미지: {baseDamage:0.#####}" +
            $"\n최종 대미지: {baseDamage * (1f + bonus.attackDamage):0.#####}" +
            $"\n기본 공격 간격: {baseInterval:0.#####}초" +
            $"\n최종 공격 간격: {interval:0.#####}초" +
            $"\n최종 공격 모션: {attackMotionDuration:0.#####}초" +
            $"\nMP 소모량: {attackManaCost * (1f + bonus.manaCost):0.#####}" +
            $"\n무기 넉백 설정값: {(hasWeapon ? BaseHitKnockback * (1f + bonus.attackKnockback) : 0f):0.#####}" +
            projectileInfo);
    }

    private void ResolveMeleeAttack()
    {
        // 기본 공격력 + 장비의 근접 공격력 보너스
        float finalDamage = BaseMeleeDamage * (1f + MeleeBonus.attackDamage);

        Vector2 hitCenter = (Vector2)transform.position + lastMoveDir * 0.9f;
        Collider2D[] hits = Physics2D.OverlapCircleAll(hitCenter, attackRange, targetLayer);

        foreach (var hit in hits)
        {
            Vector2 contact = hit.ClosestPoint(transform.position);
            if (hit.TryGetComponent<PlayerController>(out var other) && other != this)
            {
                if (IsSwordsman && !other.IsInvulnerable) SwordSweepTrail.ShowImpact(contact, hit.GetComponentInChildren<SpriteRenderer>());
                other.TakeDamage(finalDamage);
                ApplyWeaponKnockback(other, hit.transform.position, MeleeBonus.attackKnockback);
            }
            else if (hit.TryGetComponent<EnemyBotController>(out var bot))
            {
                if (IsSwordsman) SwordSweepTrail.ShowImpact(contact, hit.GetComponentInChildren<SpriteRenderer>());
                bot.TakeDamage(finalDamage);

                ApplyWeaponKnockback(bot, hit.transform.position, MeleeBonus.attackKnockback);
            }
            else if (hit.TryGetComponent<FieldDropObject>(out var dropObj))
            {
                if (IsSwordsman) SwordSweepTrail.ShowImpact(contact, hit.GetComponentInChildren<SpriteRenderer>());
                dropObj.TakeDamage(finalDamage);
            }
        }

        Debug.Log($"기본 공격 발동 - 최종 피해량: {finalDamage}");
    }

    private void ApplyWeaponKnockback(IStatusReceivable target, Vector2 position, float bonus)
    {
        if (HasMeleeWeapon)
            target.ApplyKnockback((position - (Vector2)transform.position).normalized, BaseHitKnockback * (1f + bonus));
    }

    // 우클릭: 원거리 공격

    private void StartSkill()
    {
        GameObject selectedPrefab = IsSwordsman ? projectilePrefab : fireballPrefab;
        if (selectedPrefab == null || firePoint == null || !TrySpendMana(attackManaCost * (1f + RangedBonus.manaCost)))
            return;

        state = PlayerState.Skill;

        // 원거리 무기의 공격 시간 보너스 적용
        skillTimer = Mathf.Max(0.05f, BaseRangedInterval * (1f + RangedBonus.attackTime));
        stateTimer = attackMotionDuration = skillTimer * 0.9f;
        attackReleasePending = true;
        if (showCombatDebug) LogCombatStats(true, skillTimer);
    }

    private void ReleaseRangedAttack(Sprite dagger)
    {
        bool isSwordsman = IsSwordsman;
        GameObject selectedPrefab = isSwordsman ? projectilePrefab : fireballPrefab;
        if (firePoint == null || selectedPrefab == null) return;

        // 기본 원거리 공격력 + 활 보너스
        float finalRangedDamage = BaseRangedDamage * (1f + RangedBonus.attackDamage);

        Vector2 direction = lastMoveDir.normalized;
        Quaternion rotation = isSwordsman ? Quaternion.identity :
            Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
        GameObject proj = Instantiate(selectedPrefab, firePoint.position, rotation);

        if (proj.TryGetComponent<Projectile>(out var pScript))
        {
            pScript.Init(gameObject, finalRangedDamage, HasRangedWeapon ? BaseHitKnockback * (1f + RangedBonus.attackKnockback) : 0f);
            if (isSwordsman && dagger != null)
                pScript.UseSpinningDagger(dagger);
            else if (!isSwordsman)
            {
                var caster = GetComponentInChildren<Lind.CapeHero.CapeHeroFacing>();
                pScript.UseCasterFireball(caster != null ? caster.ThrowReleasePoint(direction) : firePoint.position);
            }
        }

        if (proj.TryGetComponent<Rigidbody2D>(out var projRb))
            projRb.linearVelocity = direction * projectileSpeed * (1f + RangedBonus.projectileSpeed);

        Destroy(proj, 2f);

        Debug.Log($"원거리 공격 발동 - 최종 피해량: {finalRangedDamage}");
    }


    // Q: 마법진 스킬. 장착한 마법진 속성에 따라 효과가 달라진다.

    // 마법진 시전 시작
    private void StartMagicSkill()
    {
        EquipmentCardManager manager =
            EquipmentCardManager.Instance;

        if (manager == null) return;

        EquipmentCard card =
            manager.EquippedCards[(int)EquipmentSlotType.MagicCircle];

        if (card == null)
        {
            Debug.Log("장착된 마법진이 없습니다.");
            return;
        }

        if (currentMana < magicCircleManaCost * (1f + card.GetBonus().manaCost) ||
            (card.magicAttackType == MagicAttackType.Projectile &&
             (projectilePrefab == null || firePoint == null)))
            return;

        chargingMagicCard = card;

        totalChargeTime = Mathf.Max(0.01f, card.chargeTime * (1f + card.GetBonus().attackTime));
        chargeTimer = totalChargeTime;
        magicDebugElapsed = 0f;

        // 공격 방향 고정
        chargeDirection = lastMoveDir.normalized;

        // 달리기 중에는 기존 이동 관성 유지
        chargeVelocity = isSprinting ||
            currentMoveSpeed > walkSpeed
            ? rb.linearVelocity
            : Vector2.zero;

        moveInput = Vector2.zero;
        currentMoveSpeed = 0f;
        isSprinting = false;

        state = PlayerState.Charging;

        Debug.Log(
            $"{card.itemName} 시전 시작 - {totalChargeTime:F1}초"
        );
    }

    // 마법진 시전 진행
    private void UpdateMagicCharge()
    {
        if (chargingMagicCard == null)
        {
            CancelMagicCharge();
            return;
        }

        magicDebugElapsed += Time.deltaTime;
        chargeTimer -= Time.deltaTime;

        if (chargeTimer <= 0f)
        {
            ReleaseMagicSkill();
        }
    }

    // 마법진 시전 취소
    private void CancelMagicCharge()
    {
        chargingMagicCard = null;

        chargeTimer = 0f;
        totalChargeTime = 0f;
        chargeVelocity = Vector2.zero;

        currentMoveSpeed = 0f;
        moveInput = Vector2.zero;
        isSprinting = false;

        state = PlayerState.IdleMove;

        Debug.Log("마법진 시전 취소");
    }

    // 시전 완료 후 마법진 발동
    private void ReleaseMagicSkill()
    {
        EquipmentCard card = chargingMagicCard;
        float manaBefore = currentMana;

        if (card == null ||
            (card.magicAttackType == MagicAttackType.Projectile &&
             (projectilePrefab == null || firePoint == null)) ||
            !TrySpendMana(magicCircleManaCost * (1f + card.GetBonus().manaCost)))
        {
            CancelMagicCharge();
            return;
        }

        chargingMagicCard = null;
        chargeTimer = 0f;
        chargeVelocity = Vector2.zero;

        state = PlayerState.MagicSkill;
        stateTimer = 0.3f;

        magicTimer = card.magicCooldown;
        if (showMagicDebug)
        {
            var bonus = card.GetBonus();
            Debug.Log($"[마법진 - 발동]\n카드: {card.itemName} / {card.element} / Lv.{card.enhanceLevel} / {card.magicAttackType}\n" +
                $"시전 시간 증감률: {bonus.attackTime:P0} / 기본: {card.chargeTime:F4} / 목표: {totalChargeTime:F4} / 실제: {magicDebugElapsed:F4}초\n" +
                $"공격력 증감률: {bonus.attackDamage:P0} / 기본: {card.baseDamage:F4} / 최종: {card.GetMagicDamage():F4}\n" +
                $"넉백 증감률: {bonus.attackKnockback:P0} / 최종 강도: {BaseHitKnockback * (1f + bonus.attackKnockback):F4}\n" +
                $"MP 소모 증감률: {bonus.manaCost:P0} / 목표: {magicCircleManaCost * (1f + bonus.manaCost):F4} / 실제: {manaBefore - currentMana:F4}\n" +
                $"재사용 대기 설정: {magicTimer:F4}초");
        }

        if (card.magicAttackType == MagicAttackType.Projectile)
        {
            FireMagicProjectile(card);
        }
        else
        {
            ExecuteMagicArea(card);
        }

        Debug.Log(
            $"{card.itemName} 발동 - 피해량: {card.GetMagicDamage()}"
        );
    }

    // 직선 투사체형 마법진
    private void FireMagicProjectile(EquipmentCard card)
    {
        if (projectilePrefab == null || firePoint == null)
            return;

        GameObject proj = Instantiate(
            projectilePrefab,
            firePoint.position,
            Quaternion.identity
        );

        // 강화 단계에 따른 투사체 크기
        proj.transform.localScale *= card.GetProjectileSize();

        Color tint = Color.white;

        switch (card.element)
        {
            case ElementType.Fire:
                tint = new Color(1f, 0.3f, 0.2f);
                break;

            case ElementType.Water:
                tint = new Color(0.3f, 0.6f, 1f);
                break;

            case ElementType.Wind:
                tint = new Color(0.4f, 0.9f, 0.4f);
                break;

            case ElementType.Earth:
                tint = new Color(0.9f, 0.75f, 0.3f);
                break;
        }

        if (proj.TryGetComponent<SpriteRenderer>(out var sr))
        {
            sr.color = tint;
        }

        if (proj.TryGetComponent<Projectile>(out var pScript))
        {
            pScript.Init(
                gameObject,
                card.GetMagicDamage(),
                BaseHitKnockback * (1f + card.GetBonus().attackKnockback)
            );
        }

        if (proj.TryGetComponent<Rigidbody2D>(out var projRb))
        {
            projRb.linearVelocity =
                chargeDirection * card.projectileSpeed * (1f + card.GetBonus().projectileSpeed);
            if (showMagicDebug)
                Debug.Log($"[마법진 - 투사체]\n속도 증감률: {card.GetBonus().projectileSpeed:P0} / 목표: {card.projectileSpeed * (1f + card.GetBonus().projectileSpeed):F4} / Rigidbody 초기 속도: {projRb.linearVelocity.magnitude:F4}\n크기 배율: {card.GetProjectileSize():F4}");
        }

        Destroy(proj, 2f);
    }

    // 자신 중심 범위형 마법진
    private void ExecuteMagicArea(EquipmentCard card)
    {
        float radius = card.GetAreaRadius();
        if (showMagicDebug) Debug.Log($"[마법진 - 범위] 반경: {radius:F4}");
        float damage = card.GetMagicDamage();
        float force = BaseHitKnockback * (1f + card.GetBonus().attackKnockback);

        Collider2D[] hits = Physics2D.OverlapCircleAll(
            transform.position,
            radius,
            targetLayer
        );

        var damagedTargets =
            new System.Collections.Generic.HashSet<Component>();

        foreach (Collider2D hit in hits)
        {
            PlayerController other =
                hit.GetComponentInParent<PlayerController>();

            if (other != null)
            {
                if (other != this && damagedTargets.Add(other))
                {
                    other.TakeDamage(damage, isRanged: true);
                    other.ApplyKnockback((other.transform.position - transform.position).normalized, force, isRanged: true);
                }

                continue;
            }

            EnemyBotController bot =
                hit.GetComponentInParent<EnemyBotController>();

            if (bot != null)
            {
                if (damagedTargets.Add(bot))
                {
                    bot.TakeDamage(damage);
                    bot.ApplyKnockback((bot.transform.position - transform.position).normalized, force);
                }

                continue;
            }

            FieldDropObject dropObj =
                hit.GetComponentInParent<FieldDropObject>();

            if (dropObj != null &&
                damagedTargets.Add(dropObj))
            {
                dropObj.TakeDamage(damage);
            }
        }

        Debug.Log(
            $"범위형 마법진 발동 - 반경: {radius:F2}"
        );
    }


    // Space: 검사는 일반 가드, 마법사는 무적 회피.
    // 회피 상태(모션)가 끝날 때까지는 IdleMove로 돌아오지 못하므로 재발동이 불가능하다.
    private void StartDodge()
    {
        state = PlayerState.Dodge;
        stateTimer = Mathf.Max(0f, dodgeMotionTime);
        dodgeInvulnTimer = Mathf.Clamp(dodgeInvulnTime, 0f, stateTimer);
        dodgeCooldownTimer = stateTimer + Mathf.Max(0f, dodgeRestTime);
        guardActiveTimer = 0f;
        dodgeDir = -lastMoveDir;
        if (showDefenseDebug)
            Debug.Log($"[방어구 - 회피]\n장착 방어구: {armorType}\n회피 모션: {stateTimer:F4}초\n무적 시간: {dodgeInvulnTimer:F4}초\n재사용 대기: {dodgeCooldownTimer:F4}초");
    }

    private void StartGuard()
    {
        state = PlayerState.Guard;
        var bonus = UsesShield ? armorBonus : default;
        guardActiveTimer = Mathf.Max(0f, guardDuration * (1f + bonus.defenseTime));
        float recovery = Mathf.Max(0f, guardRecoveryTime * (1f + bonus.defenseRecovery));
        stateTimer = guardActiveTimer + recovery;
        dodgeCooldownTimer = stateTimer + guardCooldown;
        dodgeInvulnTimer = 0f;
        currentMoveSpeed = 0f;
        moveInput = Vector2.zero;
        isSprinting = false;
        if (showDefenseDebug)
            Debug.Log($"[방어구 - 가드]\n장착 방어구: {armorType}\n가드 활성 시간: {guardActiveTimer:F4}초\n가드 후 경직: {recovery:F4}초\n전체 가드 동작: {stateTimer:F4}초\n재사용 대기: {dodgeCooldownTimer:F4}초");
    }

    public void TakeDamage(float amount) => TakeDamage(amount, isRanged: false);

    public void TakeDamage(float amount, bool isRanged)
    {
        if (currentHp <= 0f) return;

        bool shieldGuard = isRanged && UsesShield && IsGuarding;
        if (IsInvulnerable)
        {
            Debug.Log("회피 성공!");
            OnDodgeSucceeded?.Invoke();
            return;
        }

        float damageReduction = shieldGuard ? armorBonus.damageReduction
            : IsGuarding ? Mathf.Max(guardDamageReduction, !isRanged && armorType == EquipmentType.Armor ? armorBonus.damageReduction : 0f)
            : (!isRanged && armorType == EquipmentType.Armor) ? armorBonus.damageReduction : 0f;
        float finalDamage = amount * (1f - damageReduction);
        float hpBeforeHit = currentHp;
        currentHp = Mathf.Clamp(currentHp - finalDamage, 0f, maxHp);

        if (!isRanged && armorType == EquipmentType.Armor && armorBonus.damageReduction > 0f)
            hitRecoveryTimer = KnockbackDuration * (1f + armorBonus.hitRecovery);

        if (showDefenseDebug)
            Debug.Log($"[방어구 - 피격]\n장착 방어구: {armorType}\n공격 유형: {(isRanged ? "원거리" : "근접")}\n가드 활성: {IsGuarding}\n방패 방어: {shieldGuard}\n받기 전 대미지: {amount:F4}\n피해 감소율: {damageReduction:P0}\n최종 피해량: {finalDamage:F4}\n실제 HP 감소량: {hpBeforeHit - currentHp:F4}\n피격 후 행동 제한 잔여 시간: {hitRecoveryTimer:F4}초");

        Debug.Log($"피격! 실제 피해량: {finalDamage}, 남은 HP: {currentHp}");

        if (currentHp <= 0f)
        {
            BattleManager.Instance?.OnCharacterKO(true);
        }
    }


    public void ApplyKnockback(Vector2 direction, float force) =>
        ApplyKnockback(direction, force, isRanged: false);

    public void ApplyKnockback(Vector2 direction, float force, bool isRanged)
    {
        bool shieldGuard = isRanged && UsesShield && IsGuarding;
        if (currentHp <= 0f || IsInvulnerable) return;

        float sway = shieldGuard || (!isRanged && armorType == EquipmentType.Armor)
            ? armorBonus.receivedKnockback
            : 0f;
        float speed = force * Mathf.Max(0f, 1f + sway);
        if (showDefenseDebug)
            Debug.Log($"[방어구 - 넉백]\n장착 방어구: {armorType}\n공격 유형: {(isRanged ? "원거리" : "근접")}\n기본 넉백 강도: {force:F4}\n피격 넉백 증감률: {sway:P0}\n최종 넉백 속도: {speed:F4}\n넉백 지속 시간: {(speed > 0f ? KnockbackDuration : 0f):F4}초");
        if (speed <= 0f) return;

        knockbackVelocity = direction.normalized * speed;
        knockbackTimer = KnockbackDuration;
    }

    public void ApplySlow(float multiplier, float duration)
    {
        if (IsInvulnerable) return;
        slowMultiplier = Mathf.Clamp(multiplier, 0.1f, 1f);
        slowTimer = duration;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Vector2 hitCenter = (Vector2)transform.position + lastMoveDir * 0.9f;
        Gizmos.DrawWireSphere(hitCenter, attackRange);
    }
}
