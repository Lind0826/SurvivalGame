using System;
using UnityEngine;

namespace Lind.CapeHero
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(SpriteRenderer))]
    [AddComponentMenu("Lind/Cape Hero Facing")]
    public sealed class CapeHeroFacing : MonoBehaviour
    {
        [Tooltip("PlayerController가 이동과 공격 방향에 맞춰 배치하는 Player의 FirePoint")]
        [SerializeField] private Transform firePoint;

        private static readonly string[] ViewNames =
        {
            "East", "NorthEast", "North", "NorthWest",
            "West", "SouthWest", "South", "SouthEast"
        };

        private readonly Sprite[] views = new Sprite[8];
        private SpriteRenderer body;

        private Transform FindFirePoint()
        {
            return transform.parent != null ? transform.parent.Find("FirePoint") : null;
        }

        private void Reset()
        {
            firePoint = FindFirePoint();
            LoadViews();
            if (views[6] != null)
                GetComponent<SpriteRenderer>().sprite = views[6];
        }

        private void LoadViews()
        {
            foreach (var sprite in Resources.LoadAll<Sprite>("LindCapeHero/Views"))
            {
                int index = Array.IndexOf(ViewNames, sprite.name);
                if (index >= 0)
                    views[index] = sprite;
            }
        }

        private void Awake()
        {
            body = GetComponent<SpriteRenderer>();
            if (firePoint == null)
                firePoint = FindFirePoint();
            LoadViews();
            if (views[6] != null)
                body.sprite = views[6];
        }

        private void LateUpdate()
        {
            if (firePoint == null)
                return;

            Vector2 direction = firePoint.localPosition;
            if (direction.sqrMagnitude < 0.0001f)
                return;

            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            int sector = Mathf.FloorToInt(Mathf.Repeat(angle + 22.5f, 360f) / 45f) % 8;
            Sprite view = views[sector];
            if (view != null && view != body.sprite)
                body.sprite = view;
        }
    }
}
