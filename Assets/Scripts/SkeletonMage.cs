using UnityEngine;

internal static class SkeletonMage
{
    internal const string EnemyName = "SkeletonMage";
    static Sprite[,] frames;
    static Sprite orb;

    internal static Sprite[,] Frames()
    {
        if (frames != null && frames[0,0]) return frames;
        var sheet = Resources.Load<Texture2D>("SkeletonMageAtlas");
        if (!sheet) return null;
        // Cell boundaries and skull centres measured on the 1122 x 1402 sheet.
        int[] x = { 30, 288, 551, 814, 1108 };
        int[] top = { 5, 278, 554, 830, 1103, 1383 };
        int[] axis = { 151, 415, 683, 951 };
        float sx = sheet.width / 1122f, sy = sheet.height / 1402f;
        frames = new Sprite[5,4];
        for (int row = 0; row < 5; row++)
        for (int col = 0; col < 4; col++)
        {
            var rect = new Rect(x[col]*sx, sheet.height-top[row+1]*sy,
                (x[col+1]-x[col])*sx, (top[row+1]-top[row])*sy);
            var pivot = new Vector2((axis[col]-x[col])*sx/rect.width, 69*sy/rect.height);
            var pose = Sprite.Create(sheet,rect,pivot,156f*sy,0,SpriteMeshType.FullRect);
            pose.name = $"Mage_{row}_{col}";
            frames[row,col] = pose;
        }
        return frames;
    }

    internal static Sprite Orb
    {
        get
        {
            if (orb) return orb;
            const int n = 96;
            var tex = new Texture2D(n,n,TextureFormat.RGBA32,false) { wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[n*n];
            for (int y=0; y<n; y++)
            for (int x=0; x<n; x++)
            {
                var p = new Vector2(x+.5f,y+.5f)*(2f/n)-Vector2.one;
                float r = p.magnitude;
                Color c = Color.Lerp(new Color(1,.94f,1),new Color(.56f,.12f,1),Mathf.SmoothStep(0,1,r/.44f));
                float ring = Mathf.Clamp01(1-Mathf.Abs(r-.45f)*34);
                c = Color.Lerp(c,new Color(1,.62f,1),ring);
                c.a = 1-Mathf.SmoothStep(0,1,(r-.38f)/.62f);
                pixels[y*n+x] = c;
            }
            tex.SetPixels32(pixels);
            tex.Apply(false,true);
            orb = Sprite.Create(tex,new Rect(0,0,n,n),Vector2.one*.5f,160f,0,SpriteMeshType.FullRect);
            return orb;
        }
    }

    internal static void Launch(Projectile shot, GameObject caster, Vector2 velocity, int damage, SpriteRenderer body)
    {
        shot.name = "Amethyst bolt";
        shot.InitEnemyMagic(caster,damage,velocity);
        var visual = shot.GetComponent<SpriteRenderer>();
        visual.sprite = Orb;
        visual.color = Color.white;
        visual.sortingLayerID = body.sortingLayerID;
        visual.sortingOrder = body.sortingOrder + 2;
        shot.GetComponent<CircleCollider2D>().radius = .13f;
        for (int i=1; i<=5; i++)
        {
            var echo = new GameObject("Violet trail").AddComponent<SpriteRenderer>();
            echo.transform.SetParent(shot.transform,false);
            echo.transform.localPosition = Vector3.left*(i*.085f);
            echo.transform.localScale = Vector3.one*(1-i*.155f);
            echo.sprite = Orb;
            echo.color = new Color(.82f,.45f,1, .68f-i*.11f);
            echo.sortingLayerID = body.sortingLayerID;
            echo.sortingOrder = body.sortingOrder+1;
        }
        GameFlowManager.Instance?.KeepFieldProjectileInside(shot.gameObject);
        Object.Destroy(shot.gameObject, 4f);
    }
}
