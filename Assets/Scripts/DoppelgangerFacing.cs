using UnityEngine;
using Lind.CapeHero;

[DisallowMultipleComponent]
[RequireComponent(typeof(SpriteRenderer))]
public class DoppelgangerFacing : MonoBehaviour
{
    // Keep the prefab's grayscale renderer and animate it with the player atlas.
    private void Start()
    {
        if (!TryGetComponent<CapeHeroFacing>(out _))
            gameObject.AddComponent<CapeHeroFacing>();
    }
}
