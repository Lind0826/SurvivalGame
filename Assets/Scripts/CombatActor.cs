using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public abstract class CombatActor : MonoBehaviour, IStatusReceivable, IResettable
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
    internal GameObject MagicProjectilePrefab => projectilePrefab;
    [SerializeField] private GameObject fireballPrefab;
    [SerializeField] private float projectileSpeed = 14f;

    [SerializeField, Min(0.1f)]
    private float fireballSpeed = 6f;

    // 캐릭터별 기본 투사체 속도
    private float BaseProjectileSpeed =>
        IsSwordsman || IsBot ? projectileSpeed : fireballSpeed;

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
    [SerializeField] protected KeyCode magicSkillKey = KeyCode.Q;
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
    private float hitDuration;
    public bool IsStaggered => hitRecoveryTimer > 0f;
    public float HitProgress => IsStaggered ? 1f - hitRecoveryTimer / hitDuration : 1f;
    private const float ReleaseDuration = .3f;
    public bool IsReleasingMagic => state == PlayerState.MagicSkill;
    public float ReleaseProgress => IsReleasingMagic ? Mathf.Clamp01(1f - stateTimer / ReleaseDuration) : 0f;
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

    public virtual bool IsSwordsman =>
        GameFlowManager.Instance != null &&
        GameFlowManager.Instance.selectedCharacter == GameFlowManager.SwordsmanName;
    // 마법진 시전 관련 변수
    private EquipmentCard chargingMagicCard;
    private float chargeTimer;
    private float totalChargeTime;
    private Vector2 chargeDirection;
    [SerializeField, Range(0f, .4f)] private float slideInputWindow = .15f;
    [SerializeField, Range(0f, 1f)] private float slideRetention = .65f;
    private Vector2 movementMomentum, castVelocity;
    private bool coasting;
    protected bool CanCoast => (coasting || isSprinting || currentMoveSpeed > walkSpeed) &&
        currentMoveSpeed > .01f && movementMomentum.sqrMagnitude > .0001f;
    private float lastMovementTime = float.NegativeInfinity;
    private float castDeceleration;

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
    internal bool HasRecoverableResource => 
        (baseHpRegenRate > 0f && currentHp < maxHp) ||
        (staminaRegenRate > 0f && (currentMana < maxMana || (!isSprinting && currentStamina < maxStamina)));

    public bool IsIdleForVisual => !IsStaggered && rb != null && currentHp > 0f &&
        state == PlayerState.IdleMove && knockbackTimer <= 0f &&
        moveInput.sqrMagnitude < .01f && rb.linearVelocity.sqrMagnitude < .01f;

    internal Vector2 SprintDirection => lastMoveDir;
    internal Vector2 TravelDirection => moveInput.sqrMagnitude > .01f ? moveInput : lastMoveDir;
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

    public bool IsBot => this is EnemyBotController;
    public virtual EquipmentCard Card(EquipmentSlotType slot) =>
        EquipmentCardManager.Instance?.EquippedCards[(int)slot];

    protected struct Command
    {
        public Vector2 move, aim;
        public bool sprint, defend, magic, ranged, melee;
    }

    protected abstract Command ReadCommand();
    protected bool InAttack => state is PlayerState.Attack or PlayerState.Skill;
    protected bool CanPunch => attackTimer <= 0 && currentMana >= attackManaCost * (1 + MeleeBonus.manaCost);
    protected bool CanShoot => skillTimer <= 0 && currentMana >= attackManaCost * (1 + RangedBonus.manaCost);
    protected bool CanCast(EquipmentCard circle) => magicTimer <= 0 &&
        currentMana >= magicCircleManaCost * (1 + circle.GetBonus().manaCost);
    protected float ShotReach => BaseProjectileSpeed * (1 + RangedBonus.projectileSpeed) * 2f;
    protected float CloseReach => attackRange + .65f;
    public int AttackSequence { get; private set; }
    // Estimate the remaining wind-up and travel time using the actual attack tuning.
    internal bool TryImpactTime(Vector2 offset, out float seconds)
    {
        float distance = offset.magnitude;
        seconds = 0;
        if (state == PlayerState.Charging && chargingMagicCard != null)
        {
            seconds = chargeTimer;
            if (chargingMagicCard.magicAttackType == MagicAttackType.Area)
                return distance <= chargingMagicCard.GetAreaRadius() + .5f;
            float speed = chargingMagicCard.projectileSpeed * (1 + chargingMagicCard.GetBonus().projectileSpeed);
            seconds += Mathf.Max(0, distance - 1.3f) / Mathf.Max(.01f, speed);
            return Vector2.Dot(chargeDirection, offset.normalized) > .8f;
        }
        if (!InAttack || !attackReleasePending) return false;
        seconds = Mathf.Max(0, stateTimer - attackMotionDuration * .5f);
        if (state == PlayerState.Attack) return distance <= CloseReach + .8f;
        seconds += Mathf.Max(0, distance - 1.3f) / Mathf.Max(.01f, ShotReach * .5f);
        return Vector2.Dot(lastMoveDir, offset.normalized) > .8f;
    }
    protected virtual void AimAtRelease() { }

    protected void Face(Vector2 direction)
    {
        if (direction.sqrMagnitude < .0001f) return;
        lastMoveDir = direction.normalized;
        if (firePoint != null) firePoint.localPosition = lastMoveDir * .8f;
    }

    // Copy tuning only. Runtime resources, facing and cooldowns belong to each actor.
    protected void CopyTuning(CombatActor source, float? health = null, float damage = 1f,
        float interval = 1f, float sprint = 1f)
    {
        walkSpeed = source.walkSpeed;
        maxSprintSpeed = source.maxSprintSpeed * sprint;
        sprintAcceleration = source.sprintAcceleration;
        speedDeceleration = source.speedDeceleration;
        slideInputWindow = source.slideInputWindow;
        slideRetention = source.slideRetention;
        dodgeBackSpeed = source.dodgeBackSpeed;
        dodgeMotionTime = source.dodgeMotionTime;
        dodgeInvulnTime = source.dodgeInvulnTime;
        dodgeRestTime = source.dodgeRestTime;
        guardDuration = source.guardDuration;
        guardRecoveryTime = source.guardRecoveryTime;
        guardDamageReduction = source.guardDamageReduction;
        guardCooldown = source.guardCooldown;
        maxStamina = source.maxStamina;
        staminaDrainRate = source.staminaDrainRate;
        staminaRegenRate = source.staminaRegenRate;
        minStaminaToSprint = source.minStaminaToSprint;
        maxMana = source.maxMana;
        attackManaCost = source.attackManaCost;
        magicCircleManaCost = source.magicCircleManaCost;
        attackRange = source.attackRange;
        targetLayer = source.targetLayer;
        projectilePrefab = source.projectilePrefab;
        fireballPrefab = source.fireballPrefab;
        projectileSpeed = source.projectileSpeed;
        swordsmanMeleeDamage = source.swordsmanMeleeDamage * damage;
        swordsmanMeleeInterval = source.swordsmanMeleeInterval * interval;
        swordsmanRangedDamage = source.swordsmanRangedDamage * damage;
        swordsmanRangedInterval = source.swordsmanRangedInterval * interval;
        mageMeleeDamage = source.mageMeleeDamage * damage;
        mageMeleeInterval = source.mageMeleeInterval * interval;
        mageRangedDamage = source.mageRangedDamage * damage;
        mageRangedInterval = source.mageRangedInterval * interval;
        magicSkillKey = source.magicSkillKey;
        equippedElement = source.equippedElement;
        magicSkillCooldown = source.magicSkillCooldown;
        magicDamage = source.magicDamage;
        magicProjectileSpeed = source.magicProjectileSpeed;
        fireKnockbackForce = source.fireKnockbackForce;
        waterSlowMultiplier = source.waterSlowMultiplier;
        waterSlowDuration = source.waterSlowDuration;
        characterData = source.characterData;
        maxHp = health ?? source.maxHp;
        baseHpRegenRate = source.baseHpRegenRate;
        RefreshEquipmentBonuses();
    }

    protected void Awake()
    {
        if (IsBot && firePoint == null)
        {
            firePoint = new GameObject("FirePoint").transform;
            firePoint.SetParent(transform, false);
        }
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
        gameObject.AddComponent<PendantRecoveryEffect>();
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
        lastMovementTime = float.NegativeInfinity;
        castVelocity = movementMomentum = Vector2.zero;
        coasting = false;
        totalChargeTime = 0f;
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
        if (IsBot)
        {
            var localWeapon = Card(EquipmentSlotType.Weapon);
            var localArmor = Card(EquipmentSlotType.Armor);
            weaponType = localWeapon?.equipmentType ?? EquipmentType.None;
            armorType = localArmor?.equipmentType ?? EquipmentType.None;
            weaponBonus = localWeapon?.GetBonus() ?? default;
            armorBonus = localArmor?.GetBonus() ?? default;
            return;
        }
        var weapon = manager != null ? manager.weapon : null;
        var armor = manager != null ? manager.armor : null;
        weaponType = weapon?.equipmentType ?? EquipmentType.None;
        armorType = armor?.equipmentType ?? EquipmentType.None;
        weaponBonus = Card(EquipmentSlotType.Weapon)?.GetBonus() ?? default;
        armorBonus = Card(EquipmentSlotType.Armor)?.GetBonus() ?? default;
    }

    protected void Update()
    {
        if (GameFlowManager.Instance != null && GameFlowManager.Instance.currentState != GameFlowManager.FlowState.Playing)
        {
            currentMoveSpeed = 0f;
            isSprinting = false;
            return;
        }

        if (currentHp > 0f && baseHpRegenRate > 0f)
            currentHp = Mathf.Min(maxHp, currentHp + baseHpRegenRate * (1f + armorBonus.hpRegen) * Time.deltaTime);

        if (hitRecoveryTimer > 0f) hitRecoveryTimer -= Time.deltaTime;

        if (state is PlayerState.IdleMove or PlayerState.Dodge)
        {
            currentMana = Mathf.Min(maxMana, currentMana + staminaRegenRate * (1f + armorBonus.mpRegen) * Time.deltaTime);
        }

        if (attackTimer > 0f) attackTimer -= Time.deltaTime;
        if (skillTimer > 0f) skillTimer -= Time.deltaTime;
        if (magicTimer > 0f) magicTimer -= Time.deltaTime;
        if (dodgeCooldownTimer > 0f) dodgeCooldownTimer -= Time.deltaTime;
        if (dodgeInvulnTimer > 0f) dodgeInvulnTimer -= Time.deltaTime;
        if (guardActiveTimer > 0f) guardActiveTimer = Mathf.Max(0f, guardActiveTimer - Time.deltaTime);
        if (slowTimer > 0f) slowTimer -= Time.deltaTime;

        // Freeze wind-up and movement commands, but let cooldowns and knockback run.
        if (IsStaggered) return;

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
                    AimAtRelease();
                    if (state == PlayerState.Attack)
                    {
                        if (IsSwordsman)
                        {
                            var weapon = Card(EquipmentSlotType.Weapon);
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
            Command command = ReadCommand();
            moveInput = command.move.normalized;
            bool hasMoveInput = moveInput.sqrMagnitude > .01f;
            bool wantsSprint = hasMoveInput && command.sprint;
            Face(command.aim);
            // Steering changes facing only until the previous sprint runs out.
            coasting = !IsBot && !wantsSprint && CanCoast;
            if (coasting)
            {
                moveInput = Vector2.zero;
                hasMoveInput = false;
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
                // 달리기 중 스태미나 소모 및 속도 가속
                currentStamina = Mathf.Max(0f, currentStamina - staminaDrainRate * (1f + armorBonus.bpCost) * Time.deltaTime);

                float currentWalkSpeed = walkSpeed;
                float currentMaxSprintSpeed = maxSprintSpeed * (1f + armorBonus.maxSpeed);

                if (currentMoveSpeed < currentWalkSpeed)
                {
                    currentMoveSpeed = currentWalkSpeed;
                }

                currentMoveSpeed = Mathf.MoveTowards(
                    currentMoveSpeed,
                    currentMaxSprintSpeed,
                    sprintAcceleration * (1f + armorBonus.acceleration) * Time.deltaTime
                );

                if (currentStamina <= 0f)
                {
                    isStaminaExhausted = true;
                    isSprinting = false;
                }
            }
            else
            {
                // 걷거나 정지한 동안, 소진 여부와 관계없이 회복
                currentStamina = Mathf.Min(maxStamina, currentStamina + staminaRegenRate * (1f + armorBonus.bpRegen) * Time.deltaTime);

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

            if (command.defend && dodgeCooldownTimer <= 0f)
            {
                if (IsSwordsman) StartGuard();
                else StartDodge();
            }
            else if (command.magic && magicTimer <= 0f)
            {
                StartMagicSkill();
            }
            else if (command.ranged && skillTimer <= 0f)
            {
                StartSkill();
            }
            else if (command.melee && attackTimer <= 0f)
            {
                StartAttack();
            }
        }
        else
        {
            currentMoveSpeed = 0f;
            // Charging returns before input polling, including the frame that fires the projectile.
            if (IsReleasingMagic && !IsBot && magicTimer <= 0f && Input.GetKeyDown(magicSkillKey))
            {
                StartMagicSkill();
                if (IsCharging) return;
            }
            isSprinting = false;
            stateTimer -= Time.deltaTime;
            if (stateTimer <= 0f)
            {
                state = PlayerState.IdleMove;
                attackMotionDuration = 0f;
            }
        }
    }

    protected void FixedUpdate()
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

        if (IsStaggered)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        // The wind-up accepts no steering. Decay the velocity captured before the cast.
        if (state == PlayerState.Charging)
        {
            rb.linearVelocity = castVelocity * SlowMul;
            castVelocity = Vector2.MoveTowards(castVelocity, Vector2.zero,
                castDeceleration * Time.fixedDeltaTime);
            return;
        }

        // 기존 일반 이동
        if (state is PlayerState.IdleMove or PlayerState.Attack or PlayerState.Skill)
        {
            Vector2 velDir = moveInput.sqrMagnitude > 0.01f
                ? moveInput
                : (currentMoveSpeed > 0.01f
                    ? movementMomentum.normalized
                    : Vector2.zero);

            rb.linearVelocity =
                velDir * currentMoveSpeed * SlowMul;
            if (moveInput.sqrMagnitude > .01f || coasting)
            {
                movementMomentum = velDir * currentMoveSpeed;
                lastMovementTime = Time.time;
            }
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

        AttackSequence++;
        state = PlayerState.Attack;
        attackTimer = Mathf.Max(0.05f, BaseMeleeInterval * (1f + MeleeBonus.attackTime));
        stateTimer = attackMotionDuration = attackTimer * 0.9f;
        attackReleasePending = true;
    }

    private void ResolveMeleeAttack()
    {
        // 기본 공격력 + 장비의 근접 공격력 보너스
        float finalDamage = BaseMeleeDamage * (1f + MeleeBonus.attackDamage);
        var weapon = Card(EquipmentSlotType.Weapon);
        void Impact(Vector2 contact) => CircleCastFx.WeaponHit(contact,
            weapon?.element ?? ElementType.None, weapon?.enhanceLevel ?? 0);

        Vector2 hitCenter = (Vector2)transform.position + lastMoveDir * 0.9f;
        Collider2D[] hits = Physics2D.OverlapCircleAll(hitCenter, attackRange, targetLayer);

        foreach (var hit in hits)
        {
            Vector2 contact = hit.ClosestPoint(transform.position);
            if (hit.TryGetComponent<CombatActor>(out var other) && other != this && !(IsBot && other.IsBot))
            {
                if (!other.IsInvulnerable && other.HealthRatio > 0f) Impact(contact);
                other.TakeDamage(finalDamage, false, MeleeBonus.criticalDamage);
                ApplyWeaponKnockback(other, hit.transform.position, MeleeBonus.attackKnockback);
            }

            else if (hit.TryGetComponent<FieldDropObject>(out var dropObj))
            {
                if (dropObj.HealthRatio > 0f) Impact(contact);
                dropObj.TakeDamage(finalDamage, MeleeBonus.criticalDamage);
                if (weapon?.option.kind == GearOption.Kind.Push && hit.TryGetComponent<FieldEnemyAI>(out var ai))
                    ApplyWeaponKnockback(ai, hit.transform.position, MeleeBonus.attackKnockback);
            }
        }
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

        AttackSequence++;
        state = PlayerState.Skill;

        // 원거리 무기의 공격 시간 보너스 적용
        skillTimer = Mathf.Max(0.05f, BaseRangedInterval * (1f + RangedBonus.attackTime));
        stateTimer = attackMotionDuration = skillTimer * 0.9f;
        attackReleasePending = true;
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
            pScript.SetWeaponImpact(Card(EquipmentSlotType.Weapon));
            if (isSwordsman && dagger != null)
                pScript.UseSpinningDagger(dagger);
            else if (!isSwordsman)
            {
                var caster = GetComponentInChildren<Lind.CapeHero.CapeHeroFacing>();
                pScript.UseCasterFireball(caster != null ? caster.ThrowReleasePoint(direction) : firePoint.position);
            }
        }

        if (proj.TryGetComponent<Rigidbody2D>(out var projRb))
            projRb.linearVelocity = direction * BaseProjectileSpeed * (1f + RangedBonus.projectileSpeed);
    }

    // Q: 마법진 스킬. 장착한 마법진 속성에 따라 효과가 달라진다.

    // 마법진 시전 시작
    private void StartMagicSkill()
    {
        EquipmentCard card = Card(EquipmentSlotType.MagicCircle);

        if (card == null)
        {
            return;
        }

        if (currentMana < magicCircleManaCost * (1f + card.GetBonus().manaCost) ||
            (card.magicAttackType == MagicAttackType.Projectile &&
             (projectilePrefab == null || firePoint == null)))
            return;

        chargingMagicCard = card;

        totalChargeTime = Mathf.Max(0.01f, card.chargeTime * (1f + card.GetBonus().attackTime));
        chargeTimer = totalChargeTime;

        // 공격 방향 고정
        chargeDirection = lastMoveDir.normalized;
        // Read the previous movement step, regardless of whether Shift is still down.
        bool slide = knockbackTimer <= 0f && Time.time - lastMovementTime <= slideInputWindow;
        castVelocity = slide ? movementMomentum * slideRetention : Vector2.zero;
        coasting = false;
        // Keep even a walking slide visible for half a second at low speeds.
        castDeceleration = Mathf.Min(Mathf.Max(.01f, speedDeceleration), castVelocity.magnitude / .5f);
        lastMovementTime = float.NegativeInfinity;
        moveInput = Vector2.zero;

        currentMoveSpeed = 0f;
        isSprinting = false;

        AttackSequence++;
        state = PlayerState.Charging;
        CircleCastFx.Charge(this, card.element);
    }

    // 마법진 시전 진행
    private void UpdateMagicCharge()
    {
        if (chargingMagicCard == null)
        {
            CancelMagicCharge();
            return;
        }

        chargeTimer -= Time.deltaTime;

        if (chargeTimer <= 0f)
        {
            ReleaseMagicSkill();
        }
    }

    // 마법진 시전 취소
    private void CancelMagicCharge()
    {
        castVelocity = Vector2.zero;
        chargingMagicCard = null;

        chargeTimer = 0f;
        totalChargeTime = 0f;

        currentMoveSpeed = 0f;
        moveInput = Vector2.zero;
        isSprinting = false;

        state = PlayerState.IdleMove;
    }

    // 시전 완료 후 마법진 발동
    private void ReleaseMagicSkill()
    {
        EquipmentCard card = chargingMagicCard;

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
        moveInput = Vector2.zero;

        state = PlayerState.MagicSkill;
        castVelocity = Vector2.zero;
        stateTimer = ReleaseDuration;

        magicTimer = card.magicCooldown;

        if (card.magicAttackType == MagicAttackType.Projectile)
        {
            FireMagicProjectile(card);
        }
        else
        {
            CircleCastFx.Wave(transform.position, card.GetAreaRadius(), card.element, magicCircle: true);
            ExecuteMagicArea(card);
        }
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

        GameFlowManager.Instance?.KeepFieldProjectileInside(proj);
        CircleCastFx.Launch(proj, proj.transform.position, chargeDirection, card.element);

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
        }
    }

    // 자신 중심 범위형 마법진
    private void ExecuteMagicArea(EquipmentCard card)
    {
        float radius = card.GetAreaRadius();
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
            CombatActor other =
                hit.GetComponentInParent<CombatActor>();

            if (other != null)
            {
                if (other != this && !(IsBot && other.IsBot) && damagedTargets.Add(other))
                {
                    other.TakeDamage(damage, isRanged: true);
                    other.ApplyKnockback((other.transform.position - transform.position).normalized, force, isRanged: true);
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
    }

    public void TakeDamage(float amount) => TakeDamage(amount, isRanged: false);

    public void TakeDamage(float amount, bool isRanged, float extraCritical = 0f)
    {
        if (currentHp <= 0f) return;

        bool shieldGuard = isRanged && UsesShield && IsGuarding;
        if (IsInvulnerable)
        {
            OnDodgeSucceeded?.Invoke();
            return;
        }

        float damageReduction = shieldGuard ? armorBonus.damageReduction
            : IsGuarding ? Mathf.Max(guardDamageReduction, !isRanged && armorType == EquipmentType.Armor ? armorBonus.damageReduction : 0f)
            : (!isRanged && armorType == EquipmentType.Armor) ? armorBonus.damageReduction : 0f;
        if (amount > 0f && UsesShield && IsGuarding && damageReduction > 0f)
            ShieldGuardFx.Play(this, Card(EquipmentSlotType.Armor), lastMoveDir);
        bool critical = amount > 0f && damageReduction < 1f && CriticalHit.Roll();
        float finalDamage = amount * Mathf.Max(0f, 1f - damageReduction) *
            (critical ? CriticalHit.DamageMultiplier + extraCritical : 1f);
        float hpBeforeHit = currentHp;
        currentHp = Mathf.Clamp(currentHp - finalDamage, 0f, maxHp);
        if (hpBeforeHit > currentHp)
            GetComponent<PlayerResourceBars>()?.ShowDamage(hpBeforeHit - currentHp, hpBeforeHit / maxHp, critical);

        if (hpBeforeHit > currentHp) ArmorHitGlow.Play(this, Card(EquipmentSlotType.Armor));
        if (hpBeforeHit > currentHp && IsCharging) CancelMagicCharge();
        if (finalDamage > 0f && currentHp > 0f && !IsGuarding)
        {
            lastMovementTime = float.NegativeInfinity;
            coasting = false;
            float modifier = !isRanged && armorType == EquipmentType.Armor ? armorBonus.hitRecovery : 0f;
            float duration = Mathf.Max(.05f, KnockbackDuration * (1f + modifier));
            if (critical) duration *= CriticalHit.StaggerMultiplier;
            hitDuration = hitRecoveryTimer = Mathf.Max(hitRecoveryTimer, duration);
            moveInput = Vector2.zero;
            currentMoveSpeed = 0f;
            isSprinting = false;
            // A strike interrupted before contact must not fire after recovery.
            if (InAttack)
            {
                attackReleasePending = false;
                state = PlayerState.IdleMove;
                attackMotionDuration = stateTimer = 0f;
            }
        }

        if (currentHp <= 0f)
        {
            if (IsBot) gameObject.SetActive(false);
            BattleManager.Instance?.OnCharacterKO(!IsBot);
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

    protected void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Vector2 hitCenter = (Vector2)transform.position + lastMoveDir * 0.9f;
        Gizmos.DrawWireSphere(hitCenter, attackRange);
    }
}
