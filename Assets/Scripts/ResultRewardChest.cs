using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(RawImage))]
public sealed class ResultRewardChest : MonoBehaviour
{
    private const int Columns = 10;
    private const int Rows = 14;
    private const float FramesPerSecond = 30f;
    private const int LastFrame = Columns * Rows - 1;
    private const int RevealFrame = 100;
    private const int InterruptedFrame = 22;
    private RawImage image;
    private float startedAt;
    private int frame = -1;
    private bool cleared;
    private bool playing;

    public static ResultRewardChest Create(GameObject panel)
    {
        Texture2D sheet = Resources.Load<Texture2D>("ResultChest/chest-open");
        if (sheet == null || sheet.width != 1760 || sheet.height != 1568) return null;

        var view = new GameObject("Reward Chest", typeof(RectTransform), typeof(RawImage),
            typeof(AspectRatioFitter), typeof(ResultRewardChest));
        view.layer = panel.layer;
        var rect = (RectTransform)view.transform;
        rect.SetParent(panel.transform, false);
        rect.anchorMin = new Vector2(.45f, .67f);
        rect.anchorMax = new Vector2(.45f, 1.04f);
        rect.offsetMin = rect.offsetMax = Vector2.zero;

        var aspect = view.GetComponent<AspectRatioFitter>();
        aspect.aspectMode = AspectRatioFitter.AspectMode.HeightControlsWidth;
        aspect.aspectRatio = 176f / 112f;

        var chest = view.GetComponent<ResultRewardChest>();
        chest.image = view.GetComponent<RawImage>();
        chest.image.texture = sheet;
        chest.image.raycastTarget = false;
        chest.ShowFrame(0);
        return chest;
    }

    public float CardRevealDelay(bool success) =>
        (success ? RevealFrame : 2 * InterruptedFrame) / FramesPerSecond;

    public void Play(bool success)
    {
        cleared = success;
        startedAt = Time.unscaledTime;
        playing = true;
        ShowFrame(0);
    }

    private void Update()
    {
        if (!playing) return;
        int elapsed = Mathf.FloorToInt((Time.unscaledTime - startedAt) * FramesPerSecond);
        int finish = cleared ? LastFrame : 2 * InterruptedFrame;
        if (elapsed >= finish)
        {
            ShowFrame(cleared ? LastFrame : 0);
            playing = false;
            return;
        }

        ShowFrame(cleared || elapsed <= InterruptedFrame ? elapsed : finish - elapsed);
    }

    private void ShowFrame(int next)
    {
        if (frame == next) return;
        frame = next;
        const float width = 1f / Columns;
        const float height = 1f / Rows;
        image.uvRect = new Rect(next % Columns * width, (Rows - 1 - next / Columns) * height, width, height);
    }

    private void OnDisable()
    {
        playing = false;
    }
}
