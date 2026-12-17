using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class GearMarketUI : MonoBehaviour
{
    public static GearMarketUI Instance { get; private set; }
    static readonly Color Ink = new Color32(32,21,22,255);
    static readonly Color Panel = new Color32(54,36,32,255);
    static readonly Color Tab = new Color32(82,55,42,255);
    static readonly Color Gold = new Color32(255,209,116,255);
    static readonly Color Mint = new Color32(131,232,193,255);
    static readonly Color Text = new Color32(245,241,231,255);
    static readonly string[] Names = { "마법진","검","도끼","지팡이","활","갑옷","방패","펜던트","신발" };
    readonly List<EquipmentCard> materials = new();
    EquipmentCardManager Cards => EquipmentCardManager.Instance;
    SpiritRewardManager Wallet => SpiritRewardManager.Instance;
    TMP_FontAsset font;
    RectTransform overlay, panel;
    EquipmentCardInventoryUI inventory;
    EquipmentCard target, material;
    ElementType element = ElementType.Fire;
    EquipmentType product = EquipmentType.Sword;
    int mode;
    string message;
    bool confirm;
    const float W = 1000, H = 660;
    [Header("로비 버튼 위치 설정")]
    [SerializeField] private float inventoryButtonX = 0f;
    [SerializeField] private float shopButtonX = 0f;
    [SerializeField] private float buttonPositionY = -75f;
    [SerializeField] private float buttonHeight = 54f;

    public void Initialize(GameObject room)
    {
        Instance = this;
        var inv = room.transform.Find("EquippedCardPanel/InventoryButton").GetComponent<Button>();
        font = inv.GetComponentInChildren<TMP_Text>(true).font;
        var shop = Instantiate(inv,inv.transform.parent);
        shop.name = "ShopButton";
        shop.onClick = new Button.ButtonClickedEvent();
        shop.onClick.AddListener(OpenShop);
        shop.GetComponentInChildren<TMP_Text>(true).text = "상점";
        foreach (var button in new[] { inv, shop })
        {
            var r = (RectTransform)button.transform;

            r.anchorMin = new Vector2(button == inv ? .08f : .52f, 0);
            r.anchorMax = new Vector2(button == inv ? .48f : .92f, 0);

            r.sizeDelta = new Vector2(0, buttonHeight);

            r.anchoredPosition = new Vector2(
                button == inv ? inventoryButtonX : shopButtonX,
                buttonPositionY
            );
        }
        var root = inv.GetComponentInParent<Canvas>().rootCanvas.transform;
        overlay = Box(root,"GearOverlay",0,0,0,0,new Color(0,0,0,.78f));
        overlay.anchorMin = Vector2.zero;
        overlay.anchorMax = Vector2.one;
        overlay.pivot = Vector2.one*.5f;
        overlay.offsetMin = overlay.offsetMax = Vector2.zero;
        overlay.gameObject.SetActive(false);
    }

    void Update()
    {
        if (!overlay || !overlay.gameObject.activeSelf) return;
        if (GameFlowManager.Instance.currentState != GameFlowManager.FlowState.Room || Input.GetKeyDown(KeyCode.Escape))
            Close();
        else Fit();
    }

    void Fit()
    {
        float scale = Mathf.Min(overlay.rect.width/(W+32),overlay.rect.height/(H+32));
        panel.localScale = Vector3.one * Mathf.Max(.01f,scale);
    }

    void Close()
    {
        overlay.gameObject.SetActive(false);
        inventory = null;
        target = material = null;
        materials.Clear();
    }

    RectTransform Box(Transform parent,string name,float x,float y,float width,float height,Color color)
    {
        var image = new GameObject(name,typeof(RectTransform),typeof(Image)).GetComponent<Image>();
        image.color = color;
        var r = image.rectTransform;
        Place(r,parent,x,y,width,height);
        return r;
    }

    static void Place(RectTransform r,Transform parent,float x,float y,float w,float h)
    {
        r.SetParent(parent,false);
        r.anchorMin = r.anchorMax = r.pivot = Vector2.up;
        r.sizeDelta = new Vector2(w,h);
        r.anchoredPosition = new Vector2(x,-y);
    }

    TMP_Text Label(string text,float x,float y,float w,float h,float size,Color color,
        TextAlignmentOptions align = TextAlignmentOptions.MidlineLeft,Transform parent = null)
    {
        var t = new GameObject("Label",typeof(RectTransform),typeof(TextMeshProUGUI)).GetComponent<TMP_Text>();
        Place(t.rectTransform,parent ? parent : panel,x,y,w,h);
        t.font = font;
        t.fontSize = size;
        t.enableAutoSizing = true;
        t.fontSizeMin = 13;
        t.fontSizeMax = size;
        t.text = text;
        t.color = color;
        t.alignment = align;
        t.raycastTarget = false;
        return t;
    }

    Button ActionButton(string name,string text,float x,float y,float w,float h,Action handler,
        bool active=false,bool enabled=true)
    {
        var r = Box(panel,name,x,y,w,h,active ? Gold : Tab);
        var b = r.gameObject.AddComponent<Button>();
        b.targetGraphic = r.GetComponent<Image>();
        b.onClick.AddListener(()=>handler());
        b.interactable = enabled;
        Label(text,6,0,w-12,h,22,active ? Ink : Text,TextAlignmentOptions.Center,r);
        return b;
    }

    Image forgeIcon;

    void FlashUpgrade(Image icon)
    {
        var go = new GameObject("Upgrade radiance", typeof(RectTransform), typeof(CanvasRenderer), typeof(UpgradeRadiance));
        var r = (RectTransform)go.transform;
        r.SetParent(icon.transform, false);
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.pivot = icon.rectTransform.pivot;
        r.offsetMin = r.offsetMax = Vector2.zero;
        var fx = go.GetComponent<UpgradeRadiance>();
        fx.raycastTarget = false;
        fx.source = icon;
    }

    Image Icon(EquipmentCard card,Transform parent,float x,float y,float w,float h)
    {
        Sprite icon = card.icon ? card.icon : Cards.GetEquipmentSprite(card);
        if (!icon) return null;
        var image = Box(parent,"Icon",x,y,w,h,Color.white).GetComponent<Image>();
        image.preserveAspect = true;
        image.sprite = icon;
        image.raycastTarget = false;
        CardBorderLight.Bind(image, card);
        return image;
    }

    void Header(string title)
    {
        overlay.gameObject.SetActive(true);
        overlay.SetAsLastSibling();
        if (panel)
        {
            panel.gameObject.SetActive(false);
            Destroy(panel.gameObject);
        }
        panel = Box(overlay,"GearWindow",0,0,W,H,Ink);
        panel.anchorMin = panel.anchorMax = panel.pivot = Vector2.one*.5f;
        panel.anchoredPosition = Vector2.zero;
        Fit();
        var border = panel.gameObject.AddComponent<Outline>();
        border.effectColor = new Color32(197,144,75,255);
        border.effectDistance = new Vector2(3,-3);
        Box(panel,"Trim",30,76,W-60,2,new Color32(147,98,54,255));
        Label("<b>"+title+"</b>",32,18,422,52,33,Text);
        Label($"{Wallet.Gold:N0} G",470,20,363,48,26,Gold,TextAlignmentOptions.MidlineRight);
        ActionButton("Close","닫기",860,19,110,48,Close);
    }

    public void OpenShop()
    {
        message = "";
        inventory = null;
        DrawShop();
    }

    void DrawShop()
    {
        Header("카드 상점");
        for(int i=0;i<4;i++)
        {
            var el = (ElementType)(i+1);
            ActionButton("Element"+el,SpiritRewardManager.GetName(el),30+i*143,88,134,48,
                ()=>{element=el;message="";DrawShop();},element==el);
        }
        for (int i=0;i<9;i++)
        {
            var type=(EquipmentType)((i+1)%9);
            var card=EquipmentCardManager.Product(type,element);
            var b=ActionButton("Offer"+type,"",30+(i%3)*191,150+(i/3)*155,181,145,
                ()=>{product=type;message="";DrawShop();});
            var r=b.transform;
            if (type==product)
            {
                var border = r.gameObject.AddComponent<Outline>();
                border.effectDistance = new Vector2(2,-2);
                border.effectColor = Gold;
            }
            Icon(card,r,8,16,70,110);
            Label(Names[(int)type]+"\n+1",81,18,94,65,19,Text,TextAlignmentOptions.Center,r);
            Label($"{EquipmentCardManager.Price(type):N0} G",81,83,94,42,16,Gold,TextAlignmentOptions.Center,r);
        }
        var preview=EquipmentCardManager.Product(product,element);
        int cost=EquipmentCardManager.Price(product);
        int count=Cards.OwnedEquipmentCards.FindAll(c=>c.element==element && c.equipmentType==product).Count;
        Box(panel,"Preview",616,88,354,512,Panel);
        Label("구매할 카드",640,100,300,39,21,Mint);
        Label(EquipmentCardInventoryUI.DescribeCard(preview),640,149,310,288,21,Text,TextAlignmentOptions.TopLeft);
        Label($"같은 종류 보유 {count}장",640,447,300,52,21,Text);
        ActionButton("Purchase",Wallet.Gold<cost?"골드 부족":$"구매  {cost:N0} G",636,514,314,63,()=>{
            if (Cards.Buy(product,element)) message = $"{preview.itemName} +1 구매 완료";
            else message = "구매할 수 없습니다";
            DrawShop();
        },true,Wallet.Gold>=cost);
        Label(message==""?"속성과 카드를 선택하세요. 모든 상품은 1강입니다.":message,30,609,940,37,20,Mint);
    }

    public void OpenForge(EquipmentCardInventoryUI source, EquipmentCard card)
    {
        inventory=source;
        target=card;
        material=null;
        SelectMode(0);
    }

    void SelectMode(int value)
    {
        mode=value;
        message="";
        confirm=false;
        DrawForge();
    }

    void DrawForge()
    {
        Header("카드 강화");
        bool magic=target.slotType==EquipmentSlotType.MagicCircle;
        int level=target.enhanceLevel;
        ActionButton("EnhanceMode","장비 강화",30,88,460,55,()=>SelectMode(1),mode==1);
        ActionButton("FusionMode",magic?"합성 강화  /  마법진은 재료 전용":"합성 강화",510,88,460,55,
            ()=>SelectMode(2),mode==2,!magic);
        Box(panel,"BaseStats",30,161,460,299,Panel);
        Label("기본 능력치",45,170,123,37,20,Gold,TextAlignmentOptions.Center);
        forgeIcon = Icon(target,panel,45,218,123,190);
        Label(EquipmentCardInventoryUI.DescribeCard(target),192,179,282,266,19,Text,TextAlignmentOptions.TopLeft);
        Box(panel,"SpecialSkill",30,473,460,128,Panel);
        Label("합성 특수 스킬",49,481,405,43,21,Mint);
        Label(magic?"합성 불가":target.option.Describe(level),49,526,420,60,23,Text);
        Box(panel,"Recipe",510,161,460,440,Panel);
        if(mode==0)
        {
            Label("강화 방식을 선택하세요",536,192,402,53,27,Gold);
            Label("장비 강화\n정령과 골드로 강화 단계를 올립니다.\n\n합성 강화\n같은 속성의 마법진과 정령으로\n무작위 특수 스킬 하나를 부여합니다.",536,258,408,275,22,Text);
        }
        else if(mode==1) DrawUpgrade(level);
        else DrawFusion();
        Label(message,32,608,937,40,20,Mint);
    }

    void Refresh()
    {
        inventory.RefreshAfterForge();
        DrawForge();
    }

    void DrawUpgrade(int level)
    {
        int cost=EquipmentUpgradeManager.Cost(level);
        int qty=EquipmentUpgradeManager.GetRequiredSpiritCount(level);
        int chance=EquipmentUpgradeManager.Chance(level);
        int owned=Wallet.GetCount(target.element);
        string el=SpiritRewardManager.GetName(target.element);
        Label(qty==0?"최대 강화 단계":$"+{level}   →   +{level+1}",537,191,410,58,34,Gold);
        if(qty==0)return;
        Label($"성공 확률    {chance}%\n\n{el} 정령    {qty}개  /  보유 {owned:N0}개\n골드    {cost:N0} G",537,260,406,169,24,Text);
        Label("실패 시 재료만 소모되며 단계는 유지됩니다.",537,438,410,48,18,Gold);
        bool ready=owned>=qty&&Wallet.Gold>=cost;
        ActionButton("Upgrade",ready?"강화하기":"재료 또는 골드 부족",536,509,408,66,()=>{
            bool success = Cards.EnhanceCard(target);
            message=success?$"강화 성공   {target.itemName} +{target.enhanceLevel}":
                "강화 실패   기존 단계가 유지됩니다.";
            Refresh();
            if (success && forgeIcon) FlashUpgrade(forgeIcon);
        },true,ready);
    }

    void DrawFusion()
    {
        materials.Clear();
        foreach(var c in Cards.OwnedEquipmentCards)
            if(Cards.IsMaterial(target,c))materials.Add(c);
        materials.Sort((a,b)=>a.enhanceLevel.CompareTo(b.enhanceLevel));
        if(!materials.Contains(material))material=materials.Count==0?null:materials[0];
        string el=SpiritRewardManager.GetName(target.element);
        int have=Wallet.GetCount(target.element);
        int qty=EquipmentCardManager.FusionSpirits;
        Label($"재료 선택   /   {el} 속성",532,176,410,39,23,Gold);
        int index=materials.IndexOf(material);
        if(material!=null)
        {
            void Cycle(int delta){
                material=materials[(index+delta+materials.Count)%materials.Count];
                confirm=false;message="";DrawForge();
            }
            ActionButton("Prev","<",532,225,50,66,()=>Cycle(-1),false,materials.Count>1);
            Icon(material,panel,590,217,56,81);
            Label($"{material.itemName} +{material.enhanceLevel}\n{index+1} / {materials.Count}",654,221,229,73,19,Text);
            ActionButton("Next",">",895,225,50,66,()=>Cycle(1),false,materials.Count>1);
        }
        else Label("같은 속성의 미장착 마법진이 필요합니다.",532,225,408,66,20,Text);
        Label($"{el} 정령 {qty}개  /  보유 {have:N0}개     성공 100%",532,304,414,40,20,Text);
        string options=target.equipmentType switch {
            EquipmentType.Armor=>"피해 감소, 경직 감소, 흔들림 감소, 경직과 흔들림 감소",
            EquipmentType.Shield=>"방어 시간, 방어 후 지연, 피해 감소, 흔들림 감소",
            EquipmentType.Pendant=>"HP, MP, BP 회복 또는 모든 회복",
            EquipmentType.Boots=>"가속도, 최대 속도, BP 절약, 가속도와 BP 절약",
            _=>(target.equipmentType==EquipmentType.Bow?"":"공격 시간, ")+"공격력, 공격 밀림, MP 절약, 크리티컬 피해"
        };
        Label("가능한 옵션   "+options,532,350,414,73,19,Text);
        Label("마법진 1장 소모  /  기존 스킬 교체",532,440,415,52,18,Gold);
        bool ready=material!=null&&have>=qty;
        ActionButton("Fuse",!ready?"재료 부족":confirm?"재료 소모 및 합성 확정":"합성하기",536,509,408,66,()=>{
            if(!confirm){confirm=true;DrawForge();return;}
            confirm=false;
            message=Cards.Fuse(target,material)?"합성 완료   "+target.option.Describe(target.enhanceLevel):"재료를 확인하세요.";
            Refresh();
        },true,ready);
    }
}

// A single UI mesh follows the card, including its preserveAspect alignment.
[RequireComponent(typeof(CanvasRenderer))]
public sealed class UpgradeRadiance : MaskableGraphic
{
    protected override void OnEnable()
    {
        // Repair instances left in an open panel after a script reload.
        if (!TryGetComponent<CanvasRenderer>(out _)) gameObject.AddComponent<CanvasRenderer>();
        base.OnEnable();
    }

    public Image source;
    float age;
    static readonly Color Amber = new Color(1f,.49f,.06f);
    static readonly Color Gold = new Color(1f,.81f,.26f);
    static readonly Color Pearl = new Color(1f,1f,.88f);

    void Update()
    {
        age += Time.unscaledDeltaTime;
        if (age >= .85f) Destroy(gameObject);
        else SetVerticesDirty();
    }

    static Vector2 Dir(float a) => new Vector2(Mathf.Cos(a),Mathf.Sin(a));

    // Each fan fades from its luminous centre to transparent tips.
    internal static void Fan(VertexHelper mesh, Vector2 p, Vector2 radius, Color color,
                    float alpha, int count = 24, float spin = 0, float waist = 1)
    {
        if (alpha <= 0) return;
        int start = mesh.currentVertCount;
        color.a = Mathf.Clamp01(alpha);
        mesh.AddVert(p, color, Vector2.zero);
        color.a = 0;
        for (int i = 0; i < count; i++)
        {
            Vector2 v = Vector2.Scale(radius, Dir(spin + i * 2 * Mathf.PI / count));
            mesh.AddVert(p + v * (i % 2 == 0 ? 1 : waist), color, Vector2.zero);
        }
        for (int i = 0; i < count; i++)
            mesh.AddTriangle(start, start + 1 + (i+1)%count, start + 1 + i);
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        if (!source || !source.sprite) return;
        Rect slot = source.GetPixelAdjustedRect();
        Vector2 size = source.sprite.rect.size;
        size *= Mathf.Min(slot.width / size.x, slot.height / size.y);
        Vector2 center = slot.min + Vector2.Scale(slot.size-size,source.rectTransform.pivot) + size*.5f;
        float t = Mathf.Clamp01(age/.85f);
        float burst = 1-Mathf.Clamp01(t*2.15f);
        float expand = 1-Mathf.Pow(1-Mathf.Clamp01(t*2),3);
        Fan(mesh,center,size*.73f,Amber,1-t);
        Fan(mesh,center,size*.64f,Gold,.85f*(1-t));
        Fan(mesh,center,size*.73f,Pearl,burst*2);
        Fan(mesh,center,size*.48f,Pearl,burst*2);

        for (int i=0; i<16; i++)
        {
            float angle = i*Mathf.PI/8+.12f*t;
            Vector2 dir = Dir(angle);
            Vector2 edge = Vector2.Scale(size*.5f,dir)/Mathf.Max(Mathf.Abs(dir.x),Mathf.Abs(dir.y));
            Vector2 tip = center + edge*(.75f+.42f*expand);
            Fan(mesh,tip,Vector2.one*(i%2==0?32:20),Gold,burst,4,angle,.09f);
        }

        for (int i=0; i<20; i++)
        {
            float u = Mathf.Clamp01((t-(i*7%20)*.019f)/.62f);
            float sparkle = Mathf.Sin(u*Mathf.PI);
            float angle = i*Mathf.PI/10+Mathf.PI/4;
            Vector2 dir = Dir(angle);
            Vector2 edge = Vector2.Scale(size*.5f,dir)/Mathf.Max(Mathf.Abs(dir.x),Mathf.Abs(dir.y));
            Vector2 p = center + edge*(.76f+.44f*u) + Vector2.up*(u*u*10);
            float radius = (i%5==0?23:8+i%4)*sparkle;
            Fan(mesh,p,Vector2.one*radius,Amber,.78f*sparkle);
            Fan(mesh,p,new Vector2(.8f,1.25f)*radius,Pearl,sparkle,8,u*.45f,.21f);
            Fan(mesh,p,Vector2.one*radius*.54f,Gold,sparkle,8,u*.45f+.7854f,.18f);
            Fan(mesh,p,Vector2.one*radius*.23f,Pearl,sparkle,8);
        }
    }
}
