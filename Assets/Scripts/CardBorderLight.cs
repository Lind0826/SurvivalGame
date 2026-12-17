using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasRenderer))]
public sealed class CardBorderLight : MaskableGraphic
{
    protected override void OnEnable()
    {
        // Repair instances left in an open panel after a script reload.
        if (!TryGetComponent<CanvasRenderer>(out _)) gameObject.AddComponent<CanvasRenderer>();
        base.OnEnable();
    }

    Image source;


    public static void Bind(Image image, EquipmentCard card)
    {
        var child = image.transform.Find("Card border light");
        bool show = card != null && card.enhanceLevel >= 7 && image.sprite;
        if (child)
        {
            child.gameObject.SetActive(show);
            return;
        }
        if (!show) return;

        var go = new GameObject("Card border light", typeof(RectTransform), typeof(CanvasRenderer), typeof(CardBorderLight));
        go.layer = image.gameObject.layer;
        var fx = go.GetComponent<CardBorderLight>();
        fx.raycastTarget = false;
        fx.source = image;
        var r = fx.rectTransform;
        r.SetParent(image.transform,false);
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.pivot = image.rectTransform.pivot;
        r.offsetMin = r.offsetMax = Vector2.zero;
    }

    const float Sweep = .42f;
    const float Period = 2.02f;
    float elapsed;

    void Update()
    {
        bool visible = elapsed < Sweep;
        elapsed = Mathf.Repeat(elapsed + Time.unscaledDeltaTime, Period);
        if (visible || elapsed < Sweep) SetVerticesDirty();
    }

    // Join four gradient strips at the corners without a moving point sprite.
    static void Edge(VertexHelper mesh, Vector2 from, Vector2 to, Vector2 n0, Vector2 n1,
                     float offset, float length, float perimeter, float phase, float opacity)
    {
        for (int i = 0; i <= 24; i++)
        {
            float u = i / 24f;
            float dist = Mathf.Abs(Mathf.Repeat((offset + length*u)/perimeter - phase + .5f,1f)-.5f);
            float a = opacity * Mathf.SmoothStep(1,0,dist/.225f);
            Vector2 p = Vector2.Lerp(from,to,u);
            Vector2 n = Vector2.Lerp(n0,n1,u);
            int start = mesh.currentVertCount;
            Color clear = new Color(1,.51f,.04f,0);
            Color gold = new Color(1,.70f,.14f,.84f*a);
            Color core = new Color(1,1,.91f,a);
            mesh.AddVert(p-n,clear,Vector2.zero);
            mesh.AddVert(p-n*.33f,gold,Vector2.zero);
            mesh.AddVert(p,core,Vector2.zero);
            mesh.AddVert(p+n*.33f,gold,Vector2.zero);
            mesh.AddVert(p+n,clear,Vector2.zero);
            if (i == 0) continue;
            for (int j=start; j<start+4; j++)
            {
                mesh.AddTriangle(j-5,j,j+1);
                mesh.AddTriangle(j-5,j+1,j-4);
            }
        }
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        if (elapsed >= Sweep || !source || !source.enabled || !source.sprite) return;
        Rect r = source.GetPixelAdjustedRect();
        if (r.width <= 0 || r.height <= 0) return;
        if (source.preserveAspect && source.type == Image.Type.Simple)
        {
            Vector2 size = source.sprite.rect.size;
            size *= Mathf.Min(r.width/size.x, r.height/size.y);
            r = new Rect(r.min + Vector2.Scale(r.size-size,source.rectTransform.pivot),size);
        }
        float unit = Mathf.Min(r.width,r.height);
        Vector2 inset = Vector2.one*(unit*.035f);
        r = Rect.MinMaxRect(r.xMin+inset.x,r.yMin+inset.y,r.xMax-inset.x,r.yMax-inset.y);
        float length = 2*(r.width+r.height);
        float t = elapsed / Sweep;
        float opacity = Mathf.SmoothStep(0,1,t/.12f)*Mathf.SmoothStep(0,1,(1-t)/.16f);
        float w = r.width, h = r.height;
        Vector2 tl = new Vector2(r.xMin,r.yMax), br = new Vector2(r.xMax,r.yMin);
        Vector2 a = new Vector2(-1,1)*(unit*.083f), b = Vector2.one*(unit*.083f);
        Edge(mesh,tl,r.max,a,b,0,w,length,t,opacity);
        Edge(mesh,r.max,br,b,-a,w,h,length,t,opacity);
        Edge(mesh,br,r.min,-a,-b,w+h,w,length,t,opacity);
        Edge(mesh,r.min,tl,-b,a,2*w+h,h,length,t,opacity);
    }
}

