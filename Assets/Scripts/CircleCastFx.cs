using UnityEngine;

// Shared monochrome masks. All distances are world diameters except on the
// projectile, where one local unit is the diameter of its CircleCollider2D.
public sealed class CircleCastFx : MonoBehaviour
{
    enum Phase { Charge, Flash, Orb, Wave, Quake }
    enum Mask { Halo, Core, Ring, Rays, Shards, Tide, Seal, Drop, Spire }
    static readonly Sprite[] masks = new Sprite[9];
    const float WeaponHitPlaybackSpeed = .65f;
    const float HitRingSeconds = 1f;
    const float WeaponHitScale = .6f;
    static GameObject hitPrefab;
    bool areaSpell;
    ElementType school;
    SpriteRenderer[] layers = new SpriteRenderer[11];
    CombatActor owner;
    Transform chargeAnchor;
    float chargeDuration;
    Phase phase;
    Color tint, highlight;
    float age, diameter;

    internal static Color WeaponColor(ElementType element) => element switch {
        ElementType.Fire => new Color32(255, 86, 39, 255),
        ElementType.Water => new Color32(85, 191, 255, 255),
        ElementType.Wind => new Color32(78, 255, 135, 255),
        ElementType.Earth => new Color32(255, 188, 58, 255),
        _ => Color.white
    };

    public static void WeaponHit(Vector2 point, ElementType element, int weaponLevel)
    {
        if (!hitPrefab) hitPrefab = Resources.Load<GameObject>("WeaponHitMiscA");
        if (!hitPrefab) return;
        var fx = Instantiate(hitPrefab, point, Quaternion.identity);
        fx.transform.localScale *= WeaponHitScale;
        Color color = WeaponColor(element);
        var ring = fx.transform.Find("Ring")?.GetComponent<ParticleSystem>();
        int level = Mathf.Clamp(weaponLevel, 1, 9);
        var glint = level >= 4 && ring ? Instantiate(ring, ring.transform.parent, false) : null;
        foreach (var ps in fx.GetComponentsInChildren<ParticleSystem>(true))
        {
            var main = ps.main;
            main.simulationSpeed *= WeaponHitPlaybackSpeed;
            if (ps == ring || ps == glint)
                ConfigureHitRing(ps, color, ps == glint, level);
            else
            {
                // The imported root emits 50 rays in a single burst at +9.
                var emission = ps.emission;
                if (level < 7)
                    emission.enabled = false;
                else if (level < 9 && emission.burstCount > 0)
                {
                    var burst = emission.GetBurst(0);
                    burst.count = new ParticleSystem.MinMaxCurve(level == 7 ? 14f : 30f);
                    emission.SetBurst(0, burst);
                }
                main.startColor = new ParticleSystem.MinMaxGradient(color, Color.Lerp(color, Color.white, .72f));
            }
            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.sortingLayerName = "Layer 1";
            renderer.sortingOrder = ps == ring ? 30 : ps == glint ? 31 : 32;
        }
        foreach (var light in fx.GetComponentsInChildren<Light>(true))
            light.color = color;
    }

    // Both bands use the imported ring mesh. Custom2.x/y are CFXR width and edge softness.
    static void ConfigureHitRing(ParticleSystem ps, Color tint, bool glint, int level)
    {
        var main = ps.main;
        main.startLifetime = HitRingSeconds * main.simulationSpeed;
        // +1..3 brighten the base ring. +4..6 bring in its luminous inner edge.
        float strength = glint ? Mathf.Min(1f,(level - 3) / 3f) : Mathf.Min(1f,.25f + level * .25f);
        main.startColor = new Color(1f, 1f, 1f, strength);
        main.startSizeMultiplier *= glint ? .99f : 1.035f;
        var size = ps.sizeOverLifetime;
        size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0f,.25f,3.75f,3.75f), new Keyframe(.46f,.96f,.14f,.14f),
            new Keyframe(1f,1.01f,0f,0f)));
        var data = ps.customData;
        data.SetVector(ParticleSystemCustomData.Custom2, 0, new ParticleSystem.MinMaxCurve(
            WeaponHitScale * (glint ? .26f : .47f), new AnimationCurve(new Keyframe(0f,1f,-2f,-2f),
            new Keyframe(.4f,.58f,-.42f,-.42f), new Keyframe(1f,.51f,0f,0f))));
        data.SetVector(ParticleSystemCustomData.Custom2, 1, WeaponHitScale * (glint ? .075f : .17f));
        var gradient = new Gradient();
        Color bright = Color.Lerp(tint, Color.white, glint ? .95f : .28f);
        Color mid = glint ? Color.Lerp(tint, Color.white, .56f) : tint;
        Color deep = new Color(tint.r*tint.r, tint.g*tint.g, tint.b*tint.b);
        gradient.SetKeys(new[] {
            new GradientColorKey(bright,0), new GradientColorKey(mid,.28f),
            new GradientColorKey(glint ? tint : deep,.67f), new GradientColorKey(deep,1)
        }, new[] {
            new GradientAlphaKey(.92f,0), new GradientAlphaKey(.73f,.2f),
            new GradientAlphaKey(glint ? .30f : .40f,.46f),
            new GradientAlphaKey(.16f,.7f), new GradientAlphaKey(.045f,.87f), new GradientAlphaKey(0,1)
        });
        var lifetime = ps.colorOverLifetime;
        lifetime.enabled = true;
        lifetime.color = gradient;
    }

    static Sprite TextureFor(Mask kind)
    {
        int index = (int)kind;
        if (masks[index] != null) return masks[index];
        const int n = 256;
        var texture = new Texture2D(n,n,TextureFormat.RGBA32,true) {
            wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear
        };
        var pixels = new Color32[n*n];
        var rng = new System.Random(215 + index);
        var lengths = new float[73];
        for (int i=0;i<lengths.Length;i++) lengths[i] = .58f + .42f*(float)rng.NextDouble();
        for (int y=0;y<n;y++)
        for (int x=0;x<n;x++)
        {
            float u = (x+.5f)*2/n-1, v = (y+.5f)*2/n-1;
            float r = Mathf.Sqrt(u*u+v*v);
            if (kind is Mask.Tide or Mask.Seal or Mask.Drop or Mask.Spire)
            {
                pixels[y*n+x] = SpellPixel(kind,u,v,r);
                continue;
            }
            float a;
            if (kind == Mask.Halo) a = Mathf.Pow(Mathf.Max(0,1-r*r),4);
            else if (kind == Mask.Core) a = Mathf.Clamp01((1-r)*5);
            else if (kind == Mask.Ring) a = Mathf.Exp(-Mathf.Pow((r-.90f)*28,2));
            else
            {
                bool shards = kind == Mask.Shards;
                float sector = (Mathf.Atan2(v,u)/(2*Mathf.PI)+.5f)*(shards ? 37 : 72);
                int k = (int)sector;
                float along = r / lengths[k];
                float width = shards ? .38f : .23f;
                float tip = Mathf.Clamp01(1-Mathf.Abs(sector-k-.5f)/width-
                    Mathf.Abs(along-(shards ? .78f : .53f))/(shards ? .22f : .47f));
                a = Mathf.Sqrt(tip);
            }
            pixels[y*n+x] = new Color(1,1,1,a);
        }
        texture.SetPixels32(pixels);
        texture.Apply(true,true);
        return masks[index] = Sprite.Create(texture,new Rect(0,0,n,n),Vector2.one*.5f,n,0,SpriteMeshType.FullRect);
    }

    static CircleCastFx Create(Phase mode, ElementType element, Vector3 position)
    {
        var fx = new GameObject("Circle "+mode).AddComponent<CircleCastFx>();
        fx.transform.position = position;
        fx.phase = mode;
        fx.school = element;
        fx.tint = element switch {
            ElementType.Fire => new Color(1,.09f,.025f),
            ElementType.Wind => new Color(.06f,1,.34f),
            ElementType.Earth => new Color(1,.54f,.025f),
            _ => new Color(.15f,.42f,1)
        };
        fx.highlight = element == ElementType.Earth ? new Color(1,.93f,.48f) :
            element == ElementType.Fire ? new Color(1,.72f,.28f) :
            element == ElementType.Wind ? new Color(.72f,1,.76f) : new Color(.52f,.96f,1);
        return fx;
    }

    public static void Charge(CombatActor actor, ElementType element)
    {
        var fx = Create(Phase.Charge,element,actor.transform.position);
        fx.owner = actor;
        fx.Draw();
    }

    public static CircleCastFx ChargeAt(Transform anchor, float duration, ElementType element)
    {
        var fx = Create(Phase.Charge, element, anchor.position);
        fx.chargeAnchor = anchor;
        fx.chargeDuration = Mathf.Max(.01f, duration);
        fx.Draw();
        return fx;
    }

    public static void Launch(GameObject shot, Vector3 origin, Vector2 direction, ElementType element)
    {
        if (shot.TryGetComponent<SpriteRenderer>(out var sprite)) sprite.enabled = false;
        var flash = Create(Phase.Flash,element,origin);
        flash.Draw();
        var orb = Create(Phase.Orb,element,origin);
        orb.transform.SetParent(shot.transform,false);
        orb.transform.localPosition = Vector3.zero;
        orb.transform.right = direction;
        orb.Draw();
    }

    public static void Wave(Vector3 origin, float radius, ElementType element, bool magicCircle = false)
    {
        var fx = Create(element == ElementType.Earth ? Phase.Quake : Phase.Wave,element,origin);
        fx.diameter = 2*radius;
        fx.areaSpell = magicCircle && (element is ElementType.Water or ElementType.Earth);
        if (fx.areaSpell) fx.layers = new SpriteRenderer[30];
        if (fx.phase == Phase.Quake)
        {
            fx.Fracture(radius);
            Create(Phase.Flash,element,origin).Draw();
        }
        fx.Draw();
    }

    static Material rockMaterial;
    LineRenderer[] cracks;
    Vector3[][] paths;
    Vector3[] rubble;

    LineRenderer Stroke(int order)
    {
        if (!rockMaterial) rockMaterial = new Material(Shader.Find("Sprites/Default"));
        var line = new GameObject("Fracture").AddComponent<LineRenderer>();
        line.transform.SetParent(transform,false);
        line.sharedMaterial = rockMaterial;
        line.useWorldSpace = false;
        line.sortingOrder = order;
        line.numCornerVertices = 2;
        return line;
    }

    void Fracture(float radius)
    {
        var rng = new System.Random(GetInstanceID());
        float Roll() => (float)rng.NextDouble();
        paths = new Vector3[18][];
        cracks = new LineRenderer[paths.Length*3];
        rubble = new Vector3[9];
        for (int i=0;i<9;i++)
        {
            float a = (i+Roll()*.5f)*Mathf.PI*2/9;
            Vector3 axis = new Vector3(Mathf.Cos(a),Mathf.Sin(a));
            Vector3 side = Vector2.Perpendicular(axis);
            var main = paths[i] = new Vector3[8];
            for (int j=1;j<8;j++)
                main[j] = radius*(axis*(j/7f)+side*((j%2==0 ? 1 : -1)*(.025f+.07f*Roll())));
            var fork = paths[i+9] = new Vector3[4];
            fork[0] = main[3];
            for (int j=1;j<4;j++)
                fork[j] = fork[j-1]+radius*(axis*(.04f+.12f*Roll())+side*(j==2 ? -.035f : .13f));
            rubble[i] = main[i%2==0 ? 2 : 4];
        }
        for (int i=0;i<cracks.Length;i++) cracks[i] = Stroke(i%3-6);
    }

    void Quake()
    {
        float t = Mathf.Clamp01(age/.88f);
        float fade = Mathf.Clamp01((1-t)*3);
        float glow = Mathf.Clamp01(1.35f-1.9f*t);
        for (int i=0;i<paths.Length;i++)
        {
            var path = paths[i];
            float head = Mathf.Clamp01(t*5-(i<9 ? 0 : .45f))*(path.Length-1);
            int end = Mathf.CeilToInt(head);
            for (int k=0;k<3;k++)
            {
                var line = cracks[i*3+k];
                line.positionCount = end+1;
                for (int j=0;j<end;j++) line.SetPosition(j,path[j]);
                line.SetPosition(end,end==0 ? path[0] : Vector3.Lerp(path[end-1],path[end],head-end+1));
                line.startWidth = (i<9 ? .24f : .105f)*(k==0 ? 1 : k==1 ? .85f : .46f);
                line.endWidth = .008f;
                Color c = k==0 ? new Color(.22f,.1f,.035f,fade) : k==1 ? tint : highlight;
                if (k!=0) c.a = glow;
                line.startColor = line.endColor = c;
            }
        }
        if (areaSpell) StoneBurst(t);
        float lift = Mathf.Clamp01(t*1.65f);
        for (int i=0;i<8;i++)
        {
            Layer(i,Mask.Core,.08f+.04f*(i%4),i%2==0 ? new Color(.42f,.21f,.07f) : tint,1-lift*lift);
            var tr = layers[i].transform;
            tr.localPosition = rubble[i]*(.6f+lift)+Vector3.up*(4*lift*(1-lift)*(.4f+i*.12f));
            tr.localScale = Vector3.Scale(tr.localScale,new Vector3(1,.56f,1));
            tr.localRotation = Quaternion.Euler(0,0,i*51+lift*370);
        }
    }

    void Layer(int i, Mask mask, float size, Color color, float alpha, float angle=0, float offset=0)
    {
        var sr = layers[i];
        if (sr == null)
        {
            sr = layers[i] = new GameObject(mask.ToString()).AddComponent<SpriteRenderer>();
            sr.transform.SetParent(transform,false);
            sr.sortingOrder = 30+i;
            sr.sprite = TextureFor(mask);
        }
        sr.transform.localPosition = Vector3.right*offset;
        sr.transform.localScale = Vector3.one*size;
        sr.transform.localRotation = Quaternion.Euler(0,0,angle);
        color.a = Mathf.Clamp01(alpha);
        sr.color = color;
    }

    // Cached masks for the two area spells. Keep the centre clear for combat readability.
    static Color SpellPixel(Mask kind, float x, float y, float r)
    {
        if (kind == Mask.Drop)
        {
            float d = new Vector2(x*1.65f*(1+.55f*y), y+.12f).magnitude;
            Color c = Color.Lerp(new Color(.12f,.57f,1), new Color(.55f,1,1), Mathf.Clamp01(d));
            if ((x+.22f)*(x+.22f)+(y-.1f)*(y-.1f)<.018f) c = Color.white;
            c.a = Mathf.Clamp01((.85f-d)*20);
            return c;
        }
        if (kind == Mask.Spire)
        {
            float h = (y+1)*.5f;
            float u = x-.18f*h;
            float edge = Mathf.Min(.78f-.32f*h, (1-h)*1.85f)-Mathf.Abs(u);
            float baseEdge = h-.11f*Mathf.Abs(x);
            float ridge = u+.15f-.22f*h;
            Color stone = ridge < 0 ? new Color(.83f,.44f,.13f) : new Color(.39f,.17f,.07f);
            if (h > .59f+.38f*Mathf.Abs(ridge)) stone = new Color(1,.73f,.27f);
            if (Mathf.Abs(ridge)<.045f || edge<.055f) stone = new Color(1,.91f,.49f);
            stone.a = Mathf.Clamp01(Mathf.Min(edge,baseEdge)*70);
            return stone;
        }
        float a = Mathf.Atan2(y,x);
        float strength;
        if (kind == Mask.Tide)
        {
            float wave = Mathf.Sin(6*a+10*r);
            float crest = .77f+.102f*wave+.027f*Mathf.Sin(12*a+8*r);
            float d = Mathf.Abs(r-crest);
            float foam = Mathf.Clamp01(1-d*62);
            float flow = Mathf.Clamp01(1-d*8)*(.48f+.30f*wave);
            float swirl = Mathf.Clamp01(1-Mathf.Abs(r-.53f-.08f*Mathf.Sin(6*a+9*r))*48);
            strength = Mathf.Max(foam,flow)+swirl*.68f;
        }
        else
        {
            float side = Mathf.Repeat(a+Mathf.PI/6,Mathf.PI/3)-Mathf.PI/6;
            float hex = r*Mathf.Cos(side);
            float border = Mathf.Min(Mathf.Abs(hex-.81f),Mathf.Abs(hex-.74f));
            float diamond = Mathf.Abs(r-.62f)+.62f*Mathf.Abs(side);
            float mark = Mathf.Abs(diamond-.105f);
            strength = Mathf.Clamp01(1-Mathf.Min(border,mark)*61);
        }
        return new Color(1,1,1,Mathf.Clamp01(strength));
    }

    void Tide(float t, float size)
    {
        float fade = Mathf.Clamp01((1-t)*3);
        Layer(8,Mask.Tide,size*1.07f,new Color(.06f,.82f,1),.94f*fade,95*t);
        Layer(9,Mask.Tide,size*(.62f+.46f*t),new Color(.76f,1,1),.87f*fade,-78*t);
        for (int i=0;i<20;i++)
        {
            float u = Mathf.Clamp01((t-.035f*(i%5))/.84f);
            float a = i*2.39996f+.47f*u;
            float lift = 4*u*(1-u);
            float distance = diameter*(.19f+(.23f+.035f*(i%3))*(1-(1-u)*(1-u)));
            Layer(10+i,Mask.Drop,(.095f+.032f*(i%4))*lift,Color.white,fade*lift);
            var tr = layers[10+i].transform;
            tr.localPosition = new Vector3(Mathf.Cos(a),Mathf.Sin(a))*distance
                             + Vector3.up*(.19f+.11f*(i%4))*lift;
            tr.localRotation = Quaternion.Euler(0,0,a*Mathf.Rad2Deg-90-110*u);
        }
    }

    void StoneBurst(float t)
    {
        float spread = 1-Mathf.Pow(1-Mathf.Clamp01(t*3),3);
        float fade = Mathf.Clamp01((1-t)*2);
        Layer(8,Mask.Seal,diameter*1.04f*spread,highlight,.92f*fade,30);
        Layer(9,Mask.Ring,diameter*1.1f*spread,tint,.86f*fade);
        for (int i=0;i<9;i++)
        {
            float u = Mathf.Clamp01((t-.09f-.035f*(i%3))/.78f);
            float rise = Mathf.SmoothStep(0,1,u*4)*Mathf.SmoothStep(1,0,(u-.62f)/.38f);
            float height = Mathf.Min(.85f,diameter*.16f)*(.8f+.13f*(i%4));
            Vector3 root = paths[i][5];
            Layer(10+i,Mask.Halo,height*1.45f,tint,.85f*rise);
            layers[10+i].transform.localPosition = root;
            Layer(19+i,Mask.Spire,height,Color.white,rise*fade);
            var tr = layers[19+i].transform;
            tr.localScale = new Vector3(height*.55f,height*rise,1);
            tr.localRotation = Quaternion.Euler(0,0,-root.normalized.x*28);
            tr.localPosition = root+tr.up*(height*rise*.43f);
        }
    }

    void LateUpdate()
    {
        age += Time.deltaTime;
        bool chargeEnded = phase == Phase.Charge && (chargeDuration > 0f
            ? !chargeAnchor || !chargeAnchor.gameObject.activeInHierarchy || age >= chargeDuration
            : !owner || !owner.isActiveAndEnabled || !owner.IsCharging);
        if ((phase == Phase.Quake && age >= .88f) || chargeEnded ||
            (phase == Phase.Flash && age >= .32f) || (phase == Phase.Wave && age >= .62f) ||
            (GameFlowManager.Instance && GameFlowManager.Instance.currentState != GameFlowManager.FlowState.Playing))
        {
            gameObject.SetActive(false);
            Destroy(gameObject);
            return;
        }
        Draw();
    }

    void Draw()
    {
        float pulse = Mathf.Sin(age*32);
        if (phase == Phase.Quake) Quake();
        else if (phase == Phase.Charge)
        {
            bool positionedCharge = chargeDuration > 0f;
            transform.position = positionedCharge ? chargeAnchor.position : owner.transform.position;
            float p = positionedCharge ? Mathf.Clamp01(age / chargeDuration) : owner.ChargeProgress;
            float size = 2.3f + 1.5f*p + .12f*pulse;
            if (positionedCharge)
                transform.localScale = Vector3.one * Mathf.Lerp(.25f, .56f, p);
            Layer(0,Mask.Halo,size,tint,.45f+.4f*p);
            Layer(1,Mask.Rays,size*1.2f,tint,.75f,age*25);
            Layer(2,Mask.Rays,size,Color.white,.45f+.45f*p,-age*23);
            for (int i=0;i<2;i++)
            {
                float t = Mathf.Repeat(age*2.6f+i*.5f,1);
                Layer(3+i,Mask.Shards,size*(1.2f-t*.85f),highlight,Mathf.Sin(t*Mathf.PI),t*12+i*23);
            }
            Layer(5,Mask.Ring,1.7f-p*.55f,highlight,.25f+.35f*p);
            Layer(6,Mask.Halo,1.5f,Color.white,.2f+.5f*p*p);
            if (!positionedCharge && (school is ElementType.Water or ElementType.Earth))
            {
                bool tide = school == ElementType.Water;
                Mask sigil = tide ? Mask.Tide : Mask.Seal;
                float width = 1.85f+.62f*p;
                Layer(7,sigil,width,tint,.62f+.36f*p,age*(tide ? 95 : 26));
                Layer(8,sigil,width*.78f,highlight,.44f+.48f*p,-age*(tide ? 68 : 19));
            }
        }
        else if (phase == Phase.Orb)
        {
            Layer(0,Mask.Halo,1.45f,tint,.55f,0,-.56f);
            Layer(1,Mask.Halo,1.8f,tint,.85f,0,-.23f);
            Layer(2,Mask.Halo,2.1f,tint,.84f);
            Layer(3,Mask.Core,1.08f,tint,1);
            Layer(4,Mask.Ring,1.04f+.035f*pulse,highlight,.95f);
            Layer(5,Mask.Core,.91f,highlight,.98f);
            Layer(6,Mask.Core,.76f+.04f*pulse,Color.white,1);
            Layer(7,Mask.Halo,.48f,Color.white,1,0,.32f);
        }
        else
        {
            bool water = phase == Phase.Wave;
            float t = Mathf.Clamp01(age/(water ? .62f : .32f));
            float reach = 1-Mathf.Pow(1-Mathf.Min(1,t*1.6f),3);
            float size = water ? Mathf.Lerp(1,diameter,reach) : 1.15f+reach*1.55f;
            float fade = 1-t*t;
            Layer(0,Mask.Halo,size*1.45f,tint,fade);
            Layer(1,Mask.Rays,size*1.4f,tint,fade,12*t);
            Layer(2,Mask.Shards,size*1.18f,highlight,fade,-15*t);
            Layer(3,Mask.Rays,size*1.17f,Color.white,fade,8-12*t);
            Layer(4,Mask.Ring,size*1.11f,highlight,fade);
            Layer(5,Mask.Ring,size*1.06f,Color.white,fade);
            Layer(6,Mask.Ring,size*(.4f+.62f*t),highlight,fade);
            Layer(7,Mask.Halo,size,Color.white,Mathf.Clamp01(1.8f-4*t));
            if (areaSpell) Tide(t,size);
        }
    }
}
