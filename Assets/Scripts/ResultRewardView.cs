using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class ResultRewardView : MonoBehaviour
{
    private static readonly Color Gold = new Color32(237, 198, 124, 255);
    private static readonly Color Lavender = new Color32(195, 179, 222, 255);
    private RawImage portrait;
    private Image rim, accentBar;
    private TMP_Text character, title, cards, gold;
    private ResultRewardChest chest;

    public static ResultRewardView Create(GameObject panel, TMP_Text summary)
    {
        var poses = Resources.Load<Texture2D>("ResultChest/result-poses");
        var icons = Resources.Load<Texture2D>("ResultChest/result-reward-icons");
        if (poses == null || icons == null) return null;

        if (panel.TryGetComponent<Image>(out var backdrop))
            backdrop.color = new Color32(12, 12, 22, 207);

        var area = Rect(panel.transform, "Result Layout", .035f, .035f, .965f, .965f);
        var aspect = area.gameObject.AddComponent<AspectRatioFitter>();
        aspect.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        aspect.aspectRatio = 764f / 436f;
        var view = area.gameObject.AddComponent<ResultRewardView>();
        TMP_FontAsset font = summary != null ? summary.font : null;

        view.rim = Fill(Rect(area, "Result Frame", .017f, .025f, .983f, .975f), Gold);
        var inner = Rect(view.rim.transform, "Result Background", 0, 0, 1, 1);
        inner.offsetMin = Vector2.one;
        inner.offsetMax = -Vector2.one;
        Fill(inner, new Color32(18, 17, 28, 215));

        view.accentBar = Fill(Rect(area, "Character Marker", .048f, .885f, .052f, .927f), Gold);
        view.character = Label(Rect(area, "Character Name", .066f, .866f, .30f, .94f),
            font, "", 20f, TextAlignmentOptions.MidlineLeft, Color.white, true);
        var portraitArea = Rect(area, "Character Pose Area", .046f, .135f, .455f, .79f);
        var portraitRect = Rect(portraitArea, "Character Pose", 0, 0, 1, 1);
        var fit = portraitRect.gameObject.AddComponent<AspectRatioFitter>();
        fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        fit.aspectRatio = 1f;
        view.portrait = Picture(portraitRect, poses, new Rect(0f, .5f, .5f, .5f));

        var reward = Rect(area, "Rewards", .507f, .198f, .947f, .674f);
        var border = Fill(reward, new Color32(105, 83, 86, 255));
        var rewardInner = Rect(border.transform, "Reward Panel", 0f, 0f, 1f, 1f);
        rewardInner.offsetMin = Vector2.one;
        rewardInner.offsetMax = -Vector2.one;
        Fill(rewardInner, new Color32(33, 31, 47, 255));
        view.title = Label(Rect(rewardInner, "Result", .06f, .72f, .94f, .95f),
            font, "", 32f, TextAlignmentOptions.MidlineLeft, Gold, true);
        Fill(Rect(rewardInner, "Reward Divider", .055f, .708f, .945f, .714f),
            new Color32(109, 85, 80, 255));

        view.cards = AddReward(rewardInner, font, icons, false);
        view.gold = AddReward(rewardInner, font, icons, true);
        view.chest = ResultRewardChest.Create(area.gameObject);

        var returnButton = summary != null ? summary.GetComponentInParent<Button>(true) : null;
        if (returnButton == null) returnButton = panel.GetComponentInChildren<Button>(true);
        if (summary != null) summary.enabled = false;
        if (returnButton != null) StyleReturnButton(returnButton, area, font);

        return view;
    }

    public void Show(string result, bool cleared, bool swordsman, int spiritCount, int matchGold)
    {
        var accent = cleared ? Gold : Lavender;
        rim.color = new Color(accent.r, accent.g, accent.b, .52f);
        accentBar.color = title.color = accent;
        character.text = swordsman ? "검사" : "마법사";
        title.text = cleared ? "Clear" : "Fail";
        cards.text = $"×{spiritCount:N0}";
        gold.text = $"+ {matchGold:N0}";
        portrait.uvRect = new Rect(cleared ? 0f : .5f, swordsman ? .5f : 0f, .5f, .5f);
        if (chest != null) chest.Play(cleared);
    }

    private static TMP_Text AddReward(RectTransform parent, TMP_FontAsset font, Texture2D icons, bool isGold)
    {
        float y = isGold ? .065f : .374f;
        var row = Rect(parent, isGold ? "Gold" : "Spirit Cards", .045f, y, .955f, y + .258f);
        Fill(row, isGold ? new Color32(54, 40, 34, 255) : new Color32(42, 34, 60, 255));

        var iconArea = Rect(row, "Icon Area", .023f, .06f, .186f, .94f);
        var icon = Rect(iconArea, "Icon", 0f, 0f, 1f, 1f);
        var fit = icon.gameObject.AddComponent<AspectRatioFitter>();
        fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        fit.aspectRatio = 1f;
        Picture(icon, icons, new Rect(isGold ? .5f : 0f, 0f, .5f, 1f));

        Label(Rect(row, "Name", .23f, .13f, .60f, .87f), font, isGold ? "획득 골드" : "정령 카드",
            19f, TextAlignmentOptions.MidlineLeft, new Color32(243, 234, 245, 255), false);
        return Label(Rect(row, "Amount", .60f, .12f, .94f, .88f), font, "",
            23f, TextAlignmentOptions.MidlineRight, isGold ? Gold : new Color32(234, 215, 255, 255), true);
    }

    private static void StyleReturnButton(Button button, RectTransform parent, TMP_FontAsset font)
    {
        var rect = (RectTransform)button.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = new Vector2(.397f, .065f);
        rect.anchorMax = new Vector2(.603f, .144f);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        rect.localScale = Vector3.one;

        if (button.targetGraphic is Image image)
        {
            image.sprite = null;
            image.color = new Color32(54, 44, 65, 255);
        }

        foreach (var label in button.GetComponentsInChildren<TMP_Text>(true))
            label.enabled = false;
        Label(Rect(rect, "Return Label", .04f, 0f, .96f, 1f), font,
            "로비로 이동하기", 18f, TextAlignmentOptions.Center, Color.white, true);
    }

    private static RectTransform Rect(Transform parent, string name, float x0, float y0, float x1, float y1)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = parent.gameObject.layer;
        var rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = new Vector2(x0, y0);
        rect.anchorMax = new Vector2(x1, y1);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return rect;
    }

    private static Image Fill(RectTransform rect, Color color)
    {
        var image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static RawImage Picture(RectTransform rect, Texture texture, Rect uv)
    {
        var image = rect.gameObject.AddComponent<RawImage>();
        image.texture = texture;
        image.uvRect = uv;
        image.raycastTarget = false;
        return image;
    }

    private static TMP_Text Label(RectTransform rect, TMP_FontAsset font, string text, float size,
        TextAlignmentOptions alignment, Color color, bool bold)
    {
        var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) label.font = font;
        label.text = text;
        label.alignment = alignment;
        label.color = color;
        label.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
        label.enableAutoSizing = true;
        label.fontSizeMin = 8f;
        label.fontSizeMax = size;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.raycastTarget = false;
        return label;
    }
}
