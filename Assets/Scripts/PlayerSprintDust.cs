using UnityEngine;

[DisallowMultipleComponent]
public sealed class PlayerSprintDust : MonoBehaviour
{
    private const int TextureSize = 64;
    private const float DirectionMarkerDistance = 1.56f;
    private static readonly Color Soil = new Color32(203, 151, 69, 255);
    private static readonly Color LightSoil = new Color32(255, 218, 123, 255);

    private sealed class Puff
    {
        public SpriteRenderer Renderer;
        public Vector2 Position;
        public Vector2 Drift;
        public Vector2 Size;
        public Color Tint;
        public float Age;
        public float Lifetime;
        public float Expansion;
    }

    private readonly Puff[] puffs = new Puff[144];
    private CombatActor player;
    private Sprite dustSprite;
    private Sprite sparkSprite, softGrain;
    private Sprite star;
    private Sprite arrowSprite;
    private const float BodyHeight = 1.56f;
    private int shellFill;
    private ElementType shellElement = ElementType.Water;
    private readonly Sprite[] shell = new Sprite[4];
    private readonly LineRenderer[] streams = new LineRenderer[14];
    private struct Gust
    {
        public float born, duration, lane, release, thickness, bend;
        public Color tint;
    }
    private readonly Gust[] gusts = new Gust[14];
    private readonly System.Random visualRandom = new System.Random();
    private SpriteRenderer wave;
    private Transform body;
    private Lind.CapeHero.CapeHeroFacing facing;
    private Vector2 previousFacing;
    private Material additive;
    private Texture2D streamFalloff;
    private float sprintAge, nextStar, nextPowder;
    private float Sample() => (float)visualRandom.NextDouble();
    private static readonly Color WindHighlight = new Color32(255, 248, 223, 255);

    private SpriteRenderer arrow;
    private Vector2 previousPosition;
    private float remainingDistance;
    private int nextPuff;

    private void Awake()
    {
        player = GetComponent<CombatActor>();
        previousPosition = transform.position;
        var character = GetComponentInChildren<SpriteRenderer>();
        dustSprite = CreateSprite(DustDensity);
        sparkSprite = CreateSprite(SparkDensity);
        softGrain = CreateSprite(p => Mathf.Exp(-23f * (p - Vector2.one * .5f).sqrMagnitude));
        arrowSprite = CreateSprite(ArrowPixel);
        facing = GetComponentInChildren<Lind.CapeHero.CapeHeroFacing>();
        body = facing != null ? facing.transform : transform;
        additive = new Material(Resources.Load<Shader>("SprintAdditive"));
        streamFalloff = new Texture2D(1,32,TextureFormat.RGBA32,false) { wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < 32; y++)
        {
            float d = (y - 15.5f) / 15.5f;
            streamFalloff.SetPixel(0,y,new Color(1,1,1,Mathf.Exp(-5f*d*d)));
        }
        streamFalloff.Apply(false,true);
        additive.mainTexture = streamFalloff;
        wave = CreateIndicator("SprintDome", null, character, 3);
        star = CreateSprite(p => {
            Vector2 v = p - Vector2.one * .5f;
            return Mathf.Clamp01(1.5f - 2.2f * (Mathf.Sqrt(Mathf.Abs(v.x)) + Mathf.Sqrt(Mathf.Abs(v.y))));
        });
        for (int i = 0; i < streams.Length; i++)
        {
            var line = new GameObject("WindStream").AddComponent<LineRenderer>();
            line.transform.SetParent(wave.transform, false);
            line.useWorldSpace = false;
            line.sharedMaterial = additive;
            line.sortingLayerID = wave.sortingLayerID;
            line.sortingOrder = wave.sortingOrder + 1;
            line.positionCount = 28;
            line.widthCurve = new AnimationCurve(new Keyframe(0,.08f),new Keyframe(.12f,1f),new Keyframe(1,.34f));
            line.enabled = false;
            streams[i] = line;
        }
        arrow = CreateIndicator("SprintDirection", arrowSprite, null, -1);
        // The ground is below Default/-1; character sprites draw above it.

        for (int i = 0; i < puffs.Length; i++)
        {
            var puffObject = new GameObject("SprintEffect");
            puffObject.transform.SetParent(transform, false);
            var renderer = puffObject.AddComponent<SpriteRenderer>();
            renderer.enabled = false;
            if (character != null)
            {
                renderer.sortingLayerID = character.sortingLayerID;
                renderer.sortingOrder = character.sortingOrder - 1;
            }

            puffs[i] = new Puff { Renderer = renderer };
        }
    }

    private void LateUpdate()
    {
        Vector2 position = transform.position;
        Vector2 movement = position - previousPosition;
        float distance = movement.magnitude;
        var flow = GameFlowManager.Instance;
        bool playing = flow == null || flow.currentState == GameFlowManager.FlowState.Playing;
        bool reset = !playing || distance >= 1f;

        bool sprinting = !reset && player.IsSprintingForEffects;
        var armor = player.Card(EquipmentSlotType.Armor);
        int level = armor?.equipmentType == EquipmentType.Boots
            ? Mathf.Clamp(armor.enhanceLevel, 0, EquipmentUpgradeManager.MaxEnhanceLevel)
            : 0;
        float strength = level / (float)EquipmentUpgradeManager.MaxEnhanceLevel;
        ElementType element = level > 0 ? armor.element : ElementType.None;
        Color accent = GetBootColor(element);
        Vector2 forward = facing != null ? facing.VisualFacingDirection : player.SprintDirection.normalized;
        if (Vector2.Dot(previousFacing, forward) < .99f)
            foreach (Puff puff in puffs) puff.Renderer.enabled = false;
        previousFacing = forward;
        UpdateIndicators(playing, sprinting, level, accent, element, forward);

        if (!sprinting)
        {
            remainingDistance = 0f;
        }
        else if (distance > 0.001f)
        {
            Vector2 direction = movement / distance;
            float spacing = Mathf.Lerp(0.20f, 0.14f, strength);
            while (remainingDistance <= distance)
            {
                Vector2 foot = previousPosition + direction * remainingDistance + Vector2.down * 0.46f;
                EmitStep(foot, forward, strength, accent);
                remainingDistance += spacing;
            }
            remainingDistance -= distance;
        }

        previousPosition = position;
        foreach (Puff puff in puffs)
        {
            if (!puff.Renderer.enabled) continue;

            puff.Age += Time.deltaTime;
            if (reset || puff.Age >= puff.Lifetime)
            {
                puff.Renderer.enabled = false;
                continue;
            }

            float progress = puff.Age / puff.Lifetime;
            puff.Position += puff.Drift * Time.deltaTime;
            var visual = puff.Renderer.transform;
            visual.position = puff.Position;
            Vector2 size = puff.Size * Mathf.Lerp(1f, puff.Expansion, progress);
            visual.localScale = new Vector3(size.x, size.y, 1f);
            Color tint = puff.Tint;
            tint.a *= Mathf.SmoothStep(1f, 0f, progress);
            if (puff.Renderer.sprite == softGrain)
                tint.a *= Mathf.SmoothStep(0f, 1f, progress * 5f) * (1f - progress);
            puff.Renderer.color = tint;
        }
    }

    private void EmitStep(Vector2 foot, Vector2 direction, float strength, Color accent)
    {
        Vector2 sideways = Vector2.Perpendicular(direction);
        float spread = Random.Range(-0.16f, 0.16f);
        float size = Random.Range(0.35f, 0.56f) * Mathf.Lerp(1f, 1.45f, strength);
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        Vector2 position = foot - direction * 0.28f + sideways * spread;
        Vector2 drift = -direction * Random.Range(0.45f, 0.95f) + sideways * (spread * 2.5f);
        float lifetime = Mathf.Lerp(0.37f, 0.52f, strength);
        Color tint = Color.Lerp(Soil, LightSoil, Random.value);
        tint.a = Mathf.Lerp(0.85f, 0.96f, strength);
        Emit(dustSprite, position, drift, new Vector2(size * 1.55f, size), angle,
            tint, lifetime, 1.85f);

        if (strength >= 0.55f)
        {
            Color glint = Color.Lerp(LightSoil, accent, 0.46f);
            glint.a = strength * 0.62f;
            Emit(sparkSprite, position, drift * 1.6f, new Vector2(size * 0.76f, size * 0.24f), angle,
                glint, lifetime * 0.75f, 0.32f);
        }
    }

    private SpriteRenderer CreateIndicator(string indicatorName, Sprite sprite, SpriteRenderer character, int order)
    {
        var indicator = new GameObject(indicatorName);
        indicator.transform.SetParent(transform, false);
        var renderer = indicator.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingLayerID = character != null ? character.sortingLayerID : 0;
        renderer.sortingOrder = (character != null ? character.sortingOrder : 0) + order;
        renderer.enabled = false;
        return renderer;
    }

    private void UpdateIndicators(bool playing, bool sprinting, int level, Color accent, ElementType element, Vector2 direction)
    {
        UpdateWave(sprinting ? level : 0, element, direction);
        arrow.enabled = playing;
        if (!playing) return;
        var marker = arrow.transform;
        Vector3 center = transform.position + Vector3.down * .10f;
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        marker.SetPositionAndRotation(center + (Vector3)direction * DirectionMarkerDistance,
            Quaternion.Euler(0f, 0f, angle));
        marker.localScale = new Vector3(0.62f, 0.48f, 1f);
        arrow.color = Color.Lerp(accent, WindHighlight, 0.84f);
    }

    // V 모양 설정 (k: 0 = 앞 꼭짓점, 1 = 뒤)
    private const float VNose = .78f;    // 앞끝 위치
    private const float VBack = -.75f;   // 뒤끝 위치
    private const float VSpread = .69f;  // 벌어지는 폭
    private const float VBulge = 5.1f;   // 옆 볼록함 (1이면 직선 V)

    private static float VHalf(float k) =>
        VSpread * (1f - Mathf.Pow(1f - Mathf.Clamp01(k), VBulge));

    private static float VSlope(float k) =>
        VSpread * VBulge * Mathf.Pow(1f - k, VBulge - 1f);

    private static (Color rim, Color mist, Color star) WindPalette(ElementType element) => element switch
    {
        ElementType.Fire => (new Color32(255,72,26,255), new Color32(255,143,94,255), new Color32(255,192,128,255)),
        ElementType.Earth => (new Color32(232,151,42,255), new Color32(248,203,117,255), new Color32(255,229,165,255)),
        ElementType.Wind => (new Color32(58,244,132,255), new Color32(157,251,190,255), new Color32(204,255,218,255)),
        _ => (new Color32(143,227,255,255), new Color32(212,237,250,255), new Color(.88f,1,1,1))
    };

    private void UpdateWave(int level, ElementType element, Vector2 forward)
    {
        wave.enabled = level > 0;
        if (!wave.enabled)
        {
            if (sprintAge > 0f)
                foreach (var line in streams) line.enabled = false;
            sprintAge = nextStar = nextPowder = 0f;
            return;
        }
        // Only the palette and fill are baked into the animation frames.
        int fill = Mathf.Clamp(level - 3, 0, 3);
        if (shellElement != element || shellFill != fill)
        {
            shellElement = element;
            shellFill = fill;
            for (int i = 0; i < shell.Length; i++)
            {
                ReleaseSprite(shell[i]);
                shell[i] = null;
            }
            sprintAge = nextStar = nextPowder = 0f;
        }
        var palette = WindPalette(element);
        float before = sprintAge;
        sprintAge += Time.deltaTime;
        Vector3 center = body.position + Vector3.up * (.5f * BodyHeight - .5f * body.lossyScale.y);
        float angle = Mathf.Atan2(forward.y, forward.x) * Mathf.Rad2Deg;
        wave.transform.SetPositionAndRotation(center, Quaternion.Euler(0, 0, angle));
        wave.transform.localScale = Vector3.one * (BodyHeight * 1.5f);
        int frame = Mathf.FloorToInt(sprintAge * 20f) % shell.Length;
        if (shell[frame] == null) shell[frame] = CreateShell(frame, palette.rim, palette.mist, fill / 3f);
        wave.sprite = shell[frame];
        wave.color = new Color(1, 1, 1, Mathf.Min(level, 3) * .33f);

        // Emission ends early. The detached segment continues down the flank.
        int count = level switch { 7 => 4, 8 => 9, 9 => streams.Length, _ => 0 };
        for (int i = 0; i < streams.Length; i++)
        {
            var line = streams[i];
            bool start = !line.enabled || before == 0f;
            line.enabled = i < count;
            if (!line.enabled) continue;
            ref Gust g = ref gusts[i];
            if (start || sprintAge >= g.born + g.duration)
            {
                g.duration = .23f + .16f * Sample();
                g.born = sprintAge - (start ? Mathf.Repeat(i * .381966f, 1f) * g.duration : 0f);
                g.release = .16f + .56f * Sample();
                g.thickness = Mathf.Lerp(.075f, .164f, Sample());
                // Alternate the central flow and the flanks independently on each side.
                float side = i % 2 == 0 ? 1f : -1f;
                g.lane = side * (i % 4 < 2 ? .025f + .39f * Sample() : .47f + .49f * Sample());
                g.tint = Sample() < .5f ? palette.rim : new Color32(255,191,41,255);
                g.bend = .12f + .35f * Sample();
            }
            float t = (sprintAge - g.born) / g.duration;
            float tail = Mathf.Max(0f, t - g.release);
            float fade = Mathf.SmoothStep(0,1,t * 11f) * (1f - Mathf.SmoothStep(0,1,(t-.62f)/.38f));
            Color tint = g.tint;
            float erosion = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.41f,.9f,t));
            tint.a = fade * .92f * (1f - .68f * erosion);
            line.startColor = tint;
            tint.a = 0f;
            line.endColor = tint;
            line.widthMultiplier = g.thickness * (1f - .32f * erosion);
            for (int j = 0; j < line.positionCount; j++)
            {
                float phase = Mathf.Lerp(tail,t,j / (line.positionCount - 1f));
                float k = phase * (1.65f - .65f * phase);
                float x = Mathf.Lerp(VNose,VBack,k);
                float lane = Mathf.Clamp(g.lane * (1f + g.bend * (.48f - k)), -.92f, .92f);
                float y = lane * VHalf(k);
                line.SetPosition(j, new Vector3(x,y,0) * .5f);
            }
        }

        if (level < 7) return;
        // Let the full width of the veil and individual gusts dissolve into the same wake.
        Vector2 lateral = Vector2.Perpendicular(forward);
        Vector2 delta = (Vector2)transform.position - previousPosition;
        float dt = Mathf.Max(.001f, Time.deltaTime);
        nextPowder = Mathf.Max(nextPowder, before);
        while (nextPowder <= sprintAge)
        {
            Vector2 origin = (Vector2)center - delta * ((sprintAge-nextPowder)/dt);
            Vector2 carry = forward * (Mathf.Min(delta.magnitude / dt, 13f) * .27f);
            int bands = level - 2;
            for (int j = 0; j < bands; j++)
            {
                float k = .56f + .33f * Sample();
                float lane = 2f * (j + Sample()) / bands - 1f;
                Vector2 point = origin + BodyHeight * .75f *
                    (forward * Mathf.Lerp(VNose,VBack,k) + lateral * (VHalf(k)*lane));
                ShedMist(point, carry, lateral, Color.Lerp(palette.rim,Color.white,Sample()),angle);
            }
            for (int i = 0; i < count; i++)
            {
                ref Gust gust = ref gusts[i];
                float age = (sprintAge - gust.born) / gust.duration;
                if (age < .42f || age > .91f || Sample() > .58f) continue;
                var line = streams[i];
                int knot = Mathf.RoundToInt(Mathf.Lerp(6,23,Sample()));
                Vector2 point = line.transform.TransformPoint(line.GetPosition(knot));
                ShedMist(point + origin - (Vector2)center, carry, lateral, gust.tint, angle);
            }
            nextPowder += .043f - (level - 6) * .003f;
        }

        if (sprintAge >= nextStar)
        {
            float side = Sample() < .5f ? -1f : 1f;
            Vector2 point = (Vector2)center + Vector2.Perpendicular(forward) * side * (.7f + .2f * Sample())
                - forward * (.24f + .58f * Sample());
            Emit(star, point, -forward * .5f, Vector2.one * (.28f + .16f * Sample()), 15f * Sample(),
                palette.star, .19f, .25f);
            nextStar = sprintAge + .08f + .19f * Sample();
        }
    }

    // V자 윤곽과 반투명 막을 한 장의 그림으로 생성
    private static Sprite CreateShell(int frame, Color sky, Color mist, float fill)
    {
        const int n = 208;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var pixels = new Color32[n * n];

        float phase = frame * Mathf.PI * .5f;
        float length = VNose - VBack;
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float u = (x + .5f) * 2 / n - 1f, v = (y + .5f) * 2 / n - 1f;
                u *= 1.3f; v *= 1.3f;
                float k = (VNose - u) / length;
                float noise = Mathf.Sin(13 * u + 9 * v + phase) * Mathf.Sin(17 * v - 7 * u - phase);

                // d: V 윤곽까지의 거리 (안쪽은 음수)
                // Clip the leading edge to the actual V, reserving soft spill for the wake.
                if (k < 0f) continue;
                float slope = VSlope(Mathf.Clamp01(k)) / length;
                float d = (Mathf.Abs(v) - VHalf(k)) / Mathf.Sqrt(1f + slope * slope);
                float rearSoftness = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.46f,.8f,k));
                float mask = Mathf.Lerp(Mathf.Clamp01(.5f - d * 80f), 1f, rearSoftness);
                // Keep the crest on the original V. Only the surrounding mist billows.
                float cloud = Mathf.PerlinNoise(3f + u * 3f + .16f * Mathf.Cos(phase),
                    5f + v * 5f + .16f * Mathf.Sin(phase)) - .5f;
                float edge = d + .056f * cloud + .012f * noise;
                float along = Mathf.Clamp01(k);
                float width = Mathf.Lerp(.066f, .009f, Mathf.Pow(along,.78f));
                float inside = d + .36f * width * (1f - rearSoftness);
                float rim = Mathf.Exp(-inside*inside / (width*width));
                float strength = 1f - Mathf.SmoothStep(0,1,Mathf.InverseLerp(.08f,.91f,along));
                float veil = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-.12f,.17f,edge));
                float halo = Mathf.Exp(-edge*edge/.023f);
                float fog = Mathf.Clamp01(.47f + .21f * cloud + .035f * noise);
                float breakup = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.44f,.9f,k));
                float tail = 1f - Mathf.SmoothStep(0,1,Mathf.InverseLerp(.31f,1.05f,k + cloud*.21f));
                tail *= 1f - breakup * (.32f + .2f * noise + .4f * cloud);
                Color c = Color.Lerp(mist, sky, .76f*halo);
                c = Color.Lerp(c, Color.white, rim*(.58f + .42f*strength));
                float shield = Mathf.Min(.97f, fog*veil + (.12f + .34f*strength)*halo + (.18f + .37f*strength)*rim);
                float outline = .97f * rim * (.5f + .5f * strength);
                c.a = Mathf.Lerp(outline, shield, fill) * tail * mask;
                pixels[y * n + x] = c;
            }
        tex.SetPixels32(pixels);
        tex.Apply(false, true);
        return Sprite.Create(tex, new Rect(0, 0, n, n), Vector2.one * .5f, 160f, 0, SpriteMeshType.FullRect);
    }
    private void ShedMist(Vector2 point, Vector2 carry, Vector2 lateral, Color tint, float angle)
    {
        float scatter = Sample() * 2f - 1f;
        Vector2 drift = carry + lateral * (scatter * 1.6f) - Vector2.Perpendicular(lateral) * (Sample() - .8f);
        float size = .085f + .13f * Sample();
        tint.a = Mathf.Lerp(.41f,.19f,Mathf.InverseLerp(.085f,.215f,size));
        Emit(softGrain, point, drift, new Vector2(size*1.2f,size), angle,
            tint, .16f + .13f * Sample(), 1.36f);
    }

    private void Emit(Sprite sprite, Vector2 position, Vector2 drift, Vector2 size, float angle,
        Color tint, float lifetime, float expansion)
    {
        Puff puff = puffs[nextPuff];
        nextPuff = (nextPuff + 1) % puffs.Length;
        puff.Position = position;
        puff.Drift = drift;
        puff.Size = size;
        puff.Tint = tint;
        puff.Age = 0f;
        puff.Lifetime = lifetime;
        puff.Expansion = expansion;

        var visual = puff.Renderer.transform;
        visual.position = position;
        visual.localScale = new Vector3(size.x, size.y, 1f);
        visual.localRotation = Quaternion.Euler(0f, 0f, angle);
        puff.Renderer.sprite = sprite;
        puff.Renderer.color = tint;
        puff.Renderer.enabled = true;
    }

    private static Color GetBootColor(ElementType element) => element switch
    {
        ElementType.Fire => new Color32(255, 119, 57, 255),
        ElementType.Water => new Color32(108, 201, 255, 255),
        ElementType.Wind => new Color32(143, 235, 155, 255),
        ElementType.Earth => new Color32(252, 188, 78, 255),
        _ => LightSoil
    };

    private static Sprite CreateSprite(System.Func<Vector2, float> density) =>
        CreateSprite(point => new Color32(255, 255, 255, (byte)(255f * density(point))));

    private static Sprite CreateSprite(System.Func<Vector2, Color32> sample)
    {
        var texture = new Texture2D(TextureSize, TextureSize, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };
        var pixels = new Color32[TextureSize * TextureSize];
        for (int y = 0; y < TextureSize; y++)
        {
            for (int x = 0; x < TextureSize; x++)
            {
                Vector2 point = new Vector2(x + 0.5f, y + 0.5f) / TextureSize;
                pixels[y * TextureSize + x] = sample(point);
            }
        }

        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        return Sprite.Create(texture, new Rect(0f, 0f, TextureSize, TextureSize),
            new Vector2(0.5f, 0.5f), TextureSize);
    }

    private static float DustDensity(Vector2 point)
    {
        float body = CloudLobe(point, new Vector2(0.45f, 0.46f), 0.38f);
        float top = CloudLobe(point, new Vector2(0.62f, 0.62f), 0.26f);
        float tail = CloudLobe(point, new Vector2(0.27f, 0.51f), 0.22f);
        return Mathf.Max(body, Mathf.Max(top, tail));
    }

    private static float CloudLobe(Vector2 point, Vector2 center, float radius) =>
        1f - Mathf.SmoothStep(0.35f, 1f, Vector2.Distance(point, center) / radius);

    private static float SparkDensity(Vector2 point)
    {
        Vector2 center = point - new Vector2(0.5f, 0.5f);
        float diamond = Mathf.Abs(center.x) * 2.15f + Mathf.Abs(center.y) * 2.6f;
        return 1f - Mathf.SmoothStep(0f, 1f, diamond);
    }

    private static Color32 ArrowPixel(Vector2 point)
    {
        // Fold both arms onto one segment, then draw a bright core with a dark outline.
        Vector2 tip = new Vector2(.85f, 0f);
        Vector2 arm = new Vector2(-.37f, .30f);
        Vector2 offset = new Vector2(point.x, Mathf.Abs(point.y - .5f)) - tip;
        float along = Mathf.Clamp01(Vector2.Dot(offset, arm) / arm.sqrMagnitude);
        float outlineDistance = (offset - arm * along).magnitude - .058f;
        outlineDistance = Mathf.Min(outlineDistance, DirectionDotDistance(point, .13f, .032f));
        outlineDistance = Mathf.Min(outlineDistance, DirectionDotDistance(point, .28f, .041f));
        outlineDistance = Mathf.Min(outlineDistance, DirectionDotDistance(point, .43f, .049f));

        const float edge = .018f;
        float core = 1f - Mathf.SmoothStep(0f, 1f, outlineDistance / edge);
        float alpha = 1f - Mathf.SmoothStep(0f, 1f, (outlineDistance - .021f) / edge);
        Color fill = Color.Lerp(new Color32(54, 37, 24, 255), Color.white, core);
        fill.a = alpha;
        return fill;
    }

    private static float DirectionDotDistance(Vector2 point, float x, float radius) =>
        Vector2.Distance(point, new Vector2(x, .5f)) - radius;

    private void OnDestroy()
    {
        ReleaseSprite(dustSprite);
        ReleaseSprite(sparkSprite);
        ReleaseSprite(softGrain);
        foreach (var sprite in shell) ReleaseSprite(sprite);


        ReleaseSprite(star);
        ReleaseSprite(arrowSprite);
        Destroy(streamFalloff);
        Destroy(additive);
    }

    private static void ReleaseSprite(Sprite sprite)
    {
        if (sprite == null) return;
        Destroy(sprite.texture);
        Destroy(sprite);
    }
}
