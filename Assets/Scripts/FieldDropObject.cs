using UnityEngine;

public class FieldDropObject : MonoBehaviour
{
    [SerializeField] private float hp = 40f;
    [SerializeField] private ElementType dropElement = ElementType.Fire;
    [SerializeField] private int dropGrade = 0;
    [SerializeField] private bool isBoss = false;

    public void TakeDamage(float amount)
    {
        if (hp <= 0f) return;
        hp -= amount;
        Debug.Log($"{gameObject.name} 피격! 남은 HP: {hp}");

        if (hp <= 0f)
        {
            SpiritRewardManager.Instance?.AddPendingCard(dropElement, dropGrade);
            Debug.Log($"{gameObject.name} 처치! 정령 카드 드롭({dropElement}, {dropGrade}등급)");

            if (isBoss)
            {
                Debug.Log("=== 보스 처치! 필드 클리어 및 결과창 보상 지급 ===");
                SpiritRewardManager.Instance?.ClaimPendingCardsToInventory();
                gameObject.SetActive(false);
                GameFlowManager.Instance?.ShowResult("필드 클리어");
            }
            else
            {
                gameObject.SetActive(false);
            }
        }
    }
}