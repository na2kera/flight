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
    private static readonly (string name, string desc, double lat, double lon, float alt)[] Landmarks =
    {
        ("レインボーブリッジ", "芝浦とお台場を結ぶ吊り橋。全長798m。", 35.6365, 139.7632, 130f),
        ("フジテレビ本社ビル", "球体展望室がシンボルの放送局本社。", 35.6267, 139.7714, 150f),
        ("豊洲市場", "築地から移転した日本最大の卸売市場。", 35.6455, 139.7856, 120f),
        ("東京ビッグサイト", "逆三角形の会議棟で有名な日本最大の展示場。", 35.6298, 139.7947, 130f),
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
