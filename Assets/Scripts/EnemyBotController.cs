using UnityEngine;

public sealed class EnemyBotController : CombatActor
{
    public enum BotType { Swordsman, FireCaster }
    public enum Difficulty { Easy, Normal, Hard }
    private enum Tactic { Close, Shoot, Circle, Flank }

    [SerializeField] private BotType botType;
    [Header("AI 원거리 공격 개시 거리")]
    [SerializeField, Min(0.1f)]
    private float rangedAttackDistance = 10f;

    [SerializeField, Min(0.1f)]
    private float magicAttackDistance = 10f;
    public BotType CharacterType => botType;
    public override bool IsSwordsman => botType == BotType.Swordsman;
    private readonly EquipmentCard[] cards = new EquipmentCard[3];
    public override EquipmentCard Card(EquipmentSlotType slot) => cards[(int)slot];

    private PlayerController target;
    private Difficulty difficulty;
    private Tactic tactic;
    private float nextDecision, reactAt, side;
    private bool reacting, running;
    private int lastThreat;
    private int observedAttack;
    private float readyAt, attackError, preferredDistance;
    private AttackSpacing spacing;
    private Settings settings;

    // One per match. Only starts are spaced; movement and defenses remain independent.
    public sealed class AttackSpacing
    {
        private float next;
        public bool TryStart(float gap)
        {
            if (Time.time < next) return false;
            next = Time.time + gap;
            return true;
        }
    }

    private struct Settings
    {
        public float hp, damage, interval, sprint, guard, dodge, error;
        public float castWeight, runChance, hesitate, gap;
        public Vector2 reaction, recovery;

        public static Settings For(Difficulty level) => level switch
        {
            Difficulty.Easy => new Settings {
                hp=70, damage=.6f, interval=2, sprint=.75f, guard=.15f, dodge=.1f, error=20,
                reaction=new Vector2(.6f,1f), recovery=new Vector2(.5f,1f),
                castWeight=.75f, runChance=.25f, hesitate=.3f, gap=.85f },
            Difficulty.Hard => new Settings {
                hp=100, damage=1, interval=1, sprint=1, guard=.7f, dodge=.6f, error=3,
                reaction=new Vector2(.15f,.25f), recovery=Vector2.zero,
                castWeight=4, runChance=.78f, hesitate=0, gap=.12f },
            _ => new Settings {
                hp=100, damage=.85f, interval=1.4f, sprint=.9f, guard=.4f, dodge=.3f, error=10,
                reaction=new Vector2(.3f,.5f), recovery=new Vector2(.2f,.4f),
                castWeight=2, runChance=.55f, hesitate=.1f, gap=.42f }
        };
    }

    private static float Sample(Vector2 range) => Random.Range(range.x,range.y);

    public void Initialize(PlayerController player, Difficulty level, int index, AttackSpacing shared)
    {
        target = player;
        difficulty = level;
        settings = Settings.For(level);
        spacing = shared;
        lastThreat = player.AttackSequence;
        ElementType element = (ElementType)Random.Range((int)ElementType.Fire, (int)ElementType.Earth + 1);
        Equip(EquipmentSlotType.Weapon, (EquipmentType)Random.Range((int)EquipmentType.Sword, (int)EquipmentType.Bow + 1), element);
        Equip(EquipmentSlotType.Armor, (EquipmentType)Random.Range((int)EquipmentType.Armor, (int)EquipmentType.Boots + 1), element);
        Equip(EquipmentSlotType.MagicCircle, EquipmentType.None, element);
        CopyTuning(player,settings.hp,settings.damage,settings.interval,settings.sprint);
        Card(EquipmentSlotType.MagicCircle).baseDamage *= settings.damage;
        gameObject.AddComponent<OrbitEquipmentDisplay>().BindBot(this);
        tactic = Tactic.Flank;
        side = index % 2 == 0 ? 1 : -1;
        preferredDistance = IsSwordsman ? 2f : 5f;
        nextDecision = readyAt = Time.time + index * .12f + Sample(settings.reaction);
    }

    private void Equip(EquipmentSlotType slot, EquipmentType type, ElementType element)
    {
        int level = difficulty switch
        {
            Difficulty.Easy => Random.Range(1, 4),
            Difficulty.Hard => 7,
            _ => Random.Range(4, 6)
        };
        var attack = element is ElementType.Water or ElementType.Earth
            ? MagicAttackType.Area : MagicAttackType.Projectile;
        cards[(int)slot] = new EquipmentCard($"{element} {slot}", slot, element, level,
            subType: type, attackType: attack);
    }

    private void Decide(float distance, EquipmentCard circle)
    {
        // Reconsider after each release or a short movement commitment.
        float close = IsSwordsman ? 5f : 2f;
        float shoot = CanShoot && distance <= rangedAttackDistance ? (IsSwordsman ? 2f : 5f) : 0f;
        float cast = CanCast(circle) ? settings.castWeight : 0f;
        if (tactic == Tactic.Shoot) shoot = 0f;
        if (tactic == Tactic.Close) close *= .4f;
        if (tactic == Tactic.Circle) cast = 0f;
        float roll = Random.value * (close + shoot + cast + 1f);
        tactic = roll < close ? Tactic.Close :
            roll < close + shoot ? Tactic.Shoot :
            roll < close + shoot + cast ? Tactic.Circle : Tactic.Flank;
        side = Random.value < .5f ? -1 : 1;
        running = Random.value < settings.runChance;
        preferredDistance = IsSwordsman ? 2f : difficulty == Difficulty.Easy ? Random.Range(2f,7f) : 5f;
        nextDecision = Time.time + Random.Range(1.1f, 2.3f);
    }

    private bool RespondToThreat(Vector2 offset)
    {
        if (lastThreat != target.AttackSequence)
        {
            lastThreat = target.AttackSequence;
            float chance = IsSwordsman ? settings.guard : settings.dodge;
            reacting = target.TryImpactTime(offset, out float impact) && Random.value < chance;
            float lead = IsSwordsman ? .2f : .09f;
            reactAt = Time.time + Mathf.Max(Sample(settings.reaction), impact - lead);
        }
        if (!reacting || Time.time < reactAt) return false;
        reacting = false;
        return Time.time < reactAt + .25f;
    }

    protected override void AimAtRelease()
    {
        if (difficulty == Difficulty.Hard && target != null)
            Face(Quaternion.Euler(0,0,attackError) * (target.transform.position - transform.position));
    }

    private static Vector2 EightWay(Vector2 v)
    {
        float angle = Mathf.Round(Mathf.Atan2(v.y, v.x) / (Mathf.PI / 4)) * (Mathf.PI / 4);
        return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
    }

    protected override Command ReadCommand()
    {
        if (target == null || target.HealthRatio <= 0) return default;
        Vector2 delta = target.transform.position - transform.position;
        float distance = delta.magnitude;
        Vector2 toward = distance > .001f ? delta.normalized : SprintDirection;
        if (InAttack) return new Command { aim = SprintDirection };
        // Start recovery only once the actual animation or cast has finished.
        if (observedAttack != AttackSequence)
        {
            observedAttack = AttackSequence;
            readyAt = Time.time + Sample(settings.recovery);
            nextDecision = Time.time;
        }
        if (RespondToThreat(-toward * distance)) return new Command { aim = toward, defend = true };

        var circle = Card(EquipmentSlotType.MagicCircle);
        if (Time.time >= nextDecision) Decide(distance, circle);
        float castReach = circle.magicAttackType == MagicAttackType.Area
     ? circle.GetAreaRadius() * .8f
     : magicAttackDistance;
        Command cmd = new Command { aim = toward };
        cmd.magic = tactic == Tactic.Circle && distance <= castReach && CanCast(circle);
        cmd.melee = tactic == Tactic.Close && distance <= CloseReach && CanPunch;
        cmd.ranged = tactic == Tactic.Shoot && distance <= rangedAttackDistance && CanShoot;
        if (reacting && reactAt - Time.time < .4f)
            return new Command { aim = toward };
        if (cmd.magic || cmd.melee || cmd.ranged)
        {
            if (Time.time >= readyAt)
            {
                if (Random.value < settings.hesitate)
                {
                    tactic = Tactic.Flank;
                    running = false;
                    nextDecision = readyAt = Time.time + Sample(settings.reaction);
                }
                else if (spacing.TryStart(settings.gap))
                {
                    attackError = Random.Range(-settings.error,settings.error);
                    cmd.aim = Quaternion.Euler(0,0,attackError) * toward;
                    return cmd;
                }
                else readyAt = Time.time + Sample(settings.reaction);
            }
            cmd = default;
            tactic = Tactic.Flank;
            nextDecision = readyAt;
        }

        Vector2 lateral = Vector2.Perpendicular(toward) * side;
        Vector2 move = toward;
        if (tactic == Tactic.Flank)
            move = distance > 7 ? toward + lateral * .75f :
                distance < preferredDistance ? lateral - toward : lateral;
        else if (distance < CloseReach)
            move = IsSwordsman ? lateral : -toward;
        cmd.move = cmd.aim = EightWay(move);
        cmd.sprint = running && StaminaRatio > .08f && (distance > 3 || tactic == Tactic.Flank);
        return cmd;
    }
}
