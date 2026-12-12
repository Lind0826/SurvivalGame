
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Lind.CapeHero;

[DisallowMultipleComponent]
[RequireComponent(typeof(RectTransform))]
public sealed class LobbyCharacterSeats : MonoBehaviour
{
    [Header("화염 술사 로비 이미지")]
    [SerializeField] private Sprite fireCasterPortrait;
    [SerializeField] private Sprite fireCasterSouthEast;
    [SerializeField] private Sprite fireCasterNorthWest;
    [SerializeField] private Sprite swordsmanSouthEast;
    [SerializeField] private Sprite swordsmanNorthWest;

    [Header("기본 캐릭터 방향 이미지")]
    [SerializeField] private Sprite southEastPortrait;
    [SerializeField] private Sprite northWestPortrait;

    [Header("참가자 영역 설정")]
    [SerializeField]
    private Vector2 areaMin =
        new Vector2(.32f, .36f);

    [SerializeField]
    private Vector2 areaMax =
        new Vector2(.60f, .80f);

    [Header("팀별 배치 설정")]
    [SerializeField]
    private Vector2 allyStart =
        new Vector2(.065f, .355f);

    [SerializeField]
    private Vector2 enemyStart =
        new Vector2(.205f, .115f);

    [SerializeField]
    private Vector2 seatSpacing =
        new Vector2(.18f, .075f);

    [SerializeField]
    private Vector2 seatSize =
        new Vector2(.20f, .40f);

    [Header("캐릭터 설정")]
    [SerializeField, Range(.5f, 2f)]
    private float characterScale = 1f;

    [SerializeField, Range(-.5f, .5f)]
    private float characterOffsetY = 0f;
    [Header("플레이어 검사 개별 위치 보정")]
    [SerializeField, Range(-.5f, .5f)] private float playerSwordsmanOffsetX = 0f;
    [SerializeField, Range(-.5f, .5f)] private float playerSwordsmanOffsetY = 0f;

    [Header("플레이어 화염술사 개별 위치 보정")]
    [SerializeField, Range(-.5f, .5f)] private float playerFireCasterOffsetX = 0f;
    [SerializeField, Range(-.5f, .5f)] private float playerFireCasterOffsetY = 0f;

    [Header("상대 팀 캐릭터 위치 보정")]
    [SerializeField, Range(-.5f, .5f)]
    private float enemyCharacterOffsetX = 0f;

    [SerializeField, Range(-.5f, .5f)]
    private float enemyCharacterOffsetY = 0f;

    [Header("상대 검사 개별 위치 보정")]
    [SerializeField, Range(-.5f, .5f)] private float enemySwordsmanOffsetX = 0f;
    [SerializeField, Range(-.5f, .5f)] private float enemySwordsmanOffsetY = 0f;

    [Header("상대 화염술사 개별 위치 보정")]
    [SerializeField, Range(-.5f, .5f)] private float enemyFireCasterOffsetX = 0f;
    [SerializeField, Range(-.5f, .5f)] private float enemyFireCasterOffsetY = 0f;

    [Header("팀별 발판 색상")]
    [SerializeField]
    private Color allyTileColor =
        new Color(.35f, .55f, .78f, 1f);

    [SerializeField]
    private Color enemyTileColor =
        new Color(.78f, .35f, .35f, 1f);

    [Header("발판 투명도")]
    [SerializeField, Range(0f, 1f)]
    private float tileOpacity = .63f;

    private const int Capacity = 8;

    private readonly string[] memberIds =
        new string[Capacity];

    private readonly Image[] portraits =
        new Image[Capacity];

    private readonly Image[] floors =
        new Image[Capacity];

    private readonly TMP_Text[] captions =
        new TMP_Text[Capacity];

    private readonly RectTransform[] seats =
        new RectTransform[Capacity];

    private readonly Image[] equipmentIcons = new Image[3];
    private RectTransform equipmentBehind;
    private RectTransform equipmentInFront;
    [SerializeField] private OrbitEquipmentDisplay playerOrbit;

    private RectTransform participantsArea;

    private Sprite cape;
    private Sprite capeSouthEast;
    private Sprite capeNorthWest;

    private Sprite marker;
    private Texture2D markerTexture;

    [Header("PvP 도플갱어")]
    [SerializeField] private Material doppelgangerMaterial;
    private int displayedBotCount = -1;

    private string localCharacter;
    private bool built;

    private void Awake()
    {
        Build();
    }

    private void OnEnable()
    {
        RefreshLocal();
        RefreshEnemies();
        RefreshLayout();
    }

    private void LateUpdate()
    {
        RefreshLocal();
        RefreshEnemies();
        AnimateBreathing();
        RefreshEquipmentOrbit();
    }

    private void AnimateBreathing()
    {
        for (int i = 0; i < portraits.Length; i++)
        {
            var portrait = portraits[i];
            if (portrait == null || !portrait.enabled) continue;

            Vector2 breath = CapeHeroFacing.BreathingScale(Time.time + i * .37f);
            portrait.rectTransform.localScale = new Vector3(
                characterScale * breath.x, characterScale * breath.y, 1f);
        }
    }

    private void RefreshEquipmentOrbit()
    {
        if (!built || portraits[0] == null) return;
        if (playerOrbit == null)
            playerOrbit = FindFirstObjectByType<PlayerController>()?.GetComponent<OrbitEquipmentDisplay>();

        var portrait = portraits[0];
        var portraitRect = portrait.rectTransform;
        Rect bounds = portraitRect.rect;
        var size = bounds.size;
        for (int i = 0; i < equipmentIcons.Length; i++)
        {
            Image icon = equipmentIcons[i];
            if (!portrait.enabled || playerOrbit == null ||
                !playerOrbit.TryGetSlotVisual((EquipmentSlotType)i, out var item, out var direction))
            {
                icon.enabled = false;
                continue;
            }

            float depth = Mathf.InverseLerp(1f, -1f, direction.y);
            float width = Mathf.Min(size.y * .25f, Mathf.Clamp(size.x * .39f, 19f, 45f));
            width *= Mathf.Lerp(.86f, 1f, depth) * portraitRect.localScale.x;
            var layer = direction.y > 0f ? equipmentBehind : equipmentInFront;
            if (icon.transform.parent != layer)
                icon.transform.SetParent(layer, false);
            var portraitPosition = new Vector3(
                bounds.center.x + direction.x * size.x * .43f,
                bounds.yMin + size.y * (.38f + direction.y * .16f), 0f);
            Vector3 position = layer.InverseTransformPoint(portraitRect.TransformPoint(portraitPosition));
            icon.sprite = item.sprite;
            icon.color = item.color;
            icon.rectTransform.localPosition = position;
            icon.rectTransform.sizeDelta = Vector2.one * width;
            icon.enabled = true;
        }
    }

    // Play 모드에서 Inspector 변경 시
    // 배치 설정을 즉시 반영
    private void OnValidate()
    {
        if (Application.isPlaying && built)
        {
            RefreshLayout();
        }
    }

    private void RefreshLocal()
    {
        var flow = GameFlowManager.Instance;

        if (!built || flow == null ||
            flow.selectedCharacter == localCharacter)
            return;

        localCharacter = flow.selectedCharacter;

        Show(0, "나", localCharacter, null);
        RefreshLayout();
    }

    private void RefreshEnemies()
    {
        var flow = GameFlowManager.Instance;
        if (!built || flow == null) return;

        int count = flow.currentState == GameFlowManager.FlowState.Room &&
                    flow.selectedMode == GameFlowManager.GameMode.PvPBot
            ? Mathf.Clamp(flow.botCount, 1, GameFlowManager.MaxBotCount)
            : 0;

        if (count == displayedBotCount) return;
        displayedBotCount = count;

        for (int i = 0; i < 4; i++)
        {
            int seat = i + 4;
            if (!string.IsNullOrEmpty(memberIds[seat])) continue;
            if (i < count)
            {
                string character = i % 2 == 0
                    ? GameFlowManager.SwordsmanName
                    : GameFlowManager.FireCasterName;
                Show(seat, "", character, null);
                portraits[seat].material = doppelgangerMaterial;
            }
            else
            {
                portraits[seat].enabled = false;
                portraits[seat].material = null;
                captions[seat].text = "";
            }
        }
    }

    // 기존 참가자 등록 기능
    public bool SetGuest(
        string memberId,
        string displayName,
        string character,
        Sprite portrait = null)
    {
        if (string.IsNullOrWhiteSpace(memberId))
            return false;

        Build();

        int seat = System.Array.IndexOf(
            memberIds, memberId, 1);

        if (seat < 0)
        {
            seat = System.Array.IndexOf(
                memberIds, null, 1);
        }

        if (seat < 0)
            return false;

        memberIds[seat] = memberId;

        Show(seat, displayName, character, portrait);

        return true;
    }

    // 기존 참가자 제거 기능
    public void RemoveGuest(string memberId)
    {
        if (string.IsNullOrEmpty(memberId))
            return;

        int seat = System.Array.IndexOf(
            memberIds, memberId, 1);

        if (seat < 0)
            return;

        memberIds[seat] = null;
        portraits[seat].enabled = false;
        captions[seat].text = "";
    }

    // 팀에 따라 캐릭터 방향 결정
    private void Show(
        int seat,
        string player,
        string character,
        Sprite custom)
    {
        bool isAlly = seat < 4;
        bool fire = character == GameFlowManager.FireCasterName || character == "화염 술사";

        Sprite selectedSprite = isAlly
            ? capeSouthEast
            : capeNorthWest;

        if (selectedSprite == null)
            selectedSprite = cape;

        if (fire)
        {
            Sprite fireDirection = isAlly
                ? fireCasterSouthEast
                : fireCasterNorthWest;

            if (fireDirection != null)
            {
                selectedSprite = fireDirection;
            }
            else if (fireCasterPortrait != null)
            {
                selectedSprite = fireCasterPortrait;
            }
        }

        if (character == GameFlowManager.SwordsmanName)
        {
            var swordsman = isAlly ? swordsmanSouthEast : swordsmanNorthWest;
            if (swordsman != null) selectedSprite = swordsman;
        }

        if (custom != null)
            selectedSprite = custom;

        var image = portraits[seat];

        image.material = null;
        image.sprite = selectedSprite;

        image.color = Color.white;

        image.enabled = image.sprite != null;

        captions[seat].text = "";
    }

    private static RectTransform Rect(
        string title,
        Transform parent,
        Vector2 min,
        Vector2 max)
    {
        var rect = (RectTransform)new GameObject(
            title, typeof(RectTransform)).transform;

        rect.SetParent(parent, false);

        SetRect(rect, min, max);

        return rect;
    }

    private static void SetRect(
        RectTransform rect,
        Vector2 min,
        Vector2 max)
    {
        rect.anchorMin = min;
        rect.anchorMax = max;

        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private void Build()
    {
        if (built)
            return;

        foreach (var view in
            Resources.LoadAll<Sprite>("LindCapeHero/Views"))
        {
            if (view.name == "South")
                cape = view;

            if (view.name == "SouthEast" ||
                view.name == "Southeast" ||
                view.name == "South-East" ||
                view.name == "SE")
            {
                capeSouthEast = view;
            }

            if (view.name == "NorthWest" ||
                view.name == "Northwest" ||
                view.name == "North-West" ||
                view.name == "NW")
            {
                capeNorthWest = view;
            }
        }

        if (southEastPortrait != null)
            capeSouthEast = southEastPortrait;

        if (northWestPortrait != null)
            capeNorthWest = northWestPortrait;

        MakeMarker();

        var reference = transform
            .Find("RoomSelectionText")
            ?.GetComponent<TMP_Text>();

        participantsArea = Rect(
            "LobbyParticipantsPanel",
            transform,
            areaMin,
            areaMax);

        for (int i = 0; i < Capacity; i++)
        {
            var slot = Rect(
                "Seat_" + (i + 1),
                participantsArea,
                Vector2.zero,
                seatSize);

            seats[i] = slot;

            // 사각형 바닥 타일
            var floor = Rect(
                "Ground",
                slot,
                new Vector2(.02f, .14f),
                new Vector2(.98f, .40f))
                .gameObject.AddComponent<Image>();

            floor.sprite = marker;
            floor.raycastTarget = false;

            floors[i] = floor;

            // 캐릭터 이미지
            var figure = Rect(
                "Character",
                slot,
                new Vector2(.03f, .28f),
                new Vector2(.97f, 1.08f))
                .gameObject.AddComponent<Image>();

            figure.preserveAspect = true;
            figure.raycastTarget = false;
            figure.enabled = false;

            figure.rectTransform.pivot =
                new Vector2(.5f, 0f);

            portraits[i] = figure;

            if (i == 0)
            {
                equipmentBehind = Rect("EquipmentBehind", slot, Vector2.zero, Vector2.one);
                equipmentBehind.SetSiblingIndex(figure.transform.GetSiblingIndex());
                equipmentInFront = Rect("EquipmentInFront", slot, Vector2.zero, Vector2.one);
                for (int item = 0; item < equipmentIcons.Length; item++)
                    equipmentIcons[item] = OrbitImage("EquipmentOrbit_" + item, equipmentInFront);
            }

            // 참가자 이름
            var label = Rect(
                "Name",
                slot,
                new Vector2(0f, -.04f),
                new Vector2(1f, .15f))
                .gameObject
                .AddComponent<TextMeshProUGUI>();

            if (reference != null &&
                reference.font != null)
            {
                label.font = reference.font;
            }

            label.alignment =
                TextAlignmentOptions.Center;

            label.enableAutoSizing = true;
            label.fontSizeMin = 10;
            label.fontSizeMax = 22;

            label.richText = false;

            label.textWrappingMode =
                TextWrappingModes.NoWrap;

            label.overflowMode =
                TextOverflowModes.Ellipsis;

            label.raycastTarget = false;
            label.text = "";

            captions[i] = label;
        }

        built = true;

        RefreshLayout();
    }

    private static Image OrbitImage(string name, RectTransform parent)
    {
        var anchor = new Vector2(.5f, .5f);
        var rect = Rect(name, parent, anchor, anchor);
        var image = rect.gameObject.AddComponent<Image>();
        image.preserveAspect = true;
        image.raycastTarget = false;
        image.enabled = false;
        return image;
    }

    // Inspector 설정을 실제 로비 배치에 적용
    public void RefreshLayout()
    {
        if (!built || participantsArea == null)
            return;

        SetRect(
            participantsArea,
            areaMin,
            areaMax);

        for (int i = 0; i < Capacity; i++)
        {
            bool isAlly = i < 4;
            int index = i % 4;

            Vector2 start = isAlly
                ? allyStart
                : enemyStart;

            Vector2 position =
                start + seatSpacing * index;

            SetRect(
                seats[i],
                position,
                position + seatSize);

            // 발판 색상 및 투명도
            Color floorColor = isAlly
                ? allyTileColor
                : enemyTileColor;

            floorColor.a *= tileOpacity;

            floors[i].color = floorColor;

            // 캐릭터 크기 및 높이
            var figure = portraits[i].rectTransform;

            // 상대 팀 전용 위치 보정
            float offsetX = isAlly ? 0f : enemyCharacterOffsetX;
            float offsetY = characterOffsetY +
                (isAlly ? 0f : enemyCharacterOffsetY);

            // 내 캐릭터만 직업별 위치 보정
            if (i == 0)
            {
                bool isSwordsman = localCharacter == GameFlowManager.SwordsmanName;
                offsetX += isSwordsman ? playerSwordsmanOffsetX : playerFireCasterOffsetX;
                offsetY += isSwordsman ? playerSwordsmanOffsetY : playerFireCasterOffsetY;
            }

            // 도플갱어 좌석 순서: 검사, 화염술사, 검사, 화염술사
            if (!isAlly && string.IsNullOrEmpty(memberIds[i]))
            {
                bool isSwordsman = index % 2 == 0;
                offsetX += isSwordsman ? enemySwordsmanOffsetX : enemyFireCasterOffsetX;
                offsetY += isSwordsman ? enemySwordsmanOffsetY : enemyFireCasterOffsetY;
            }

            SetRect(
                figure,
                new Vector2(
                    .03f + offsetX,
                    .28f + offsetY),
                new Vector2(
                    .97f + offsetX,
                    1.08f + offsetY));

            figure.localScale = new Vector3(
                characterScale,
                characterScale,
                1f);
        }

        // 화면 아래쪽 캐릭터를 앞에 표시
        var sortedSeats =
            (RectTransform[])seats.Clone();

        System.Array.Sort(
            sortedSeats,
            (a, b) =>
                b.anchorMin.y.CompareTo(a.anchorMin.y));

        foreach (var seat in sortedSeats)
        {
            seat.SetAsLastSibling();
        }
    }

    // 마름모 형태의 입체 사각 타일 생성
    private void MakeMarker()
    {
        const int width = 192;
        const int height = 112;

        markerTexture = new Texture2D(
            width,
            height,
            TextureFormat.RGBA32,
            false);

        markerTexture.wrapMode =
            TextureWrapMode.Clamp;

        markerTexture.filterMode =
            FilterMode.Bilinear;

        var pixels = new Color32[width * height];

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                float px = (x + .5f) / width;
                float py = (y + .5f) / height;

                float dx =
                    Mathf.Abs(px - .5f) / .48f;

                float top =
                    .60f + .35f * (1f - dx);

                float middle =
                    .60f - .35f * (1f - dx);

                float bottom = middle - .13f;

                Color c = Color.clear;

                if (dx <= 1f)
                {
                    // 타일 윗면
                    if (py >= middle && py <= top)
                    {
                        float distance =
                            Mathf.Abs(px - .5f) / .48f +
                            Mathf.Abs(py - .60f) / .35f;

                        if (distance > .91f)
                        {
                            c = new Color(
                                1f, 1f, 1f, .95f);
                        }
                        else
                        {
                            float shade =
                                Mathf.Lerp(.66f, .95f, py);

                            c = new Color(
                                shade, shade, shade, .80f);
                        }
                    }
                    // 타일 옆면
                    else if (py >= bottom && py < middle)
                    {
                        float shade =
                            px < .5f ? .48f : .32f;

                        c = new Color(
                            shade, shade, shade, .95f);
                    }
                }

                pixels[y * width + x] = c;
            }
        }

        markerTexture.SetPixels32(pixels);
        markerTexture.Apply(false, true);

        marker = Sprite.Create(
            markerTexture,
            new Rect(0, 0, width, height),
            Vector2.one * .5f);
    }

    private void OnDestroy()
    {
        if (marker != null)
            Destroy(marker);

        if (markerTexture != null)
            Destroy(markerTexture);
    }
}
