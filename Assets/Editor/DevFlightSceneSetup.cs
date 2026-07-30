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
        return root;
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

        // 目印の球(iポイント風)
        var marker = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        marker.name = "Marker";
        Object.DestroyImmediate(marker.GetComponent<Collider>());
        marker.transform.SetParent(go.transform, false);
        marker.transform.localScale = Vector3.one * 30f;
        marker.GetComponent<Renderer>().sharedMaterial =
            MakeMaterial("DevLandmark", new Color(1f, 0.85f, 0.1f));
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
        const string dir = "Assets/Textures/Dev";
        const string path = dir + "/ContrailCross.png";
        var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (existing != null) return existing;

        if (!AssetDatabase.IsValidFolder("Assets/Textures"))
            AssetDatabase.CreateFolder("Assets", "Textures");
        if (!AssetDatabase.IsValidFolder(dir))
            AssetDatabase.CreateFolder("Assets/Textures", "Dev");

        const int height = 64;
        var tex = new Texture2D(4, height, TextureFormat.RGBA32, false);
        for (int y = 0; y < height; y++)
        {
            float t = Mathf.Abs(y - (height - 1) * 0.5f) / ((height - 1) * 0.5f); // 中心0→縁1
            float a = Mathf.Pow(1f - t, 1.5f);
            var c = new Color(1f, 1f, 1f, a);
            for (int x = 0; x < 4; x++) tex.SetPixel(x, y, c);
        }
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
