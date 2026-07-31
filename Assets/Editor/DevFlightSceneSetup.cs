using Flight;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// 技術検証用: プレースホルダー機体・検証用地面・ランドマーク・追従カメラ・HUDを
/// ミニ東京テストデータの南側クラスタ(多摩川エリア)に配置する開発メニュー。
/// 何度実行してもやり直せるよう、既存の生成物は削除してから作り直す。
/// </summary>
public static class DevFlightSceneSetup
{
    private const string MaterialDir = "Assets/Materials/Dev";

    [MenuItem("Flight/Dev/Setup Flight Validation Scene")]
    public static void Setup()
    {
        foreach (var name in new[] { "PlayerPlane", "Landmarks", "DevGround", "DevFlightHud" })
        {
            var old = GameObject.Find(name);
            if (old != null) Object.DestroyImmediate(old);
        }

        // プレースホルダー機体(実寸: 全長約9m・翼幅約11mの小型機を想定)
        var plane = CreatePlaceholderPlane();
        plane.transform.SetPositionAndRotation(new Vector3(2243f, 120f, -17600f), Quaternion.identity);

        // 検証用の仮の床(テストデータには地形が部分的にしかないため)
        var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "DevGround";
        ground.transform.position = new Vector3(2000f, 0f, -16500f);
        ground.transform.localScale = new Vector3(600f, 1f, 600f);
        ground.GetComponent<Renderer>().sharedMaterial =
            MakeMaterial("DevGround", new Color(0.36f, 0.42f, 0.33f));

        // ランドマーク2箇所(初期機首方位の真っ直ぐ先に配置し、自動巡航でも発見フローが検証できるようにする)
        var landmarksRoot = new GameObject("Landmarks");
        CreateLandmark(landmarksRoot.transform, "多摩川(テストデータ)",
            "洪水想定区域ポリゴンが川面のように見えるエリア", new Vector3(2243f, 120f, -16644f));
        CreateLandmark(landmarksRoot.transform, "町並み(テストデータ)",
            "建物と道路がある小さな一角", new Vector3(2200f, 110f, -16150f));

        // カメラを追従化
        var cam = Camera.main;
        if (cam != null)
        {
            var follow = cam.GetComponent<PlaneCamera>();
            if (follow == null) follow = cam.gameObject.AddComponent<PlaneCamera>();
            follow.SetTarget(plane.transform);
            cam.farClipPlane = 20000f;
            EditorUtility.SetDirty(cam.gameObject);
        }

        // HUD
        var hud = new GameObject("DevFlightHud").AddComponent<DevFlightHud>();
        hud.SetPlane(plane.GetComponent<PlaneController>());

        var scene = EditorSceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[DevFlightSceneSetup] セットアップ完了(シーン保存済み)");
    }

    private static GameObject CreatePlaceholderPlane()
    {
        var root = new GameObject("PlayerPlane") { tag = "Player" };

        var body = MakeMaterial("DevPlaneBody", new Color(0.92f, 0.92f, 0.95f));
        var accent = MakeMaterial("DevPlaneAccent", new Color(0.85f, 0.15f, 0.15f));

        AddPart(root, PrimitiveType.Capsule, "Fuselage",
            new Vector3(0f, 0f, 0f), new Vector3(90f, 0f, 0f), new Vector3(1.2f, 4f, 1.2f), body);
        AddPart(root, PrimitiveType.Cube, "Wing",
            new Vector3(0f, 0.2f, 0.5f), Vector3.zero, new Vector3(11f, 0.15f, 2f), accent);
        AddPart(root, PrimitiveType.Cube, "TailWing",
            new Vector3(0f, 0.4f, -3.5f), Vector3.zero, new Vector3(4f, 0.12f, 1.2f), accent);
        AddPart(root, PrimitiveType.Cube, "TailFin",
            new Vector3(0f, 1.0f, -3.6f), Vector3.zero, new Vector3(0.15f, 1.4f, 1.2f), accent);
        AddPart(root, PrimitiveType.Sphere, "Nose",
            new Vector3(0f, 0f, 4.1f), Vector3.zero, new Vector3(1.1f, 1.1f, 0.8f), accent);

        // 飛行機雲(機体後方下部から伸ばす)
        var contrail = new GameObject("Contrail");
        contrail.transform.SetParent(root.transform, false);
        contrail.transform.localPosition = new Vector3(0f, -0.3f, -4f);
        var trailRenderer = contrail.AddComponent<TrailRenderer>();
        var contrailMat = SaveMaterialAsset(
            () => new Material(Shader.Find("Sprites/Default")), "DevContrail");
        // 白い芯+柔らかい縁(横方向のみフェードするテクスチャ)。既存マテリアルにも反映されるよう毎回設定
        contrailMat.mainTexture = EnsureContrailTexture();
        EditorUtility.SetDirty(contrailMat);
        trailRenderer.sharedMaterial = contrailMat;
        contrail.AddComponent<PlaneContrail>();

        var rb = root.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;

        var col = root.AddComponent<BoxCollider>();
        col.size = new Vector3(11f, 2f, 9f);

        root.AddComponent<PlaneController>();

        // 発見時のバースト演出(白い閃光+緑の放射レイが機体へ吸い込まれる)
        var burstSpawner = root.AddComponent<DiscoveryBurstSpawner>();
        var glowMat = SaveMaterialAsset(
            () => new Material(Shader.Find("Sprites/Default")), "DevBurstGlow");
        glowMat.mainTexture = EnsureBurstGlowTexture();
        EditorUtility.SetDirty(glowMat);
        var raysMat = SaveMaterialAsset(
            () => new Material(Shader.Find("Sprites/Default")), "DevBurstRays");
        raysMat.mainTexture = EnsureBurstRaysTexture();
        EditorUtility.SetDirty(raysMat);
        burstSpawner.Bind(glowMat, raysMat);

        return root;
    }

    /// <summary>バースト中心の柔らかい閃光テクスチャを生成して保存する。</summary>
    private static Texture2D EnsureBurstGlowTexture()
    {
        return EnsureGeneratedTexture("BurstGlow", 256, (x, y) =>
        {
            float d = Mathf.Sqrt((x - 127.5f) * (x - 127.5f) + (y - 127.5f) * (y - 127.5f)) / 127.5f;
            return new Color(1f, 1f, 1f, Mathf.Pow(Mathf.Clamp01(1f - d), 1.8f));
        });
    }

    /// <summary>放射状のレイ(スピード線風)テクスチャを生成して保存する。色はマテリアル側で着ける。</summary>
    private static Texture2D EnsureBurstRaysTexture()
    {
        const int rayCount = 18;
        return EnsureGeneratedTexture("BurstRays", 512, (x, y) =>
        {
            float dx = x - 255.5f, dy = y - 255.5f;
            float d = Mathf.Sqrt(dx * dx + dy * dy) / 255.5f;
            if (d >= 1f || d < 0.1f) return Color.clear;

            float sector = (Mathf.Atan2(dy, dx) / (2f * Mathf.PI) + 0.5f) * rayCount;
            int rayIndex = Mathf.FloorToInt(sector);
            float s = Mathf.Abs(sector - rayIndex - 0.5f) * 2f; // レイ中心0→境界1
            // レイごとに長さを擬似乱数で変える
            float rand = Mathf.Abs(Mathf.Sin(rayIndex * 12.9898f) * 43758.5453f) % 1f;
            float length = 0.55f + 0.45f * rand;

            float across = Mathf.Pow(Mathf.Clamp01(1f - s / 0.4f), 2f);      // 細い針状
            float fadeIn = Mathf.Clamp01((d - 0.1f) / 0.12f);                // 中心の穴
            float fadeOut = Mathf.Clamp01((length - d) / (length * 0.4f));   // 先端で消える
            return new Color(1f, 1f, 1f, across * fadeIn * fadeOut);
        });
    }

    private static void AddPart(GameObject parent, PrimitiveType type, string name,
        Vector3 localPos, Vector3 localEuler, Vector3 localScale, Material mat)
    {
        var part = GameObject.CreatePrimitive(type);
        part.name = name;
        // 子パーツ自体のコリジョンは不要(当たり判定はルートのBoxColliderに集約)
        Object.DestroyImmediate(part.GetComponent<Collider>());
        part.transform.SetParent(parent.transform, false);
        part.transform.localPosition = localPos;
        part.transform.localEulerAngles = localEuler;
        part.transform.localScale = localScale;
        part.GetComponent<Renderer>().sharedMaterial = mat;
    }

    private static void CreateLandmark(Transform parent, string name, string desc, Vector3 position)
    {
        var go = new GameObject($"Landmark_{name}");
        go.transform.SetParent(parent, false);
        go.transform.position = position;

        var col = go.AddComponent<SphereCollider>();
        col.isTrigger = true;
        col.radius = 80f;

        var lm = go.AddComponent<Landmark>();
        lm.Initialize(name, desc);

        // iポイント風マーカー(ペラペラの円盤ビルボード+波紋リング)
        var billboard = new GameObject("Marker");
        billboard.transform.SetParent(go.transform, false);
        var marker = billboard.AddComponent<LandmarkMarker>();

        var disc = GameObject.CreatePrimitive(PrimitiveType.Quad);
        disc.name = "Disc";
        Object.DestroyImmediate(disc.GetComponent<Collider>());
        disc.transform.SetParent(billboard.transform, false);
        disc.transform.localScale = Vector3.one * 28f;
        var discMat = SaveMaterialAsset(
            () => new Material(Shader.Find("Sprites/Default")), "DevIPointDisc");
        discMat.mainTexture = EnsureIPointDiscTexture();
        EditorUtility.SetDirty(discMat);
        disc.GetComponent<Renderer>().sharedMaterial = discMat;

        var ringsRoot = new GameObject("Rings");
        ringsRoot.transform.SetParent(billboard.transform, false);
        var ringMat = SaveMaterialAsset(
            () => new Material(Shader.Find("Sprites/Default")), "DevIPointRing");
        ringMat.mainTexture = EnsureIPointRingTexture();
        ringMat.color = new Color(0.25f, 0.55f, 1f, 0.85f);
        EditorUtility.SetDirty(ringMat);
        for (int i = 0; i < 3; i++)
        {
            var ring = GameObject.CreatePrimitive(PrimitiveType.Quad);
            ring.name = $"Ring{i}";
            Object.DestroyImmediate(ring.GetComponent<Collider>());
            ring.transform.SetParent(ringsRoot.transform, false);
            // ディスクより少し奥に重ねる(ビルボードの向き基準でカメラから見て背面側)
            ring.transform.localPosition = new Vector3(0f, 0f, 0.5f + 0.1f * i);
            ring.GetComponent<Renderer>().sharedMaterial = ringMat;
            var ripple = ring.AddComponent<RingRipple>();
            ripple.SetPhase(i / 3f);
        }

        // 取得時の溶解グローは機体バーストと同じグローテクスチャを使い回す
        var dissolveGlowMat = SaveMaterialAsset(
            () => new Material(Shader.Find("Sprites/Default")), "DevBurstGlow");
        dissolveGlowMat.mainTexture = EnsureBurstGlowTexture();
        marker.Bind(disc.GetComponent<Renderer>(), ringsRoot, dissolveGlowMat);
    }

    /// <summary>iポイントの円盤テクスチャ(白い円盤+緑のiマーク)を生成して保存する。</summary>
    private static Texture2D EnsureIPointDiscTexture()
    {
        return EnsureGeneratedTexture("IPointDisc", 512, (x, y) =>
        {
            const float cx = 255.5f, cy = 255.5f, discR = 235f;
            float d = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
            float alpha = Mathf.Clamp01((discR - d) / 3f);
            if (alpha <= 0f) return Color.clear;

            var green = new Color(0.05f, 0.47f, 0.33f, 1f);
            var rim = new Color(0.72f, 0.87f, 0.82f, 1f);
            Color c = Color.white;

            // 縁の淡いリム
            if (d > discR - 14f && d < discR - 3f) c = rim;

            // 「i」のドット(上の丸)
            float dotD = Mathf.Sqrt((x - 256f) * (x - 256f) + (y - 352f) * (y - 352f));
            bool glyph = dotD < 42f;
            // 幹(縦棒)
            glyph |= x > 219f && x < 293f && y > 140f && y < 302f;
            // 上のセリフ(左に張り出し)
            glyph |= x > 182f && x < 293f && y > 268f && y < 302f;
            // 下のセリフ(ベース)
            glyph |= x > 188f && x < 324f && y > 140f && y < 176f;
            if (glyph) c = green;

            c.a = alpha;
            return c;
        });
    }

    /// <summary>iポイントの波紋リングテクスチャ(二重円、白。色はマテリアルで着ける)を生成して保存する。</summary>
    private static Texture2D EnsureIPointRingTexture()
    {
        return EnsureGeneratedTexture("IPointRing", 512, (x, y) =>
        {
            const float cx = 255.5f, cy = 255.5f;
            float d = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
            float outer = Mathf.Clamp01(1f - Mathf.Abs(d - 200f) / 16f);
            float inner = Mathf.Clamp01(1f - Mathf.Abs(d - 158f) / 8f) * 0.8f;
            float a = Mathf.Max(outer, inner);
            return new Color(1f, 1f, 1f, a);
        });
    }

    private static Material MakeMaterial(string name, Color color)
    {
        var mat = SaveMaterialAsset(
            () => new Material(Shader.Find("Universal Render Pipeline/Lit")), name);
        mat.color = color;
        return mat;
    }

    /// <summary>
    /// 飛行機雲用のテクスチャを生成して保存する(横方向=幅方向だけ中心から縁へアルファが落ちる白)。
    /// </summary>
    private static Texture2D EnsureContrailTexture()
    {
        return EnsureGeneratedTexture("ContrailCross", 64, (x, y) =>
        {
            float t = Mathf.Abs(y - 31.5f) / 31.5f; // 中心0→縁1
            return new Color(1f, 1f, 1f, Mathf.Pow(1f - t, 1.5f));
        });
    }

    /// <summary>ピクセル関数からテクスチャを生成してPNGとして保存する。既存があればそれを再利用する。</summary>
    private static Texture2D EnsureGeneratedTexture(string name, int size, System.Func<int, int, Color> pixel)
    {
        const string dir = "Assets/Textures/Dev";
        string path = $"{dir}/{name}.png";
        var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (existing != null) return existing;

        if (!AssetDatabase.IsValidFolder("Assets/Textures"))
            AssetDatabase.CreateFolder("Assets", "Textures");
        if (!AssetDatabase.IsValidFolder(dir))
            AssetDatabase.CreateFolder("Assets/Textures", "Dev");

        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                tex.SetPixel(x, y, pixel(x, y));
        tex.Apply();
        System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path);
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    /// <summary>マテリアルをアセットとして保存する。既存があればそれを再利用する。</summary>
    private static Material SaveMaterialAsset(System.Func<Material> factory, string name)
    {
        if (!AssetDatabase.IsValidFolder("Assets/Materials"))
            AssetDatabase.CreateFolder("Assets", "Materials");
        if (!AssetDatabase.IsValidFolder(MaterialDir))
            AssetDatabase.CreateFolder("Assets/Materials", "Dev");

        string path = $"{MaterialDir}/{name}.mat";
        var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null) return existing;

        var mat = factory();
        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }
}
