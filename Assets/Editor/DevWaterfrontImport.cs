using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using PLATEAU.CityImport.AreaSelector;
using PLATEAU.CityImport.Config;
using PLATEAU.CityImport.Import;
using PLATEAU.CityInfo;
using PLATEAU.Dataset;
using PLATEAU.Geometries;
using PLATEAU.Native;
using PLATEAU.Util;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 本番エリア: 東京臨海部(お台場・レインボーブリッジ・竹芝・豊洲)を
/// PLATEAU本番サーバーからインポートする開発メニュー。
/// 港区(13103)と江東区(13108)の2データセットを同じ基準点でインポートして重ね合わせる。
/// </summary>
public static class DevWaterfrontImport
{
    // 臨海部の緯度経度範囲(お台場・レインボーブリッジ・竹芝・豊洲・有明を含む)
    private const double MinLat = 35.615, MaxLat = 35.660;
    private const double MinLon = 139.748, MaxLon = 139.802;

    // G空間情報センターから取得したCityGML zipの展開先(サーバー直DLは細かいテクスチャの
    // リクエスト過多で遅すぎたため、zip一括DL→ローカルインポート方式に変更)
    private static readonly string[] LocalDatasetRoots =
    {
        "LocalPackages/CityGML/13103_minato-ku_pref_2025_citygml_1_op", // 港区
        "LocalPackages/CityGML/13108_koto-ku_pref_2025_citygml_1_op",   // 江東区
    };
    private const int CoordinateZoneId = 9; // 平面直角座標系 第9系(東京)

    private const string CityScenePath = "Assets/Scenes/CityTokyoWaterfront.unity";

    // インポートしたいパッケージ(観光飛行に必要なものだけ。veg/frnは変換時間短縮のため除外)
    private static readonly HashSet<PredefinedCityModelPackage> WantedPackages = new HashSet<PredefinedCityModelPackage>
    {
        PredefinedCityModelPackage.Building,
        PredefinedCityModelPackage.Road,
        PredefinedCityModelPackage.Bridge,
        PredefinedCityModelPackage.Relief,
        PredefinedCityModelPackage.Railway,
    };

    [MenuItem("Flight/Dev/Import Tokyo Waterfront (Server)")]
    public static async void Import()
    {
        try
        {
            // 両データセットで共通の基準点(bbox中心)を使い、座標系を揃える
            PlateauVector3d referencePoint;
            using (var geoRef = GeoReference.Create(new PlateauVector3d(0, 0, 0), 1.0f,
                       CoordinateSystem.EUN, CoordinateZoneId))
            {
                var center = new GeoCoordinate((MinLat + MaxLat) / 2.0, (MinLon + MaxLon) / 2.0, 0);
                referencePoint = geoRef.Project(center);
            }

            foreach (var rootPath in LocalDatasetRoots)
            {
                var fullRoot = Path.GetFullPath(rootPath);
                if (!Directory.Exists(fullRoot))
                {
                    Debug.LogError($"[DevWaterfrontImport] データセットがありません: {fullRoot}(zipの展開を先に行ってください)");
                    continue;
                }
                string datasetId = Path.GetFileName(rootPath);
                Debug.Log($"[DevWaterfrontImport] {datasetId} の範囲を走査中...");
                var codes = await Task.Run(() => CollectGridCodes(fullRoot));
                if (codes.Count == 0)
                {
                    Debug.LogWarning($"[DevWaterfrontImport] {datasetId}: 範囲内にグリッドなし、スキップ");
                    continue;
                }
                Debug.Log($"[DevWaterfrontImport] {datasetId}: {codes.Count}グリッドをインポートします: {string.Join(",", codes)}");

                var dsConf = new DatasetSourceConfigLocal(fullRoot);
                var gridCodeList = GridCodeList.CreateFromGridCodesStr(codes);
                var areaSelect = new AreaSelectResult(
                    new ConfigBeforeAreaSelect(dsConf, CoordinateZoneId),
                    gridCodeList,
                    AreaSelectResult.ResultReason.Confirm);
                var conf = CityImportConfig.CreateWithAreaSelectResult(areaSelect);
                conf.ReferencePoint = referencePoint;

                foreach (var pair in conf.PackageImportConfigDict.ForEachPackagePair)
                {
                    pair.Value.ImportPackage = WantedPackages.Contains(pair.Key);
                    pair.Value.IncludeTexture = true;
                }

                await CityImporter.ImportAsync(conf, new LogProgressDisplay(), CancellationToken.None);
                Debug.Log($"[DevWaterfrontImport] データセット {datasetId} インポート完了");
            }

            MoveCityToSeparateScene();
            Debug.Log("[DevWaterfrontImport] 全インポート完了(都市はCityTokyoWaterfrontシーンへ分離済み)");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[DevWaterfrontImport] インポート失敗: {e}");
        }
    }

    /// <summary>データセットのグリッドコードのうち、臨海部bboxと交差するものを集める。</summary>
    private static List<string> CollectGridCodes(string localRootPath)
    {
        var result = new List<string>();
        var dsConf = new DatasetSourceConfigLocal(localRootPath);
        using var source = DatasetSource.Create(dsConf);
        using var accessor = source.Accessor;
        var codes = accessor.GridCodes;
        for (int i = 0; i < codes.Length; i++)
        {
            var gc = codes.At(i);
            var e = gc.Extent;
            bool overlaps = e.Max.Latitude >= MinLat && e.Min.Latitude <= MaxLat
                         && e.Max.Longitude >= MinLon && e.Min.Longitude <= MaxLon;
            if (overlaps) result.Add(gc.StringCode);
        }
        return result;
    }

    /// <summary>都市モデルのルートをCityTokyoWaterfrontシーン(gitignore済み)へ移動する。</summary>
    [MenuItem("Flight/Dev/Move Waterfront City To Separate Scene")]
    public static void MoveCityToSeparateScene()
    {
        var mainScene = EditorSceneManager.GetActiveScene();

        var cityScene = EditorSceneManager.GetSceneByPath(CityScenePath);
        if (!cityScene.isLoaded)
        {
            cityScene = File.Exists(CityScenePath)
                ? EditorSceneManager.OpenScene(CityScenePath, OpenSceneMode.Additive)
                : EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        }

        // 都市モデルのルート(PLATEAUInstancedCityModel付き)を全て移動する
        foreach (var cityModel in Object.FindObjectsByType<PLATEAUInstancedCityModel>(FindObjectsSortMode.None))
        {
            var root = cityModel.transform.root.gameObject;
            if (root.scene == mainScene)
                SceneManager.MoveGameObjectToScene(root, cityScene);
        }
        var dispatcher = GameObject.Find("CoroutineDispatcher");
        if (dispatcher != null && dispatcher.scene == mainScene)
            SceneManager.MoveGameObjectToScene(dispatcher, cityScene);

        EditorSceneManager.SetActiveScene(mainScene);
        if (string.IsNullOrEmpty(cityScene.path))
            EditorSceneManager.SaveScene(cityScene, CityScenePath);
        else
            EditorSceneManager.SaveScene(cityScene);
        EditorSceneManager.SaveScene(mainScene);
        Debug.Log("[DevWaterfrontImport] 都市をCityTokyoWaterfrontシーンへ分離しました");
    }

    /// <summary>進捗をコンソールに間引きログするIProgressDisplay。</summary>
    private class LogProgressDisplay : IProgressDisplay
    {
        private readonly Dictionary<string, int> lastQuartile = new Dictionary<string, int>();

        public void SetProgress(string progressName, float percentage, string message)
        {
            int quartile = (int)(percentage / 25f);
            if (lastQuartile.TryGetValue(progressName, out int last) && last == quartile) return;
            lastQuartile[progressName] = quartile;
            Debug.Log($"[DevWaterfrontImport] {progressName}: {percentage:F0}% {message}");
        }
    }
}
