using UnityEngine;

// 넉백·둔화 같은 상태 효과를 받을 수 있는 대상 (플레이어, 봇)
public interface IStatusReceivable
{
    void ApplyKnockback(Vector2 direction, float force);
    void ApplySlow(float multiplier, float duration);
}
