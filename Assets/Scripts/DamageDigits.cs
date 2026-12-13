using UnityEngine;
using System.Globalization;

// Independent world-space labels survive the target being disabled on a lethal hit.
public sealed class DamageDigits : MonoBehaviour
{
    // Five-bit rows, top to bottom. Last glyphs are minus, decimal point and exclamation.
    static readonly int[,] rows = {
        {14,27,27,27,27,27,14}, {4,12,4,4,4,4,14},
        {30,3,3,14,24,24,31}, {30,3,3,14,3,3,30},
        {6,14,22,22,31,6,6}, {31,24,24,30,3,3,30},
        {14,24,24,30,27,27,14}, {31,3,6,6,12,12,12},
        {14,27,27,14,27,27,14}, {14,27,27,15,3,3,14},
        {0,0,0,31,31,0,0}, {0,0,0,0,0,4,4}, {14,14,14,4,4,0,4}
    };
    static readonly Sprite[,] glyphs = new Sprite[2,13];
    static Material unlitDigits;
    bool critical;
    SpriteRenderer[] digits;
    Vector3 origin;
    float elapsed;

    static Sprite Glyph(int id, bool critical)
    {
        int style = critical ? 1 : 0;
        if (glyphs[style,id]) return glyphs[style,id];
        const int w = 14, h = 20; // Two texels per dot allow a half-dot outline.
        var tex = new Texture2D(w,h,TextureFormat.RGBA32,false) {
            filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp
        };
        Color32[] pixels = new Color32[w*h];
        Color32 outline = critical ? new Color32(142,52,9,255) : new Color32(104,58,15,255);
        Color32 gold = critical ? new Color32(255,169,31,255) : new Color32(255,199,48,255);
        for (int pass=0;pass<2;pass++)
        for (int y=0;y<7;y++)
        for (int x=0;x<5;x++)
        {
            if ((rows[id,y] & (16>>x)) == 0) continue;
            int p = 2*((8-y)*w+x+1);
            if (pass == 0)
            {
                for (int j=-1;j<=2;j++)
                for (int i=-1;i<=2;i++)
                    pixels[p+j*w+i] = outline;
            }
            else
            {
                float t = Mathf.InverseLerp(1,6,y);
                pixels[p] = pixels[p+1] = pixels[p+w] = pixels[p+w+1] = Color32.Lerp(Color.white, gold, t);
            }
        }
        tex.SetPixels32(pixels);
        tex.Apply(false,true);
        return glyphs[style,id] = Sprite.Create(tex,new Rect(0,0,w,h),Vector2.one*.5f,64,0,SpriteMeshType.FullRect);
    }

    public static void Show(Vector3 position,float amount,bool critical)
    {
        string label = "-" + Mathf.Max(.1f,amount).ToString("0.#",CultureInfo.InvariantCulture);
        if (critical) label += "!";
        var fx = new GameObject("Damage "+label).AddComponent<DamageDigits>();
        fx.critical = critical;
        fx.origin = fx.transform.position = position;
        fx.digits = new SpriteRenderer[label.Length];
        // Keep combat text independent of scene lighting.
        if (!unlitDigits) unlitDigits = new Material(Shader.Find("Sprites/Default"));
        float width = label.Length*6 - (label.Contains(".") ? 3 : 0);
        float left = -width*.5f;
        for (int i=0;i<label.Length;i++)
        {
            char c = label[i];
            int id = c=='-' ? 10 : c=='.' ? 11 : c=='!' ? 12 : c-'0';
            float advance = id==11 ? 3 : 6;
            var sr = fx.digits[i] = new GameObject("Digit").AddComponent<SpriteRenderer>();
            sr.transform.SetParent(fx.transform,false);
            sr.transform.localPosition = Vector3.right*((left+advance*.5f)/32);
            sr.sprite = Glyph(id,critical);
            sr.sharedMaterial = unlitDigits;
            sr.sortingLayerName = "Layer 2";
            sr.sortingOrder = 150;
            left += advance;
        }
    }

    void Update()
    {
        elapsed += Time.deltaTime;
        float t = Mathf.Clamp01(elapsed/.78f);
        if (t>=1 || (GameFlowManager.Instance && GameFlowManager.Instance.currentState==GameFlowManager.FlowState.Room))
        {
            Destroy(gameObject);
            return;
        }
        transform.position = origin + Vector3.up*(.66f*(1-(1-t)*(1-t)));
        transform.localScale = Vector3.one*Mathf.Lerp(critical ? 1.64f : 1.22f,.22f,Mathf.SmoothStep(0,1,t));
        Color ink = new Color(1,1,1,1-Mathf.InverseLerp(.6f,1,t));
        foreach (var digit in digits) digit.color = ink;
    }
}
