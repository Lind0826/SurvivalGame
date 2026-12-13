using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// 보호막 표면에 붙어 흐르는 바람 줄기. 보호막이 꺼지면 같은 프레임에 함께 꺼집니다.
public class DashWindEffect : MonoBehaviour
{
    [Header("보호막 (가장 중요)")]
    [Tooltip("캐릭터를 덮는 막 오브젝트를 끌어다 놓으세요")]
    public GameObject shield;
    [Tooltip("막이 실행 중에 생성된다면 그 오브젝트 이름을 적으세요")]
    public string shieldName = "";

    [Header("발동: 달리는 동안만 (관성 속도는 무시)")]
    [Tooltip("켜면 키 대신 SetDashing()으로 켜고 끕니다")]
    public bool useScript = false;
#if ENABLE_INPUT_SYSTEM
    public Key runKey = Key.LeftShift;
    bool KeyHeld() { return Keyboard.current != null && Keyboard.current[runKey].isPressed; }
    bool MoveHeld()
    {
        var k = Keyboard.current;
        if (k == null) return false;
        return k.wKey.isPressed || k.aKey.isPressed || k.sKey.isPressed || k.dKey.isPressed ||
               k.upArrowKey.isPressed || k.leftArrowKey.isPressed ||
               k.downArrowKey.isPressed || k.rightArrowKey.isPressed;
    }
#else
    public KeyCode runKey = KeyCode.LeftShift;
    bool KeyHeld() { return Input.GetKey(runKey); }
    bool MoveHeld()
    {
        return Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.A) ||
               Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.D) ||
               Input.GetKey(KeyCode.UpArrow) || Input.GetKey(KeyCode.LeftArrow) ||
               Input.GetKey(KeyCode.DownArrow) || Input.GetKey(KeyCode.RightArrow);
    }
#endif
    public bool hideShieldToo = true;   // 달리기를 떼면 보호막도 함께 숨김

    [Header("모양")]
    public Material effectMaterial;
    public int lineCount = 16;          // 동시에 흐르는 선 (플레이 전에 변경)
    [Range(0.5f, 1f)] public float fit = 0.88f;       // 막 안쪽에 맞추는 비율
    public float shapeSize = 1.1f;                      // V 껍질 전체 크기
    [Range(0.5f, 0.9f)] public float spread = 0.8f;     // V가 벌어지는 정도
    [Range(1f, 4f)] public float bulge = 2.7f;          // 옆 볼록함 (1이면 직선 V)
    [Range(0f, 1f)] public float shellAlpha = 0.75f;    // 반투명 바람 껍질 진하기
    public bool replaceShieldImage = true;              // 둥근 막 그림 대신 V 껍질 사용
    public float lineWidth = 0.14f;     // 굵기 (반지름의 배수)
    public float flowSpeed = 2.5f;      // 초당 흐르는 횟수
    public Vector2 centerOffset;        // 막과 어긋나면 위치 보정
    public Color coreColor = Color.white;
    public Color glowColor = new Color32(0x6F, 0xD8, 0xFF, 0xFF);
    public Color accentColor = new Color32(0xFF, 0xE0, 0x7A, 0xFF);

    const int Points = 24;

    class Streak
    {
        public LineRenderer glow, core;
        public float offset, start, length, shade, age, life;
        public Color tint;
    }

    Streak[] streaks;
    Mesh shellMesh;
    MeshRenderer shell;

    Transform root;
    Material material;
    SpriteRenderer body;
    Vector3 lastPos, velocity;
    Vector2 dir = Vector2.right;
    bool manualDashing, usedShield;

    public void SetDashing(bool value) { manualDashing = value; }
    public void SetShield(GameObject value) { shield = value; }

    void Awake()
    {
        body = GetComponentInChildren<SpriteRenderer>();
        material = effectMaterial != null ? effectMaterial : new Material(Shader.Find("Sprites/Default"));
        root = new GameObject(name + "_WindFX").transform;

        streaks = new Streak[lineCount];
        for (int i = 0; i < lineCount; i++)
        {
            var s = new Streak { glow = NewLine(1), core = NewLine(2) };
            s.tint = i % 4 == 1 ? accentColor : glowColor;
            Respawn(s);
            s.age = Random.value * s.life;   // 처음부터 엇갈리게
            streaks[i] = s;
        }
        CreateShell();
        Show(false);
    }

    // 막 안의 새로운 위치를 무작위로 고름
    void Respawn(Streak s)
    {
        s.offset = Random.Range(-0.75f, 0.75f);   // V 안에서의 좌우 위치
        s.start = Random.Range(0.2f, 0.55f);      // 앞 꼭짓점에 모이지 않게 뒤에서 시작
        s.length = Random.Range(0.3f, 0.6f);
        s.shade = Random.Range(0.45f, 1f);        // 밝기 차이로 입체감
        s.life = Random.Range(0.7f, 1.3f) / flowSpeed;
        s.age = 0f;
    }

    void OnEnable() { lastPos = transform.position; velocity = Vector3.zero; }
    void OnDisable() { manualDashing = false; HideShield(false); Show(false); }
    void OnDestroy() { if (root != null) Destroy(root.gameObject); }

    void LateUpdate()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        Vector3 delta = transform.position - lastPos;
        lastPos = transform.position;
        if (delta.magnitude > 3f) delta = Vector3.zero;
        velocity = Vector3.Lerp(velocity, delta / dt, 1f - Mathf.Exp(-20f * dt));
        if (velocity.sqrMagnitude > 0.04f) dir = ((Vector2)velocity).normalized;

        if (shield == null && shieldName != "") shield = GameObject.Find(shieldName);
        if (shield != null) usedShield = true;

        bool running = useScript ? manualDashing : KeyHeld() && MoveHeld();
        if (hideShieldToo || replaceShieldImage) HideShield(!running || replaceShieldImage);
        if (!running) { Show(false); return; }

        Vector3 center;
        float radius, alpha;
        if (usedShield || shieldName != "")
        {
            // 달리는 중이라도 막이 꺼지면 함께 꺼짐
            if (!ReadShield(out center, out radius, out alpha)) { Show(false); return; }
        }
        else
        {
            center = body != null ? body.bounds.center : transform.position;
            radius = body != null ? body.bounds.extents.y * 1.3f : 0.7f;
            alpha = 1f;
        }

        Show(true);
        center += (Vector3)centerOffset;
        radius *= fit * shapeSize;
        Vector3 forward = dir;
        Vector3 side = new Vector3(-dir.y, dir.x, 0f);
        float inner = radius * (1f - lineWidth * 0.5f);   // 굵기까지 막 안에 들어오게

        DrawShell(center, forward, side, inner, alpha);

        foreach (Streak s in streaks)
        {
            s.age += dt;
            if (s.age >= s.life) Respawn(s);
            float t = s.age / s.life;

            // 시작 위치에서 생겨 뒤로 흐름
            float head = Mathf.Lerp(s.start, 1f + s.length, t);
            float from = Mathf.Clamp(head - s.length, s.start, 1f);
            float to = Mathf.Min(head, 1f);
            SetCurve(s.glow, s.offset, from, to, center, forward, side, inner);
            SetCurve(s.core, s.offset, from, to, center, forward, side, inner);

            float a = Mathf.Sin(t * Mathf.PI) * s.shade * alpha;
            Paint(s.glow, s.tint, a * 0.7f, radius * lineWidth, 0.2f);
            Paint(s.core, Color.Lerp(coreColor, s.tint, 0.15f), a, radius * lineWidth * 0.45f, 0.4f);
        }
    }

    // V 곡선 윤곽 (u: 0=앞 꼭짓점, 1=뒤)
    static float ShapeX(float u) { return Mathf.Lerp(0.98f, -0.55f, u); }
    float ShapeY(float u) { return spread * (1f - Mathf.Pow(1f - u, bulge)); }   // 앞끝은 뾰족, 옆은 볼록

    const int Cols = 24;
    static readonly float[] Rows = { -1.22f, -1f, -0.65f, 0f, 0.65f, 1f, 1.22f };
    static readonly float[] RowAlpha = { 0f, 0.85f, 0.35f, 0.1f, 0.35f, 0.85f, 0f };

    void CreateShell()
    {
        var go = new GameObject("shell");
        go.transform.SetParent(root, false);
        shellMesh = new Mesh();
        go.AddComponent<MeshFilter>().sharedMesh = shellMesh;
        shell = go.AddComponent<MeshRenderer>();
        shell.sharedMaterial = material;
        if (body != null)
        {
            shell.sortingLayerID = body.sortingLayerID;
            shell.sortingOrder = body.sortingOrder + 10;
        }

        var tris = new int[(Cols - 1) * (Rows.Length - 1) * 6];
        int t = 0;
        for (int c = 0; c < Cols - 1; c++)
            for (int r = 0; r < Rows.Length - 1; r++)
            {
                int a = c * Rows.Length + r, b = a + Rows.Length;
                tris[t++] = a; tris[t++] = b; tris[t++] = a + 1;
                tris[t++] = a + 1; tris[t++] = b; tris[t++] = b + 1;
            }
        shellMesh.vertices = new Vector3[Cols * Rows.Length];
        shellMesh.triangles = tris;
    }

    // 원작처럼 가장자리가 밝고 일렁이며 뒤로 사라지는 껍질
    void DrawShell(Vector3 center, Vector3 forward, Vector3 side, float radius, float alpha)
    {
        var verts = new Vector3[Cols * Rows.Length];
        var colors = new Color[verts.Length];
        for (int c = 0; c < Cols; c++)
        {
            float u = c / (Cols - 1f);
            float fade = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.55f, 1f, u));
            for (int r = 0; r < Rows.Length; r++)
            {
                float row = Rows[r];
                float x = ShapeX(u), y = ShapeY(u) * row;
                if (Mathf.Abs(row) > 1f)    // 바깥 번짐: 불규칙하게 일렁임
                {
                    float n = Mathf.PerlinNoise(u * 7f - Time.time * 9f, row * 3f);
                    x += 0.08f * (1f - u);
                    y += Mathf.Sign(row) * (n - 0.4f) * 0.18f * u;
                }
                int i = c * Rows.Length + r;
                verts[i] = center + (forward * x + side * y) * radius;
                Color col = Color.Lerp(glowColor, coreColor, Mathf.Abs(row) == 1f ? 0.75f : 0.25f);
                col.a = RowAlpha[r] * fade * shellAlpha * alpha;
                colors[i] = col;
            }
        }
        shellMesh.vertices = verts;
        shellMesh.colors = colors;
        shellMesh.RecalculateBounds();
    }

    // V 곡선을 따라가는 선 (from/to: 0=앞 꼭짓점, 1=뒤). 막 원 안쪽
    void SetCurve(LineRenderer line, float offset, float from, float to,
                  Vector3 center, Vector3 forward, Vector3 side, float radius)
    {
        for (int p = 0; p < Points; p++)
        {
            float u = Mathf.Lerp(from, to, p / (Points - 1f));
            line.SetPosition(p, center + (forward * ShapeX(u) + side * (offset * ShapeY(u))) * radius);
        }
    }

    // 막의 동작은 건드리지 않고 화면 표시만 끔
    void HideShield(bool hide)
    {
        if (shield == null) return;
        foreach (Renderer r in shield.GetComponentsInChildren<Renderer>(true))
            if (r != body) r.forceRenderingOff = hide;
    }

    // 막이 실제로 보이는지, 위치와 크기, 투명도를 읽음
    bool ReadShield(out Vector3 center, out float radius, out float alpha)
    {
        center = Vector3.zero;
        radius = 0f;
        alpha = 0f;
        if (shield == null || !shield.activeInHierarchy) return false;

        Bounds bounds = new Bounds();
        bool found = false;
        foreach (Renderer r in shield.GetComponentsInChildren<Renderer>())
        {
            if (!r.enabled) continue;
            float a = 1f;
            var sprite = r as SpriteRenderer;
            if (sprite != null) a = sprite.color.a;
            var particle = r.GetComponent<ParticleSystem>();
            if (particle != null && particle.particleCount == 0) continue;
            if (a < 0.02f) continue;

            if (!found) { bounds = r.bounds; found = true; }
            else bounds.Encapsulate(r.bounds);
            alpha = Mathf.Max(alpha, a);
        }
        if (!found) return false;

        center = bounds.center;
        radius = Mathf.Min(bounds.extents.x, bounds.extents.y);
        alpha = Mathf.Clamp01(alpha * 2f);      // 반투명 막이어도 줄기는 선명하게
        return true;
    }

    LineRenderer NewLine(int order)
    {
        var go = new GameObject("streak");
        go.transform.SetParent(root, false);
        var line = go.AddComponent<LineRenderer>();
        line.sharedMaterial = material;
        line.useWorldSpace = true;
        line.positionCount = Points;
        line.numCapVertices = 2;
        line.widthCurve = new AnimationCurve(
            new Keyframe(0f, 0.1f), new Keyframe(0.4f, 1f), new Keyframe(1f, 0f));
        if (body != null)
        {
            line.sortingLayerID = body.sortingLayerID;
            line.sortingOrder = body.sortingOrder + 10 + order;
        }
        return line;
    }

    static void Paint(LineRenderer line, Color color, float alpha, float w, float endRatio)
    {
        line.widthMultiplier = w;
        line.startColor = new Color(color.r, color.g, color.b, alpha);
        line.endColor = new Color(color.r, color.g, color.b, alpha * endRatio);
    }

    void Show(bool visible)
    {
        if (streaks == null) return;
        if (shell != null) shell.enabled = visible;
        foreach (Streak s in streaks)
        {
            if (s.glow != null) s.glow.enabled = visible;
            if (s.core != null) s.core.enabled = visible;
        }
    }
}
