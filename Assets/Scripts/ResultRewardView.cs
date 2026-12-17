using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class ResultRewardView : MonoBehaviour
{
    private static readonly Color Gold = new Color32(237, 198, 124, 255);
    private static readonly Color Lavender = new Color32(195, 179, 222, 255);
    private RawImage portrait;
    private Image rim, accentBar;
    private TMP_Text character, title, gold;
    private RectTransform rewards, row;
    private readonly Image[] faces = new Image[4], glows = new Image[4];
    private readonly TMP_Text[] captions = new TMP_Text[4];
    private readonly Sprite[] fronts = new Sprite[4];
    private Sprite back;
    private int count;
    private float startTime;
    private bool revealing;
    private const float Duration = .8f;
    private static readonly Color[] Tints =
    {
        new Color32(255, 152, 122, 255), new Color32(139, 202, 255, 255),
        new Color32(244, 207, 123, 255), new Color32(134, 229, 188, 255)
    };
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
        view.rewards = reward;
        var border = Fill(reward, new Color32(105, 83, 86, 255));
        var rewardInner = Rect(border.transform, "Reward Panel", 0f, 0f, 1f, 1f);
        rewardInner.offsetMin = Vector2.one;
        rewardInner.offsetMax = -Vector2.one;
        Fill(rewardInner, new Color32(33, 31, 47, 255));
        view.title = Label(Rect(rewardInner, "Result", .06f, .805f, .94f, .99f),
            font, "", 32f, TextAlignmentOptions.MidlineLeft, Gold, true);
        Fill(Rect(rewardInner, "Reward Divider", .055f, .8f, .945f, .806f),
            new Color32(109, 85, 80, 255));

        view.row = Rect(rewardInner, "Spirit Rewards", .035f, .165f, .965f, .78f);
        var flashArt = Resources.Load<Sprite>("SpiritCards/Spirit_Flash");
        for (int i = 0; i < 4; i++)
        {
            var cell = Rect(view.row, $"Reward {i}", 0, 0, 1, 1);
            view.glows[i] = Fill(Rect(cell, "Glow", -.045f, .12f, 1.045f, 1.08f), Color.clear);
            view.glows[i].sprite = flashArt;
            view.glows[i].enabled = flashArt != null;
            view.faces[i] = Fill(Rect(cell, "Card", .11f, .21f, .89f, .99f), Color.white);
            view.faces[i].preserveAspect = true;
            view.captions[i] = Label(Rect(cell, "Name and count", 0, 0, 1, .215f),
                font, "", 20, TextAlignmentOptions.Center, Color.white, true);
        }
        view.gold = AddGold(rewardInner, font, icons);
        view.chest = ResultRewardChest.Create(area.gameObject);

        var returnButton = summary != null ? summary.GetComponentInParent<Button>(true) : null;
        if (returnButton == null) returnButton = panel.GetComponentInChildren<Button>(true);
        if (summary != null) summary.enabled = false;
        if (returnButton != null) StyleReturnButton(returnButton, area, font);

        return view;
    }

    public void Show(string result, bool cleared, bool swordsman, int[] amounts, int matchGold)
    {
        var accent = cleared ? Gold : Lavender;
        rim.color = new Color(accent.r, accent.g, accent.b, .52f);
        accentBar.color = title.color = accent;
        character.text = swordsman ? "검사" : "마법사";
        title.text = cleared ? "Clear" : "Fail";
        SetCards(amounts);
        gold.text = $"+ {matchGold:N0}";
        portrait.uvRect = new Rect(cleared ? 0f : .5f, swordsman ? .5f : 0f, .5f, .5f);
        if (chest != null) chest.Play(cleared);
        startTime = Time.unscaledTime + (chest != null ? chest.CardRevealDelay(cleared) : .4f);
        revealing = count > 0;
        DrawCards(-1);
    }

    private void SetCards(int[] amounts)
    {
        count = 0;
        var manager = SpiritRewardManager.Instance;
        back = manager != null ? manager.CardBack : null;
        for (int i = 0; i < SpiritRewardManager.DisplayOrder.Length; i++)
        {
            var element = SpiritRewardManager.DisplayOrder[i];
            if (amounts == null || amounts[(int)element] <= 0) continue;
            fronts[count] = manager != null ? manager.GetArt(element, false) : null;
            captions[count].text = $"{SpiritRewardManager.GetName(element)} 정령\n×{amounts[(int)element]:N0}";
            captions[count].color = Tints[i];
            count++;
        }

        row.gameObject.SetActive(count > 0);
        rewards.anchorMin = new Vector2(.507f, count > 0 ? .19f : .34f);
        rewards.anchorMax = new Vector2(.947f, count > 0 ? .735f : .665f);
        gold.transform.parent.GetComponent<RectTransform>().anchorMax =
            new Vector2(.955f, count > 0 ? .15f : .63f);
        for (int i = 0; i < faces.Length; i++)
        {
            var cell = (RectTransform)faces[i].transform.parent;
            cell.gameObject.SetActive(i < count);
            float x = .5f + (i - count * .5f) * .25f;
            cell.anchorMin = new Vector2(x, 0);
            cell.anchorMax = new Vector2(x + .25f, 1);
        }
    }

    private void Update()
    {
        if (!revealing) return;
        float elapsed = Time.unscaledTime - startTime;
        if (elapsed < 0) return;
        DrawCards(elapsed);
        revealing = elapsed < count * Duration;
    }

    private void OnDisable()
    {
        if (revealing) DrawCards(count * Duration);
        revealing = false;
    }

    private void DrawCards(float elapsed)
    {
        for (int i = 0; i < count; i++)
        {
            float t = Mathf.Clamp01(elapsed / Duration - i);
            if (t >= .9999f) t = 1;
            float turn = Mathf.Cos(Mathf.SmoothStep(0, 3 * Mathf.PI, t));
            float lift = Mathf.Sin(t * Mathf.PI);
            var face = faces[i];
            face.sprite = turn > 0 ? back : fronts[i];
            face.enabled = face.sprite != null;
            face.rectTransform.localScale = new Vector3(Mathf.Max(.015f, Mathf.Abs(turn)), 1, 1) * (1 + .12f * lift);
            face.rectTransform.anchoredPosition = Vector2.up * (row.rect.height * .09f * lift);
            captions[i].enabled = t >= .9f;
            float flash = Mathf.Clamp01(1 - Mathf.Abs(t - .88f) / .12f);
            var tint = captions[i].color;
            tint.a = flash * .95f;
            glows[i].color = tint;
            glows[i].rectTransform.localScale = Vector3.one * (1 + .09f * flash);
        }
    }

    private static TMP_Text AddGold(RectTransform parent, TMP_FontAsset font, Texture icons)
    {
        var row = Rect(parent, "Gold", .045f, .025f, .955f, .15f);
        Fill(row, new Color32(54, 40, 34, 255));
        var iconArea = Rect(row, "Icon Area", .023f, .06f, .186f, .94f);
        var icon = Rect(iconArea, "Icon", 0f, 0f, 1f, 1f);
        var fit = icon.gameObject.AddComponent<AspectRatioFitter>();
        fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        fit.aspectRatio = 1f;
        Picture(icon, icons, new Rect(.5f, 0, .5f, 1));
        Label(Rect(row, "Name", .2f, .04f, .6f, .96f), font, "획득 골드",
            22, TextAlignmentOptions.MidlineLeft, Color.white, false);
        return Label(Rect(row, "Amount", .6f, .04f, .94f, .96f), font, "",
            24, TextAlignmentOptions.MidlineRight, Gold, true);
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
