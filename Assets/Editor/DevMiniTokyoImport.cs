using System.IO;
using System.Threading;
using PLATEAU.CityImport.AreaSelector;
using PLATEAU.CityImport.Config;
using PLATEAU.CityImport.Import;
using PLATEAU.Dataset;
using PLATEAU.Geometries;
using PLATEAU.Native;
using PLATEAU.Util;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 技術検証用: PLATEAU SDK同梱のミニ東京テストデータを現在のシーンにインポートする開発メニュー。
/// SDKのTestCityDefinition.MiniTokyo.ImportLocal()と同等の処理を公開APIで再現したもの。
/// </summary>
public static class DevMiniTokyoImport
{
    [MenuItem("Flight/Dev/Import MiniTokyo Test Data")]
    public static async void Import()
    {
        var srcPath = Path.GetFullPath(
            "Packages/com.synesthesias.plateau-unity-sdk/Tests/TestData/日本語パステスト/TestDataTokyoMini");
        if (!Directory.Exists(srcPath))
        {
            Debug.LogError($"[DevMiniTokyoImport] テストデータが見つかりません: {srcPath}");
            return;
        }

        // 再実行時に都市が重複しないよう、既存のインポート結果を削除する
        var existing = GameObject.Find("TestDataTokyoMini");
        if (existing != null) Object.DestroyImmediate(existing);

        var datasetSourceConfig = new DatasetSourceConfigLocal(srcPath);
        var gridCodes = GridCodeList.CreateFromGridCodesStr(
            new[] { "53394525", "53392546", "53392547", "533925" });
        var areaSelectResult = new AreaSelectResult(
            new ConfigBeforeAreaSelect(datasetSourceConfig, 9),
            gridCodes,
            AreaSelectResult.ResultReason.Confirm);
        var conf = CityImportConfig.CreateWithAreaSelectResult(areaSelectResult);

        // 基準点をエリア中心に設定(原点から極端に離れた座標にならないようにするため)
        using (var geoRef = GeoReference.Create(
                   new PlateauVector3d(0, 0, 0), 1.0f, CoordinateSystem.EUN,
                   conf.ConfBeforeAreaSelect.CoordinateZoneID))
        using (var grid = gridCodes.At(0))
        {
            conf.ReferencePoint = geoRef.Project(grid.Extent.Center);
        }

        foreach (var packageConf in conf.PackageImportConfigDict.ForEachPackagePair)
        {
            packageConf.Value.IncludeTexture = true;
        }

        Debug.Log("[DevMiniTokyoImport] インポート開始");
        try
        {
            await CityImporter.ImportAsync(conf, new DummyProgressDisplay(), CancellationToken.None);
            Debug.Log("[DevMiniTokyoImport] インポート完了");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[DevMiniTokyoImport] インポート失敗: {e}");
        }
    }
}
