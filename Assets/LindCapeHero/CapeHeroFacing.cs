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
        [Tooltip("CombatActor가 이동과 공격 방향에 맞춰 배치하는 Player의 FirePoint")]
        [SerializeField] private Transform firePoint;

        private static readonly string[] ViewNames =
        {
            "East", "NorthEast", "North", "NorthWest",
            "West", "SouthWest", "South", "SouthEast"
        };

        private const int MovementFrameCount = 4;
        private readonly Sprite[,] armPoses = new Sprite[8, 7];
        private SpriteRenderer casterFlame;
        private Texture2D flameTexture;
        private Sprite flameSprite;
        private float hoverPhase;
        private float flightWeight;
        private float driftWeight;
        private Vector2 glideDirection;
        private const int CasterFlightFrameCount = 8;
        // Neck positions in the padded 248 px flight cells, in ViewNames order.
        private static readonly float[] CasterFlightNeckLines = { 138f, 139f, 143f, 139f, 138f, 132f, 127f, 132f };
        private readonly Sprite[,] casterGlideViews = new Sprite[8, CasterFlightFrameCount];
        private readonly Sprite[,] casterDashViews = new Sprite[8, CasterFlightFrameCount];
        private float casterFlightPhase;
        private float casterSprintTilt;
        private SpriteRenderer casterFlightHead;
        private readonly System.Collections.Generic.Dictionary<Sprite, (Sprite torso, Sprite head)> casterFlightParts = new();
        private readonly Sprite[][] throwViewsBySector = new Sprite[8][];
        private readonly Sprite[][] punchViewsBySector = new Sprite[8][];
        private Sprite[] chargeFrames;
        private static readonly float[] ThrowDegrees = { 0, 24, 62, 84, -73, -99, -37, 0 };
        private static readonly float[] TorsoDegrees = { 0, -2, -5, -6, 6, 8, 3, 0 };
        private static readonly float[] ShoulderU = { .53f, .59f, .63f, .41f, .52f, .58f, .63f, .46f };
        private static readonly float[] HandU = { .51f, .62f, .64f, .38f, .55f, .60f, .67f, .42f };
        private static readonly float[] DipPixels = { 0, 2, 7, 10, 1, 3, 2, 0 };

        public static Sprite[] LoadThrowStrip(string name, bool character, string folder = "CasterThrow")
        {
            var tex = Resources.Load<Texture2D>(folder + "/" + name);
            if (tex == null) return null;
            if (character) tex.filterMode = FilterMode.Point;
            int width = tex.width / 8;
            var frames = new Sprite[8];
            Vector2 pivot = new Vector2(.5f, character ? 136f / 416f : .5f);
            float ppu = character ? tex.height * 256f / 416f : tex.height;
            for (int i = 0; i < frames.Length; i++)
                frames[i] = Sprite.Create(tex, new Rect(i * width, 0, width, tex.height),
                    pivot, ppu, 0, SpriteMeshType.FullRect);
            return frames;
        }

        private Vector3 ThrowHandWorld(int sector, int frame)
        {
            // Apply the same shoulder and torso rotations used in the side-view sheets.
            float sign = sector is 3 or 4 or 5 ? -1f : 1f;
            Vector2 shoulder = new Vector2(ShoulderU[sector] * 256f, .525f * 300f);
            Vector2 palm = new Vector2(HandU[sector] * 256f, .68f * 300f);
            Vector2 feet = new Vector2(128f, .93f * 300f);
            palm = shoulder + (Vector2)(Quaternion.Euler(0f, 0f, sign * ThrowDegrees[frame]) * (palm - shoulder));
            palm = feet + (Vector2)(Quaternion.Euler(0f, 0f, sign * TorsoDegrees[frame]) * (palm - feet));
            palm.y += DipPixels[frame] * 300f / 416f;
            return transform.TransformPoint(new Vector2(palm.x - 128f,
                300f * (1f - 136f / 416f) - palm.y) / (300f * 256f / 416f));
        }

        public Vector3 ThrowReleasePoint(Vector2 facing)
        {
            int sector = Mathf.FloorToInt(Mathf.Repeat(Mathf.Atan2(facing.y, facing.x) * Mathf.Rad2Deg + 22.5f, 360f) / 45f) % 8;
            return ThrowHandWorld(sector, 4);
        }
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
        private CombatActor player;
        private Vector3 basePosition, baseScale;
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

        private static void LoadCasterFlight(string name, Sprite[,] destination)
        {
            var texture = Resources.Load<Texture2D>($"LindCapeHero/{name}");
            if (texture == null || texture.width != 1792 || texture.height != 1984)
                return;

            const int width = 224;
            const int height = 248;
            // The padded flight cells retain the standing sprite's pivot and world scale.
            var pivot = new Vector2(.5f, 96f / height);
            for (int row = 0; row < ViewNames.Length; row++)
            {
                int sector = (row + 6) % ViewNames.Length;
                for (int frame = 0; frame < CasterFlightFrameCount; frame++)
                {
                    var rect = new Rect(frame * width, (7 - row) * height, width, height);
                    destination[sector, frame] =
                        Sprite.Create(texture, rect, pivot, 128f, 0, SpriteMeshType.FullRect);
                }
            }
        }

        private void Awake()
        {
            body = GetComponent<SpriteRenderer>();
            restingFlip = body.flipX;
            player = GetComponentInParent<CombatActor>();
            basePosition = restingPosition = transform.localPosition;
            baseScale = restingScale = transform.localScale;
            restingRotation = transform.localRotation;
            LoadCasterFlight("CasterGlide", casterGlideViews);
            LoadCasterFlight("CasterDash", casterDashViews);
            if (firePoint == null)
                firePoint = FindFirePoint();
            LoadViews(FireCasterAtlas, views);
            foreach (var sprite in Resources.LoadAll<Sprite>(FireCasterAtlas))
            {
                string[] parts = sprite.name.Split('_');
                if (parts.Length != 3 || parts[1] != "Swing") continue;
                int facing = Array.IndexOf(ViewNames, parts[0]);
                if (facing >= 0 && int.TryParse(parts[2], out int pose) && pose >= 0 && pose < 7)
                    armPoses[facing, pose] = sprite;
            }
            for (int i = 0; i < ViewNames.Length; i++)
            {
                throwViewsBySector[i] = LoadThrowStrip(ViewNames[i], true);
                punchViewsBySector[i] = LoadThrowStrip(ViewNames[i], true, "CasterPunch");
            }
            chargeFrames = LoadThrowStrip("Charge", false);
            LoadViews(SwordsmanAtlas, swordsmanViews);
            LoadMovementViews("Run", swordsmanRunViews);
            LoadMovementViews("Walk", swordsmanWalkViews);
            foreach (Sprite sprite in Resources.LoadAll<Sprite>("LindCapeHero/SwordsmanCombat"))
            {
                sprite.texture.filterMode = FilterMode.Point;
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
            if (casterFlightHead != null) casterFlightHead.enabled = false;
            Vector2 direction = firePoint != null ? (Vector2)firePoint.localPosition : Vector2.zero;
            int sector = 6;
            if (direction.sqrMagnitude >= 0.0001f)
            {
                float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
                sector = Mathf.FloorToInt(Mathf.Repeat(angle + 22.5f, 360f) / 45f) % 8;
            }
            bool swordsman = player != null ? player.IsSwordsman : GameFlowManager.Instance != null &&
                GameFlowManager.Instance.selectedCharacter == GameFlowManager.SwordsmanName;
            // Mean opaque heights in the same 416-unit frame across all eight facings.
            const float swordRatio = 399.625f / 294.734375f;
            float size = swordsman && player != null ? swordRatio : 1f;
            restingScale = new Vector3(baseScale.x * size, baseScale.y * size, baseScale.z);
            // Boots are half a local unit below the pivot.
            restingPosition = basePosition + Vector3.up * (.5f * (restingScale.y - baseScale.y));
            bool playing = GameFlowManager.Instance != null &&
                GameFlowManager.Instance.currentState == GameFlowManager.FlowState.Playing;
            if (playing && player != null &&
                (player.IsStaggered || player.IsCharging || player.IsReleasingMagic) &&
                DrawCombatPose(sector, swordsman)) return;
            HidePose();
            if (!swordsman && playing && player != null)
            {
                UpdateCasterMotion(sector, direction);
                return;
            }

            if (casterFlame != null) casterFlame.enabled = false;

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

        // Cut at the belt so boots stay planted while the shoulders fold forward.
        // Only sprite rectangles are cached; both pieces share the original texture.
        private readonly System.Collections.Generic.Dictionary<Sprite, (Sprite top, Sprite legs, float hip)> pieces = new();
        private SpriteRenderer torso, otherHalf, casterHead;

        private SpriteRenderer PoseRenderer(string label)
        {
            var part = new GameObject(label).AddComponent<SpriteRenderer>();
            part.transform.SetParent(transform, false);
            part.sharedMaterial = body.sharedMaterial;
            part.sortingLayerID = body.sortingLayerID;
            part.sortingOrder = body.sortingOrder + 1;
            return part;
        }

        private void HidePose()
        {
            if (torso != null) torso.enabled = false;
            if (otherHalf != null) otherHalf.enabled = false;
            if (casterHead != null) casterHead.enabled = false;
        }

        private bool DrawCombatPose(int sector, bool sword)
        {
            bool hit = player.IsStaggered;
            bool release = !hit && player.IsReleasingMagic;
            float t = hit ? player.HitProgress : release ? player.ReleaseProgress : player.ChargeProgress;
            float bend = hit ? (1f - Mathf.SmoothStep(0,1,Mathf.InverseLerp(.23f,1,t))) *
                Mathf.Lerp(.55f,1f,Mathf.Clamp01(t*5)) :
                release ? 1f-Mathf.SmoothStep(0,1,t*4) : Mathf.SmoothStep(0,1,t*3.4f);
            float open = release ? Mathf.Sin(Mathf.PI*Mathf.Sqrt(t)) : 0;
            int row = CombatRows[sector];
            bool flip = sword && row == 1 && sector is 4 or 5;
            Sprite pose;
            if (sword)
                pose = release ? throwViews[row,t < .69f ? 2 : 3] :
                    row == 1 ? meleeViews[row,0] : throwViews[row,0];
            else
            {
                var strip = release ? throwViewsBySector[sector] : punchViewsBySector[sector];
                if (strip == null) return false;
                int frame = release ? Mathf.Min(7,4+(int)(t*4)) :
                    sector == 6 ? 3 : sector is 0 or 4 or 5 or 7 ? 4 : 2;
                pose = strip[frame];
            }
            if (pose == null) return false;
            bool mirrorHands = !sword && sector == 6 && !release;
            if (!pieces.TryGetValue(pose,out var cut))
            {
                Rect rect = pose.rect;
                float split = Mathf.Round(rect.height * (sword ? .33f : .27f));
                float pivot = pose.pivot.x / rect.width;
                var legs = Sprite.Create(pose.texture,new Rect(rect.x,rect.y,rect.width,split),
                    new Vector2(pivot,1),pose.pixelsPerUnit,0,SpriteMeshType.FullRect);
                float edge = mirrorHands ? Mathf.Round(pose.pivot.x) : 0;
                float collar = mirrorHands ? Mathf.Round(rect.height*.49f) : rect.height;
                if (mirrorHands)
                {
                    casterHead = PoseRenderer("Cast head");
                    casterHead.sprite = Sprite.Create(pose.texture,
                        new Rect(rect.x,rect.y+collar,rect.width,rect.height-collar),
                        new Vector2(pivot,0),pose.pixelsPerUnit,0,SpriteMeshType.FullRect);
                }
                var top = Sprite.Create(pose.texture,new Rect(rect.x+edge,rect.y+split,rect.width-edge,collar-split),
                    new Vector2(mirrorHands ? 0 : pivot,0),pose.pixelsPerUnit,0,SpriteMeshType.FullRect);
                pieces[pose] = cut = (top,legs,(split-pose.pivot.y)/pose.pixelsPerUnit);
            }
            if (torso == null) torso = PoseRenderer("Cast torso");
            if (casterFlame != null) casterFlame.enabled = false;
            movementPhase = flightWeight = driftWeight = idleWeight = casterSprintTilt = 0;
            body.sprite = cut.legs;
            body.flipX = flip;
            transform.localScale = restingScale;
            transform.localRotation = restingRotation;
            // Combat sheets have a centered pivot, unlike the standing atlas.
            float hover = sword ? .19f : .19f - bend*.08f + open*.065f;
            transform.localPosition = restingPosition + Vector3.up*(hover + cut.hip*restingScale.y);
            float side = sector is 3 or 4 or 5 ? -1 : sector is 2 or 6 ? .18f : 1;
            float lean = (hit ? 23f : 13f)*bend - open*8f;
            float dip = bend*(hit ? .155f : .118f) + open*.038f;
            if (!release && !hit) dip += bend*.009f*Mathf.Sin(Time.time*13);
            torso.enabled = true;
            torso.sprite = cut.top;
            torso.flipX = flip;
            torso.transform.localPosition = new Vector3(0,-dip,0);
            torso.transform.localRotation = Quaternion.Euler(0,0,-side*lean);
            if (casterHead != null) casterHead.enabled = mirrorHands;
            if (mirrorHands)
            {
                casterHead.transform.SetLocalPositionAndRotation(torso.transform.localPosition +
                    torso.transform.localRotation * (Vector3.up * cut.top.bounds.size.y),torso.transform.localRotation);
                if (otherHalf == null) otherHalf = PoseRenderer("Cast left");
                otherHalf.enabled = true;
                otherHalf.sprite = cut.top;
                otherHalf.flipX = true;
                otherHalf.transform.SetLocalPositionAndRotation(torso.transform.localPosition,torso.transform.localRotation);
            }
            else if (otherHalf != null) otherHalf.enabled = false;
            return true;
        }

        private void UpdateCasterMotion(int sector, Vector2 direction)
        {
            direction = direction.sqrMagnitude > .001f ? direction.normalized : Vector2.down;
            float delta = Time.deltaTime;
            bool flying = player.IsSprintingForVisual;
            bool drifting = player.IsWalkingForVisual;
            flightWeight = Mathf.Lerp(flightWeight, flying ? 1f : 0f, 1f - Mathf.Exp(-delta * 6f));
            driftWeight = Mathf.Lerp(driftWeight, flying || drifting ? 1f : 0f, 1f - Mathf.Exp(-delta * 5f));
            hoverPhase = Mathf.Repeat(hoverPhase + delta * (3.35f + .25f * flightWeight), 2f * Mathf.PI);
            casterFlightPhase = Mathf.Repeat(casterFlightPhase +
                delta * Mathf.Lerp(1f, 2f, flightWeight), 1f);

            Sprite view = views[sector];
            bool attacking = player.TryGetCasterAttack(out bool ranged, out float progress);
            Sprite flightPose = null;
            if (!attacking && driftWeight > .15f)
            {
                int frame = (int)(casterFlightPhase * CasterFlightFrameCount);
                var flightViews = flightWeight >= .5f ? casterDashViews : casterGlideViews;
                flightPose = flightViews[sector, frame];
                view = flightPose ?? view;
            }
            if (view != null) body.sprite = view;
            body.flipX = restingFlip;

            float bob = Mathf.Sin(hoverPhase) * Mathf.Lerp(.031f, .014f, flightWeight);
            float lift = .19f + driftWeight * .046f + flightWeight * .075f + bob;
            glideDirection = Vector2.Lerp(glideDirection, direction * driftWeight,
                1f - Mathf.Exp(-delta * 5f));
            const float sidewaysSprintLean = 20f;
            float sprintTilt = flying ? -player.SprintDirection.x * sidewaysSprintLean : 0f;
            casterSprintTilt = Mathf.Lerp(casterSprintTilt, sprintTilt, 1f - Mathf.Exp(-delta * 6f));
            float lean = attacking
                ? -glideDirection.x * Mathf.Lerp(5f, 9f, flightWeight)
                : -glideDirection.x * 5f * (1f - flightWeight) + casterSprintTilt;
            Vector2 slide = glideDirection * Mathf.Lerp(.035f, .065f, flightWeight);
            if (attacking && ranged && throwViewsBySector[sector] != null)
            {
                int frame = Mathf.Min(7, (int)(progress * 8f));
                body.sprite = throwViewsBySector[sector][frame];
                slide -= direction * (.065f * Mathf.Max(0f, 1f - Mathf.Abs(progress - .56f) / .15f));
                ShowCasterFlame(direction, true, progress, Vector2.zero);
                if (chargeFrames != null) casterFlame.sprite = chargeFrames[frame];
                casterFlame.enabled = frame < 4;
                casterFlame.color = Color.white;
                casterFlame.transform.localScale = Vector3.one * .75f;
            }
            else if (attacking && !ranged && punchViewsBySector[sector] != null)
            {
                int frame = Mathf.Min(7, (int)(progress * 8f));
                body.sprite = punchViewsBySector[sector][frame];
                // The planted stance and recoil are already drawn into these frames.
                lift = .19f;
                slide = Vector2.zero;
                lean = 0f;
                if (casterFlame != null) casterFlame.enabled = false;
            }
            else if (attacking)
            {
                float swing = SwingProgress(progress);
                float recovery = Mathf.SmoothStep(0f, 1f, (progress - .72f) / .28f);
                float twist = Mathf.Sin(Mathf.Lerp(-1.15f, 1.15f, swing)) * (1f - recovery);
                float turnSign = SwingSide(direction);
                slide += Vector2.Perpendicular(direction) * (twist * turnSign * .085f);
                lift += Mathf.Sin(swing * Mathf.PI) * (ranged ? .09f : .055f);
                lean += twist * turnSign * (ranged ? 13f : 17f);
                int pose = Mathf.RoundToInt(Mathf.Clamp01(progress) * 6f);
                body.sprite = armPoses[sector, pose] ?? view;
                Vector2 hand = PoseCasterArm(direction, ranged, progress, slide, lift);
                ShowCasterFlame(direction, ranged, progress, hand);
            }
            else
            {
                if (casterFlame != null) casterFlame.enabled = false;

            }

            transform.localPosition = restingPosition + (Vector3)slide + Vector3.up * lift;
            transform.localRotation = restingRotation * Quaternion.Euler(0f, 0f, lean);
            transform.localScale = restingScale;
            if (flightPose != null) DrawCasterFlightPose(flightPose, sector, lean);
            if (attacking && ranged && casterFlame != null && casterFlame.enabled && throwViewsBySector[sector] != null)
                casterFlame.transform.position = ThrowHandWorld(sector, Mathf.Min(7, (int)(progress * 8f)));
        }

        private void DrawCasterFlightPose(Sprite pose, int sector, float lean)
        {
            float neckLine = CasterFlightNeckLines[sector];
            const float collarOverlap = 3f;
            if (!casterFlightParts.TryGetValue(pose, out var parts))
            {
                Rect rect = pose.rect;
                float pivotX = pose.pivot.x / rect.width;
                var torsoRect = new Rect(rect.x, rect.y, rect.width, neckLine);
                var headRect = new Rect(rect.x, rect.y + neckLine - collarOverlap, rect.width,
                    rect.height - neckLine + collarOverlap);
                parts = (
                    Sprite.Create(pose.texture, torsoRect, new Vector2(pivotX, pose.pivot.y / neckLine),
                        pose.pixelsPerUnit, 0, SpriteMeshType.FullRect),
                    Sprite.Create(pose.texture, headRect, new Vector2(pivotX, collarOverlap / headRect.height),
                        pose.pixelsPerUnit, 0, SpriteMeshType.FullRect));
                casterFlightParts.Add(pose, parts);
            }

            if (casterFlightHead == null)
                casterFlightHead = PoseRenderer("Caster Flight Head");

            body.sprite = parts.torso;
            casterFlightHead.sprite = parts.head;
            casterFlightHead.color = body.color;
            casterFlightHead.flipX = body.flipX;
            casterFlightHead.flipY = body.flipY;
            casterFlightHead.sortingLayerID = body.sortingLayerID;
            casterFlightHead.sortingOrder = body.sortingOrder;
            casterFlightHead.maskInteraction = body.maskInteraction;
            casterFlightHead.enabled = body.enabled;
            float neckOffset = (neckLine - pose.pivot.y) / pose.pixelsPerUnit;
            casterFlightHead.transform.SetLocalPositionAndRotation(
                Vector3.up * (body.flipY ? -neckOffset : neckOffset),
                Quaternion.Euler(0f, 0f, -lean));
        }

        private Vector2 PoseCasterArm(Vector2 direction, bool ranged, float progress, Vector2 slide, float lift)
        {
            float side = SwingSide(direction);
            Vector2 sideways = Vector2.Perpendicular(direction) * side;
            Vector2 shoulder = (Vector2)restingPosition + slide + Vector2.up * (lift + .37f);
            shoulder -= sideways * .075f;

            float phase = SwingProgress(progress);
            float windup = Mathf.SmoothStep(0f, 1f, progress / .23f);
            float retract = Mathf.SmoothStep(0f, 1f, (progress - .72f) / .28f);
            float span = ranged ? 111f : 92f;
            float angle = Mathf.Lerp(-span, span, phase) * Mathf.Deg2Rad;
            float radius = Mathf.Lerp(.20f, ranged ? .48f : .44f, windup);
            Vector2 reach = (direction * Mathf.Cos(angle) + sideways * Mathf.Sin(angle)) * radius;
            reach.y *= .79f;
            reach += Vector2.up * (ranged ? .13f + .19f * Mathf.Sin(phase * Mathf.PI) : .055f);
            Vector2 guard = direction * .11f - Vector2.up * .16f;
            reach = Vector2.Lerp(guard, reach, windup * (1f - retract));
            return shoulder + reach;
        }

        private static float SwingProgress(float progress) =>
            Mathf.SmoothStep(0f, 1f, (progress - .25f) / .50f);

        private static float SwingSide(Vector2 direction) => direction.x < -.01f ? -1f : 1f;

        private void ShowCasterFlame(Vector2 direction, bool ranged, float progress, Vector2 hand)
        {
            float released = Mathf.Clamp01((progress - .5f) * 2f);
            if (casterFlame == null)
            {
                var flame = new GameObject("CasterAttackFlame");
                flame.transform.SetParent(transform.parent, false);
                casterFlame = flame.AddComponent<SpriteRenderer>();
                casterFlame.sortingLayerID = body.sortingLayerID;
                casterFlame.sortingOrder = body.sortingOrder + 1;
                const int size = 48;
                flameTexture = new Texture2D(size, size, TextureFormat.RGBA32, false);
                flameTexture.wrapMode = TextureWrapMode.Clamp;
                var pixels = new Color32[size * size];
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        Vector2 point = new Vector2(x + .5f, y + .5f) / size - Vector2.one * .5f;
                        float aura = 1f - Mathf.SmoothStep(0f, 1f, point.magnitude * 2.1f);
                        float core = 1f - Mathf.SmoothStep(0f, 1f, (Mathf.Abs(point.x) + Mathf.Abs(point.y)) * 4.5f);
                        pixels[y * size + x] = new Color(1f, Mathf.Lerp(.24f, .98f, core), core * .72f,
                            Mathf.Max(aura * .66f, core));
                    }
                }
                flameTexture.SetPixels32(pixels);
                flameTexture.Apply(false, true);
                flameSprite = Sprite.Create(flameTexture, new Rect(0f, 0f, size, size), Vector2.one * .5f, size);
                casterFlame.sprite = flameSprite;
            }

            casterFlame.sprite = flameSprite;
            casterFlame.enabled = ranged ? progress < .58f : progress >= .44f;
            var flameTransform = casterFlame.transform;
            Vector2 position = hand + direction * (ranged ? .08f : .06f + released * .09f);
            flameTransform.localPosition = new Vector3(position.x, position.y, restingPosition.z);
            flameTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
            float sizeFactor = ranged ? Mathf.Lerp(.20f, .48f, Mathf.Min(1f, progress * 2f)) : .34f + released * .22f;
            flameTransform.localScale = new Vector3(sizeFactor * (1f + released), sizeFactor, 1f);
            float opacity = ranged ? 1f - Mathf.SmoothStep(0f, 1f, released * 6f) : 1f - released;
            casterFlame.color = new Color(1f, 1f, 1f, opacity);
        }

        private void OnDestroy()
        {
            foreach (var parts in casterFlightParts.Values)
            {
                Destroy(parts.torso);
                Destroy(parts.head);
            }
            if (casterFlightHead != null) Destroy(casterFlightHead.gameObject);
            foreach (var sprite in casterGlideViews)
                if (sprite != null) Destroy(sprite);
            foreach (var sprite in casterDashViews)
                if (sprite != null) Destroy(sprite);

            foreach (var cut in pieces.Values)
            {
                Destroy(cut.top);
                Destroy(cut.legs);
            }
            if (torso != null) Destroy(torso.gameObject);
            if (otherHalf != null) Destroy(otherHalf.gameObject);
            if (casterHead != null)
            {
                Destroy(casterHead.sprite);
                Destroy(casterHead.gameObject);
            }
            if (casterFlame != null) Destroy(casterFlame.gameObject);
            if (flameSprite != null) Destroy(flameSprite);
            if (flameTexture != null) Destroy(flameTexture);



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
            HidePose();
            if (body == null) return;
            if (casterFlame != null) casterFlame.enabled = false;

            if (casterFlightHead != null) casterFlightHead.enabled = false;
            flightWeight = driftWeight = hoverPhase = casterFlightPhase = casterSprintTilt = 0f;
            glideDirection = Vector2.zero;
            idleWeight = 0f;
            idleTime = 0f;
            movementPhase = 0f;
            transform.localPosition = basePosition;
            transform.localRotation = restingRotation;
            body.flipX = restingFlip;
            transform.localScale = baseScale;
        }
    }
}
