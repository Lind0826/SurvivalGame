using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class SpiritCard
{
    public ElementType element;
    public int grade; // 0 = 기본 등급, 1 = +1 등급, 2 = +2 등급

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

    // 판 안에서만 쌓이는 임시 정령 카드 목록
    private readonly List<SpiritCard> pendingCards = new List<SpiritCard>();

    // 실제 보유 정령 카드 인벤토리
    public List<SpiritCard> OwnedCards { get; private set; } = new List<SpiritCard>();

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

    public void AddPendingCard(ElementType element, int grade = 0)
    {
        SpiritCard card = new SpiritCard(element, grade);
        pendingCards.Add(card);
        Debug.Log($"임시 정령 카드 획득(결과창 지급 대기): {card} (현재 임시 {pendingCards.Count}장)");
    }

    // 결과창 진입(클리어 또는 사망) 시 호출
    public void ClaimPendingCardsToInventory()
    {
        foreach (var card in pendingCards)
        {
            OwnedCards.Add(card);
        }
        Debug.Log($"결과창 보상 확정! 획득 {pendingCards.Count}장 / 총 보유 {OwnedCards.Count}장");
        pendingCards.Clear();
    }

    // 중간 퇴장 시 임시 목록 폐기
    public void DiscardPendingCards()
    {
        Debug.Log($"중간 퇴장: 임시 정령 카드 {pendingCards.Count}장 폐기");
        pendingCards.Clear();
    }
}