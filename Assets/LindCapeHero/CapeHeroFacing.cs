using System;
using UnityEngine;

namespace Lind.CapeHero
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(SpriteRenderer))]
    [AddComponentMenu("Lind/Cape Hero Facing")]
    public sealed class CapeHeroFacing : MonoBehaviour
    {
        private const string FireCasterAtlas = "LindCapeHero/Views";
        public const string SwordsmanAtlas = "LindCapeHero/SwordsmanViews";
        [Tooltip("PlayerController가 이동과 공격 방향에 맞춰 배치하는 Player의 FirePoint")]
        [SerializeField] private Transform firePoint;

        private static readonly string[] ViewNames =
        {
            "East", "NorthEast", "North", "NorthWest",
            "West", "SouthWest", "South", "SouthEast"
        };

        private const int MovementFrameCount = 4;
        private const float RunCyclesPerSecond = 3.2f;
        private const float WalkCyclesPerSecond = 1.8f;
        private static readonly string[] MovementAtlasPairs = { "NS", "EW", "SENW", "SWNE" };

        private readonly Sprite[,] swordsmanRunViews = new Sprite[8, MovementFrameCount];
        private readonly Sprite[,] swordsmanWalkViews = new Sprite[8, MovementFrameCount];
        // For attacks, project the eight facing sectors onto the front, side and back art.
        private static readonly int[] CombatRows = { 1, 2, 2, 2, 1, 1, 0, 1 };
        private static readonly string[] CombatDirections = { "South", "East", "North" };
        private readonly Sprite[,] meleeViews = new Sprite[3, 4];
        private readonly Sprite[,] throwViews = new Sprite[3, 4];
        private readonly Sprite[] views = new Sprite[8];
        private readonly Sprite[] swordsmanViews = new Sprite[8];
        private SpriteRenderer body;
        private PlayerController player;
        private Vector3 restingPosition;
        private Vector3 restingScale;
        private Quaternion restingRotation;
        private float idleWeight;
        private float idleTime;
        private float movementPhase;
        private bool restingFlip;

        public static Vector2 BreathingScale(float time)
        {
            const float secondsPerBreath = 1.65f;
            float breath = .5f - .5f * Mathf.Cos(time * (2f * Mathf.PI / secondsPerBreath));
            return new Vector2(1f + .012f * breath, 1f + .046f * breath);
        }

        private Transform FindFirePoint()
        {
            return transform.parent != null ? transform.parent.Find("FirePoint") : null;
        }

        private void Reset()
        {
            firePoint = FindFirePoint();
            LoadViews(FireCasterAtlas, views);
            if (views[6] != null)
                GetComponent<SpriteRenderer>().sprite = views[6];
        }

        private static void LoadViews(string path, Sprite[] destination)
        {
            foreach (var sprite in Resources.LoadAll<Sprite>(path))
            {
                int index = Array.IndexOf(ViewNames, sprite.name);
                if (index >= 0)
                    destination[index] = sprite;
            }
        }

        private static void LoadMovementViews(string cycle, Sprite[,] destination)
        {
            string suffix = "_" + cycle;
            foreach (string pair in MovementAtlasPairs)
            {
                foreach (Sprite sprite in Resources.LoadAll<Sprite>($"LindCapeHero/Swordsman{cycle}_{pair}"))
                {
                    int separator = sprite.name.IndexOf(suffix, StringComparison.Ordinal);
                    if (separator < 0 ||
                        !int.TryParse(sprite.name.Substring(separator + suffix.Length), out int frame) ||
                        frame < 0 || frame >= MovementFrameCount)
                        continue;

                    int facing = Array.IndexOf(ViewNames, sprite.name.Substring(0, separator));
                    if (facing >= 0)
                        destination[facing, frame] = sprite;
                }
            }
        }

        private void Awake()
        {
            body = GetComponent<SpriteRenderer>();
            restingFlip = body.flipX;
            player = GetComponentInParent<PlayerController>();
            restingPosition = transform.localPosition;
            restingScale = transform.localScale;
            restingRotation = transform.localRotation;
            if (firePoint == null)
                firePoint = FindFirePoint();
            LoadViews(FireCasterAtlas, views);
            LoadViews(SwordsmanAtlas, swordsmanViews);
            LoadMovementViews("Run", swordsmanRunViews);
            LoadMovementViews("Walk", swordsmanWalkViews);
            foreach (Sprite sprite in Resources.LoadAll<Sprite>("LindCapeHero/SwordsmanCombat"))
            {
                string[] parts = sprite.name.Split('_');
                if (parts.Length != 3 || !int.TryParse(parts[2], out int frame) || frame < 0 || frame >= 4)
                    continue;

                int row = Array.IndexOf(CombatDirections, parts[1]);
                if (row < 0) continue;
                if (parts[0] == "Melee") meleeViews[row, frame] = sprite;
                if (parts[0] == "Throw") throwViews[row, frame] = sprite;
            }
            if (views[6] != null)
                body.sprite = views[6];
        }

        private void LateUpdate()
        {
            Vector2 direction = firePoint != null ? (Vector2)firePoint.localPosition : Vector2.zero;
            int sector = 6;
            if (direction.sqrMagnitude >= 0.0001f)
            {
                float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
                sector = Mathf.FloorToInt(Mathf.Repeat(angle + 22.5f, 360f) / 45f) % 8;
            }
            bool swordsman = GameFlowManager.Instance != null &&
                GameFlowManager.Instance.selectedCharacter == GameFlowManager.SwordsmanName;
            bool playing = GameFlowManager.Instance != null &&
                GameFlowManager.Instance.currentState == GameFlowManager.FlowState.Playing;
            bool running = swordsman && playing && player != null && player.IsSprintingForVisual;
            bool walking = swordsman && playing && player != null && player.IsWalkingForVisual;
            Sprite view = swordsman ? swordsmanViews[sector] : views[sector];
            bool flip = restingFlip;
            if (swordsman && playing && player != null && player.TryGetSwordsmanAttack(out bool throwing, out int attackFrame))
            {
                int row = CombatRows[sector];
                Sprite attackView = (throwing ? throwViews : meleeViews)[row, attackFrame];
                if (attackView != null)
                {
                    view = attackView;
                    flip = row == 1 && (sector is 4 or 5);
                }

                movementPhase = 0f;
            }
            else if (running || walking)
            {
                var cycle = running ? swordsmanRunViews : swordsmanWalkViews;
                int frame = Mathf.Min(MovementFrameCount - 1, (int)(movementPhase * MovementFrameCount));
                view = cycle[sector, frame] ?? view;
                float speed = running ? RunCyclesPerSecond : WalkCyclesPerSecond;
                movementPhase = Mathf.Repeat(movementPhase + Time.deltaTime * speed, 1f);
            }
            else
            {
                movementPhase = 0f;
            }

            body.flipX = flip;
            if (view != null && view != body.sprite)
                body.sprite = view;

            UpdateBodyMotion(running, walking);
        }

        private void UpdateBodyMotion(bool running, bool walking)
        {
            if (player == null || body.sprite == null) return;
            idleWeight = Mathf.MoveTowards(idleWeight, player.IsIdleForVisual ? 1f : 0f, Time.deltaTime * 8f);
            idleTime = idleWeight > 0f ? idleTime + Time.deltaTime : 0f;
            Vector2 breath = Vector2.LerpUnclamped(Vector2.one, BreathingScale(idleTime), idleWeight * 1.2f);
            var scale = new Vector3(restingScale.x * breath.x, restingScale.y * breath.y, restingScale.z);
            // Scale around the feet instead of lifting the sprite off the ground.
            float feetCorrection = body.sprite.bounds.min.y * (restingScale.y - scale.y);
            float strideAngle = movementPhase * 2f * Mathf.PI;
            float lift = running ? 0.025f : walking ? 0.012f : 0f;
            float roll = running ? 1.6f : walking ? 0.75f : 0f;
            float strideLift = lift * (1f - Mathf.Cos(2f * strideAngle));
            float strideRoll = roll * Mathf.Sin(strideAngle);
            transform.localPosition = restingPosition + Vector3.up * (feetCorrection + strideLift);
            transform.localRotation = restingRotation * Quaternion.Euler(0f, 0f, strideRoll);
            transform.localScale = scale;
        }

        private void OnDisable()
        {
            if (body == null) return;
            idleWeight = 0f;
            idleTime = 0f;
            movementPhase = 0f;
            transform.localPosition = restingPosition;
            transform.localRotation = restingRotation;
            body.flipX = restingFlip;
            transform.localScale = restingScale;
        }
    }
}
