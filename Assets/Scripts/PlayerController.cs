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
        Charging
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

    [Header("스태미나")]
    [SerializeField] private float maxStamina = 100f;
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
    [SerializeField] private float attackCooldown = 0.35f;
    [SerializeField] private float attackRange = 1.2f;
    [SerializeField] private float attackDamage = 20f;
    [SerializeField] private LayerMask targetLayer;

    [SerializeField] private Transform firePoint;
    [SerializeField] private GameObject projectilePrefab;
    [SerializeField] private GameObject fireballPrefab;
    [SerializeField] private float projectileSpeed = 14f;
    [SerializeField] private float skillCooldown = 0.8f;     // 우클릭 원거리 공격 쿨타임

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
    // 장비 적용 전 기본 최대 체력
    private float baseMaxHp;

    // 현재 장착 장비의 능력치 보너스
    private EquipmentStatBonus equipmentBonus = new EquipmentStatBonus();

    // 일반 원거리 공격의 기존 기본 데미지
    private const float BaseRangedDamage = 25f;

    private const float KnockbackDuration = 0.2f;

    private Rigidbody2D rb;
    private PlayerState state = PlayerState.IdleMove;

    private float currentHp;
    private Vector2 moveInput;
    private Vector2 lastMoveDir = Vector2.down;
    private float stateTimer;
    private float attackTimer;
    private float skillTimer;
    private float magicTimer;
    private float swordsmanAttackDuration;
    private bool swordsmanReleasePending;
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

    public bool IsInvulnerable => state == PlayerState.Dodge && dodgeInvulnTimer > 0f;
    public bool IsIdleForVisual => rb != null && currentHp > 0f &&
        state == PlayerState.IdleMove && knockbackTimer <= 0f &&
        moveInput.sqrMagnitude < .01f && rb.linearVelocity.sqrMagnitude < .01f;

    public bool IsSprintingForVisual => isSprinting && state == PlayerState.IdleMove &&
        knockbackTimer <= 0f && currentHp > 0f;

    public bool IsWalkingForVisual => rb != null && currentHp > 0f &&
        state == PlayerState.IdleMove && !isSprinting && knockbackTimer <= 0f &&
        moveInput.sqrMagnitude >= .01f && rb.linearVelocity.sqrMagnitude >= .01f;

    public bool TryGetSwordsmanAttack(out bool throwing, out int frame)
    {
        throwing = state == PlayerState.Skill;
        frame = 0;
        if (swordsmanAttackDuration <= 0f || currentHp <= 0f ||
            (state != PlayerState.Attack && !throwing))
            return false;

        float progress = 1f - stateTimer / swordsmanAttackDuration;
        frame = Mathf.Clamp((int)(progress * 4f), 0, 3);
        return true;
    }

    public float HealthRatio => Mathf.Clamp01(currentHp / Mathf.Max(1f, maxHp));
    public float ManaRatio => Mathf.Clamp01(currentMana / maxMana);
    public float StaminaRatio => Mathf.Clamp01(currentStamina / Mathf.Max(1f, maxStamina));

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        startPosition = transform.position;
        ApplyCharacterData();

        baseMaxHp = maxHp;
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
        swordsmanAttackDuration = 0f;
        swordsmanReleasePending = false;
        attackTimer = 0f;
        skillTimer = 0f;
        magicTimer = 0f;
        dodgeCooldownTimer = 0f;
        dodgeInvulnTimer = 0f;

        knockbackTimer = 0f;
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
    // 장착 장비의 능력치 보너스 합산

    public void RefreshEquipmentBonuses()
    {
        EquipmentStatBonus total = new EquipmentStatBonus();

        EquipmentUpgradeManager manager = EquipmentUpgradeManager.Instance;

        if (manager != null)
        {
            AddEquipmentBonus(total, manager.GetEquipmentBonus(manager.weapon));
            AddEquipmentBonus(total, manager.GetEquipmentBonus(manager.armor));
            AddEquipmentBonus(total, manager.GetMagicCircleBonus(manager.magicCircle));
        }

        equipmentBonus = total;

        // 장비 변경 전 최대 체력 저장
        float previousMaxHp = maxHp;

        // 장비의 최대 체력 보너스 반영
        maxHp = baseMaxHp + equipmentBonus.maxHpBonus;

        // 최대 체력이 감소했다면 현재 체력도 새로운 최대 체력 이하로 보정
        if (maxHp < previousMaxHp)
        {
            currentHp = Mathf.Min(currentHp, maxHp);
        }
    }


    // 능력치 보너스 합산
    private void AddEquipmentBonus(EquipmentStatBonus total, EquipmentStatBonus bonus)
    {
        if (bonus == null) return;

        total.meleeDamage += bonus.meleeDamage;
        total.meleeCooldownReduction += bonus.meleeCooldownReduction;
        total.meleeKnockback += bonus.meleeKnockback;

        total.rangedDamage += bonus.rangedDamage;
        total.rangedCooldownReduction += bonus.rangedCooldownReduction;

        total.magicDamage += bonus.magicDamage;
        total.magicProjectileSpeed += bonus.magicProjectileSpeed;

        total.damageReduction += bonus.damageReduction;
        total.maxHpBonus += bonus.maxHpBonus;
        total.hpRegenPerSecond += bonus.hpRegenPerSecond;

        total.walkSpeedBonus += bonus.walkSpeedBonus;
        total.maxSprintSpeedBonus += bonus.maxSprintSpeedBonus;
    }

    private void Update()
    {
        RefreshEquipmentBonuses();

        // 펜던트의 체력 자동 회복
        if (currentHp > 0f && equipmentBonus.hpRegenPerSecond > 0f)
        {
            currentHp = Mathf.Min(
                maxHp,
                currentHp + equipmentBonus.hpRegenPerSecond * Time.deltaTime
            );
        }
        if (GameFlowManager.Instance != null && GameFlowManager.Instance.currentState != GameFlowManager.FlowState.Playing)
        {
            currentMoveSpeed = 0f;
            isSprinting = false;
            return;
        }

        if (state is PlayerState.IdleMove or PlayerState.Dodge)
        {
            currentMana = Mathf.Min(maxMana, currentMana + staminaRegenRate * Time.deltaTime);
        }

        if (attackTimer > 0f) attackTimer -= Time.deltaTime;
        if (skillTimer > 0f) skillTimer -= Time.deltaTime;
        if (magicTimer > 0f) magicTimer -= Time.deltaTime;
        if (dodgeCooldownTimer > 0f) dodgeCooldownTimer -= Time.deltaTime;
        if (dodgeInvulnTimer > 0f) dodgeInvulnTimer -= Time.deltaTime;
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
            if (swordsmanReleasePending && stateTimer <= swordsmanAttackDuration * 0.5f)
            {
                swordsmanReleasePending = false;
                if (currentHp > 0f && knockbackTimer <= 0f)
                {
                    if (state == PlayerState.Attack)
                    {
                        var weapon = EquipmentCardManager.Instance?.EquippedCards[(int)EquipmentSlotType.Weapon];
                        Vector2 origin = (Vector2)transform.position + Vector2.up * 0.08f;
                        SwordSweepTrail.Show(origin, lastMoveDir, weapon?.element ?? ElementType.None,
                            GetComponentInChildren<SpriteRenderer>());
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
                swordsmanAttackDuration = 0f;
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
                // 달리기 중 스태미나 소모 및 속도 가속
                currentStamina = Mathf.Max(0f, currentStamina - staminaDrainRate * Time.deltaTime);

                float currentWalkSpeed = walkSpeed + equipmentBonus.walkSpeedBonus;
                float currentMaxSprintSpeed = maxSprintSpeed + equipmentBonus.maxSprintSpeedBonus;

                if (currentMoveSpeed < currentWalkSpeed)
                {
                    currentMoveSpeed = currentWalkSpeed;
                }

                currentMoveSpeed = Mathf.MoveTowards(
                    currentMoveSpeed,
                    currentMaxSprintSpeed,
                    sprintAcceleration * Time.deltaTime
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
                currentStamina = Mathf.Min(maxStamina, currentStamina + staminaRegenRate * Time.deltaTime);

                // 걷기 상태 감속 또는 정지 감속
                float currentWalkSpeed = walkSpeed + equipmentBonus.walkSpeedBonus;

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
                StartDodge();
            }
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
                swordsmanAttackDuration = 0f;
            }
        }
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
        if (!TrySpendMana(attackManaCost)) return;

        state = PlayerState.Attack;
        attackTimer = Mathf.Max(0.05f, attackCooldown - equipmentBonus.meleeCooldownReduction);
        if (IsSwordsman)
        {
            stateTimer = swordsmanAttackDuration = 0.32f;
            swordsmanReleasePending = true;
        }
        else
        {
            stateTimer = 0.18f;
            ResolveMeleeAttack();
        }
    }

    private void ResolveMeleeAttack()
    {
        // 기본 공격력 + 장비의 근접 공격력 보너스
        float finalDamage = attackDamage + equipmentBonus.meleeDamage;

        Vector2 hitCenter = (Vector2)transform.position + lastMoveDir * 0.9f;
        Collider2D[] hits = Physics2D.OverlapCircleAll(hitCenter, attackRange, targetLayer);

        foreach (var hit in hits)
        {
            if (hit.TryGetComponent<PlayerController>(out var other) && other != this)
            {
                other.TakeDamage(finalDamage);
            }
            else if (hit.TryGetComponent<EnemyBotController>(out var bot))
            {
                bot.TakeDamage(finalDamage);

                // 도끼의 넉백 보너스 적용
                if (equipmentBonus.meleeKnockback > 0f)
                {
                    Vector2 knockbackDirection =
                        ((Vector2)bot.transform.position - (Vector2)transform.position).normalized;

                    bot.ApplyKnockback(
                        knockbackDirection,
                        5f + equipmentBonus.meleeKnockback
                    );
                }
            }
            else if (hit.TryGetComponent<FieldDropObject>(out var dropObj))
            {
                dropObj.TakeDamage(finalDamage);
            }
        }

        Debug.Log($"기본 공격 발동 - 최종 피해량: {finalDamage}");
    }

    // 우클릭: 원거리 공격

    private void StartSkill()
    {
        GameObject selectedPrefab = IsSwordsman ? projectilePrefab : fireballPrefab;
        if (selectedPrefab == null || firePoint == null || !TrySpendMana(attackManaCost))
            return;

        state = PlayerState.Skill;

        // 활의 발사 속도 보너스 적용
        skillTimer = Mathf.Max(
            0.05f,
            skillCooldown - equipmentBonus.rangedCooldownReduction
        );

        if (IsSwordsman)
        {
            stateTimer = swordsmanAttackDuration = 0.34f;
            swordsmanReleasePending = true;
        }
        else
        {
            stateTimer = 0.25f;
            ReleaseRangedAttack(null);
        }
    }

    private void ReleaseRangedAttack(Sprite dagger)
    {
        bool isSwordsman = IsSwordsman;
        GameObject selectedPrefab = isSwordsman ? projectilePrefab : fireballPrefab;
        if (firePoint == null || selectedPrefab == null) return;

        // 기본 원거리 공격력 + 활 보너스
        float finalRangedDamage = BaseRangedDamage + equipmentBonus.rangedDamage;

        Vector2 direction = lastMoveDir.normalized;
        Quaternion rotation = isSwordsman ? Quaternion.identity :
            Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
        GameObject proj = Instantiate(selectedPrefab, firePoint.position, rotation);

        if (proj.TryGetComponent<Projectile>(out var pScript))
        {
            pScript.Init(gameObject, finalRangedDamage);
            if (isSwordsman && dagger != null)
                pScript.UseSpinningDagger(dagger);
        }

        if (proj.TryGetComponent<Rigidbody2D>(out var projRb))
            projRb.linearVelocity = direction * projectileSpeed;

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

        if (currentMana < magicCircleManaCost ||
            (card.magicAttackType == MagicAttackType.Projectile &&
             (projectilePrefab == null || firePoint == null)))
            return;

        chargingMagicCard = card;

        totalChargeTime = Mathf.Max(0.01f, card.chargeTime);
        chargeTimer = totalChargeTime;

        // 공격 방향 고정
        chargeDirection = lastMoveDir.normalized;

        // 달리기 중에는 기존 이동 관성 유지
        chargeVelocity = isSprinting ||
            currentMoveSpeed > walkSpeed + equipmentBonus.walkSpeedBonus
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

        if (card == null ||
            (card.magicAttackType == MagicAttackType.Projectile &&
             (projectilePrefab == null || firePoint == null)) ||
            !TrySpendMana(magicCircleManaCost))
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
                card.GetMagicDamage()
            );
        }

        if (proj.TryGetComponent<Rigidbody2D>(out var projRb))
        {
            projRb.linearVelocity =
                chargeDirection * card.projectileSpeed;
        }

        Destroy(proj, 2f);
    }

    // 자신 중심 범위형 마법진
    private void ExecuteMagicArea(EquipmentCard card)
    {
        float radius = card.GetAreaRadius();
        float damage = card.GetMagicDamage();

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
                    other.TakeDamage(damage);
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


    // Space: 타이밍 회피. 입력하는 순간 후퇴 + 짧은 무적이 시작된다.
    // 회피 상태(모션)가 끝날 때까지는 IdleMove로 돌아오지 못하므로 재발동이 불가능하다.
    private void StartDodge()
    {
        state = PlayerState.Dodge;
        stateTimer = dodgeMotionTime;
        dodgeInvulnTimer = Mathf.Min(dodgeInvulnTime, dodgeMotionTime);
        dodgeCooldownTimer = dodgeRestTime;
        dodgeDir = -lastMoveDir;
        Debug.Log("회피 발동");
    }


    public void TakeDamage(float amount)
    {
        if (currentHp <= 0f) return;

        if (IsInvulnerable)
        {
            Debug.Log("회피 성공!");
            OnDodgeSucceeded?.Invoke();
            return;
        }

        // 갑옷과 방패의 피해 감소 적용
        float damageReduction = Mathf.Clamp(
            equipmentBonus.damageReduction,
            0f,
            0.9f
        );

        float finalDamage = amount * (1f - damageReduction);

        currentHp = Mathf.Max(0f, currentHp - finalDamage);

        Debug.Log($"피격! 실제 피해량: {finalDamage}, 남은 HP: {currentHp}");

        if (currentHp <= 0f)
        {
            BattleManager.Instance?.OnCharacterKO(true);
        }
    }


    public void ApplyKnockback(Vector2 direction, float force)
    {
        if (IsInvulnerable) return;
        knockbackVelocity = direction.normalized * force;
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
