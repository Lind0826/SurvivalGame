using UnityEngine;

public class Projectile : MonoBehaviour
{
    [SerializeField] private float damage = 25f;
    private GameObject owner;

    public void Init(GameObject shooter, float customDamage = -1f)
    {
        owner = shooter;
        if (customDamage > 0f) damage = customDamage;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        // 발사한 본인에게는 맞지 않음
        if (owner != null && other.gameObject == owner) return;

        if (other.TryGetComponent<EnemyBotController>(out var bot))
        {
            bot.TakeDamage(damage);
            Destroy(gameObject);
        }
        else if (other.TryGetComponent<PlayerController>(out var player))
        {
            player.TakeDamage(damage);
            Destroy(gameObject);
        }
    }
}