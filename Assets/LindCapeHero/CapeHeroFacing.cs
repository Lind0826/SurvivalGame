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

        private readonly Sprite[] views = new Sprite[8];
        private readonly Sprite[] swordsmanViews = new Sprite[8];
        private SpriteRenderer body;
        private PlayerController player;
        private Vector3 restingPosition;
        private Vector3 restingScale;
        private float idleWeight;
        private float idleTime;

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

        private void Awake()
        {
            body = GetComponent<SpriteRenderer>();
            player = GetComponentInParent<PlayerController>();
            restingPosition = transform.localPosition;
            restingScale = transform.localScale;
            if (firePoint == null)
                firePoint = FindFirePoint();
            LoadViews(FireCasterAtlas, views);
            LoadViews(SwordsmanAtlas, swordsmanViews);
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
            Sprite view = swordsman ? swordsmanViews[sector] : views[sector];
            if (view != null && view != body.sprite)
                body.sprite = view;

            UpdateBreathing();
        }

        private void UpdateBreathing()
        {
            if (player == null || body.sprite == null) return;
            idleWeight = Mathf.MoveTowards(idleWeight, player.IsIdleForVisual ? 1f : 0f, Time.deltaTime * 8f);
            idleTime = idleWeight > 0f ? idleTime + Time.deltaTime : 0f;
            Vector2 breath = Vector2.LerpUnclamped(Vector2.one, BreathingScale(idleTime), idleWeight * 1.2f);
            var scale = new Vector3(restingScale.x * breath.x, restingScale.y * breath.y, restingScale.z);
            // Scale around the feet instead of lifting the sprite off the ground.
            float feetCorrection = body.sprite.bounds.min.y * (restingScale.y - scale.y);
            transform.localPosition = restingPosition + Vector3.up * feetCorrection;
            transform.localScale = scale;
        }

        private void OnDisable()
        {
            if (body == null) return;
            idleWeight = 0f;
            idleTime = 0f;
            transform.localPosition = restingPosition;
            transform.localScale = restingScale;
        }
    }
}
