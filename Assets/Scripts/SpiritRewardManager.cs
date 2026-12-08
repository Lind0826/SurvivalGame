
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class SpiritCard
{
    public ElementType element;
    public int grade;

    public SpiritCard(ElementType element, int grade)
    {
        this.element = element;
        this.grade = grade;
    }

    public override string ToString()
    {
        return $"[{element} / {grade}등급]";
    }
}

public class SpiritRewardManager : MonoBehaviour
{
    public static SpiritRewardManager Instance { get; private set; }

    // 임시 보상 카드
    private readonly List<SpiritCard> pendingCards = new List<SpiritCard>();

    // 실제 보유 카드
    public List<SpiritCard> OwnedCards { get; private set; }
        = new List<SpiritCard>();

    // 장착 슬롯 3개
    public SpiritCard[] EquippedCards { get; private set; }
        = new SpiritCard[3];

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    // 임시 카드 획득
    public void AddPendingCard(ElementType element, int grade = 0)
    {
        SpiritCard card = new SpiritCard(element, grade);
        pendingCards.Add(card);

        Debug.Log($"임시 카드 획득: {card}");
    }

    // 결과창에서 카드 지급
    public void ClaimPendingCardsToInventory()
    {
        foreach (var card in pendingCards)
        {
            OwnedCards.Add(card);
        }

        Debug.Log($"카드 지급 완료! 총 보유: {OwnedCards.Count}장");

        pendingCards.Clear();
    }

    // 중간 퇴장 시 임시 카드 폐기
    public void DiscardPendingCards()
    {
        pendingCards.Clear();
    }

    // 카드 장착
    public bool EquipCard(int slotIndex, SpiritCard card)
    {
        if (slotIndex < 0 || slotIndex >= 3)
            return false;

        if (card == null || !OwnedCards.Contains(card))
            return false;

        // 이미 다른 슬롯에 장착된 카드인지 확인
        if (IsEquipped(card))
            return false;

        // 해당 슬롯이 비어 있는지 확인
        if (EquippedCards[slotIndex] != null)
            return false;

        EquippedCards[slotIndex] = card;

        Debug.Log($"카드 장착 완료: 슬롯 {slotIndex + 1} / {card}");

        return true;
    }

    // 카드 장착 해제
    public bool UnequipCard(int slotIndex)
    {
        if (slotIndex < 0 || slotIndex >= 3)
            return false;

        if (EquippedCards[slotIndex] == null)
            return false;

        Debug.Log($"카드 장착 해제: {EquippedCards[slotIndex]}");

        EquippedCards[slotIndex] = null;

        return true;
    }

    // 특정 카드가 장착되어 있는지 확인
    public bool IsEquipped(SpiritCard card)
    {
        if (card == null)
            return false;

        foreach (var equipped in EquippedCards)
        {
            if (equipped == card)
                return true;
        }

        return false;
    }
}
