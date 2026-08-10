using PLATEAU.CityInfo;
using PLATEAU.Native;
using Flight;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// 臨海部(お台場・レインボーブリッジ・竹芝・豊洲)用のフライトシーンを構築する。
/// 基本セット(機体・カメラ・HUD)はDevFlightSceneSetupを流用し、
/// 海面・開始位置・実在ランドマークをこのエリア向けに置き換える。
/// ランドマーク座標は緯度経度から、インポート済み都市モデルのGeoReferenceで変換する。
/// </summary>
public static class DevWaterfrontSceneSetup
{
    // (名称, 説明, 緯度, 経度, 高度m)
    // ※ 緯度経度はDevWaterfrontImportのインポート範囲(35.615〜35.660 / 139.748〜139.802)内に収めること
    private static readonly (string name, string desc, double lat, double lon, float alt)[] Landmarks =
    {
        // --- お台場・青海エリア ---
        ("レインボーブリッジ", "芝浦とお台場を結ぶ吊り橋。全長798m。", 35.6365, 139.7632, 130f),
        ("フジテレビ本社ビル", "球体展望室がシンボルの放送局本社。", 35.6267, 139.7714, 150f),
        ("お台場海浜公園", "砂浜越しにレインボーブリッジを望む人気の公園。", 35.6300, 139.7730, 100f),
        ("自由の女神像", "お台場のシンボルとして立つパリ市公認のレプリカ像。", 35.6273, 139.7745, 100f),
        ("ダイバーシティ東京", "実物大ユニコーンガンダム立像が目印の商業施設。", 35.6251, 139.7756, 120f),
        ("潮風公園", "海沿いに芝生が広がる臨海副都心最大級の公園。", 35.6262, 139.7679, 100f),
        ("日本科学未来館", "最先端の科学技術を体験できるミュージアム。", 35.6197, 139.7768, 110f),
        ("船の科学館", "客船をかたどった建物で知られる海洋博物館。", 35.6210, 139.7716, 110f),
        ("東京国際クルーズターミナル", "大型クルーズ客船が発着する東京の海の玄関口。", 35.6190, 139.7730, 100f),
        ("テレコムセンター", "展望台を備えた臨海副都心の電波・通信拠点ビル。", 35.6167, 139.7803, 130f),

        // --- 有明・豊洲エリア ---
        ("東京ビッグサイト", "逆三角形の会議棟で有名な日本最大の展示場。", 35.6298, 139.7947, 130f),
        ("夢の大橋", "有明と青海を結ぶ世界最大級の幅を持つ歩行者橋。", 35.6300, 139.7857, 100f),
        ("有明ガーデン", "劇場やホテルを併設する有明の大型商業施設。", 35.6363, 139.7890, 120f),
        ("有明アリーナ", "東京2020大会の会場となった多目的アリーナ。", 35.6428, 139.7913, 120f),
        ("豊洲市場", "築地から移転した日本最大の卸売市場。", 35.6455, 139.7856, 120f),
        ("豊洲千客万来", "豊洲市場に隣接する食と温泉のにぎわい施設。", 35.6420, 139.7846, 100f),
        ("ららぽーと豊洲", "造船所跡地に建つ海辺のショッピングモール。", 35.6553, 139.7922, 110f),

        // --- 晴海・竹芝エリア ---
        ("晴海フラッグ", "選手村跡地に生まれた新しい水辺の街。", 35.6522, 139.7749, 120f),
        ("ウォーターズ竹芝", "劇場や桟橋を擁する竹芝の水辺の複合施設。", 35.6537, 139.7638, 120f),
        ("浜離宮恩賜庭園", "海水を引き入れた潮入の池を持つ江戸の大名庭園。", 35.6597, 139.7634, 110f),
    };

    [MenuItem("Flight/Dev/Setup Waterfront Flight Scene")]
    public static void Setup()
    {
        var cityModel = Object.FindAnyObjectByType<PLATEAUInstancedCityModel>();
        if (cityModel == null)
        {
            Debug.LogError("[DevWaterfrontSceneSetup] 都市モデルが見つかりません。先に Import Tokyo Waterfront を実行してください。");
            return;
        }
        var geoRef = cityModel.GeoReference;

        // 基本セット(機体・カメラ・HUD・旧ランドマーク・旧地面)を構築してから臨海部向けに差し替える
        DevFlightSceneSetup.Setup();

        // 旧地面を海面に置き換える
        var oldGround = GameObject.Find("DevGround");
        if (oldGround != null) Object.DestroyImmediate(oldGround);
        var oldOcean = GameObject.Find("DevOcean");
        if (oldOcean != null) Object.DestroyImmediate(oldOcean);

        var areaCenter = Project(geoRef, 35.6375, 139.775, 0f);
        var ocean = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ocean.name = "DevOcean";
        ocean.transform.position = new Vector3(areaCenter.x, 0f, areaCenter.z);
        ocean.transform.localScale = new Vector3(2000f, 1f, 2000f); // 20km四方
        ocean.GetComponent<Renderer>().sharedMaterial =
            DevFlightSceneSetup.MakeMaterial("DevOcean", new Color(0.13f, 0.35f, 0.48f));

        // 旧ランドマークを削除して臨海部の実在スポットを配置
        var landmarksRoot = GameObject.Find("Landmarks");
        if (landmarksRoot != null) Object.DestroyImmediate(landmarksRoot);
        landmarksRoot = new GameObject("Landmarks");
        foreach (var (name, desc, lat, lon, alt) in Landmarks)
        {
            var pos = Project(geoRef, lat, lon, alt);
            DevFlightSceneSetup.CreateLandmark(landmarksRoot.transform, name, desc, pos);
        }

        // 開始位置: 竹芝沖の上空からレインボーブリッジ方面(南南東)へ向かう
        var start = Project(geoRef, 35.6480, 139.7615, 150f);
        var plane = GameObject.Find("PlayerPlane");
        plane.transform.SetPositionAndRotation(start, Quaternion.Euler(0f, 170f, 0f));

        var scene = EditorSceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[DevWaterfrontSceneSetup] 臨海部フライトシーンのセットアップ完了(シーン保存済み)");
    }

    private static Vector3 Project(PLATEAU.Geometries.GeoReference geoRef, double lat, double lon, float altitude)
    {
        PlateauVector3d p = geoRef.Project(new GeoCoordinate(lat, lon, 0));
        return new Vector3((float)p.X, altitude, (float)p.Z);
    }
}
