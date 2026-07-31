# LocalPackages

PLATEAU SDK for Unity の tarball を置くフォルダ。tgz は約800MBあるため Git 管理外（.gitignore 済み）。

## セットアップ手順

1. 以下から tarball をダウンロードしてこのフォルダに置く:
   https://github.com/Project-PLATEAU/PLATEAU-SDK-for-Unity/releases/download/v4.3.0/PLATEAU-SDK-for-Unity-v4.3.0.0.tgz
2. `Packages/manifest.json` がこのファイルを `file:../LocalPackages/...` で参照しているので、置くだけで Unity が読み込む。

バージョンを上げる場合は tgz を差し替えて manifest.json のファイル名を更新する。

## ローカルパッチ（埋め込みパッケージ）

PLATEAU SDK v4.3.0 は Unity 6000.5 でコンパイルエラーになる（`GetInstanceID()` がエラー扱いの廃止APIのため）。
そのため tgz を `Packages/com.synesthesias.plateau-unity-sdk/` に展開して埋め込みパッケージ化し、1行パッチを当てている（埋め込みは manifest.json の tgz 参照より優先される）。

再現手順:

```sh
tar -xzf LocalPackages/PLATEAU-SDK-for-Unity-v4.3.0.0.tgz -C Packages/
mv Packages/package Packages/com.synesthesias.plateau-unity-sdk
```

パッチ内容（`Runtime/CityImport/Import/Convert/MaterialConvert/MaterialConverter.cs` 79行目付近）:

```diff
-            int textureInstanceId = tex.GetInstanceID();
+            int textureInstanceId = (int)tex.GetEntityId();
```

SDK を更新する際は、上流で本問題が修正済みかを確認し、未修正なら同じパッチを再適用すること。

## CityGML 元データ（臨海部）

`CityGML/` フォルダ（Git管理外）に、G空間情報センターの2025年度CityGML zipを展開して置く。
臨海部のインポートは `Flight/Dev/Import Tokyo Waterfront (Server)` メニューがこの展開済みフォルダを参照する
（サーバー直接DLは小さいテクスチャファイルのリクエスト過多で遅すぎたため、zip一括DL方式にしている）。

```sh
cd LocalPackages/CityGML
curl -LO https://assets.cms.plateau.reearth.io/assets/ea/d75459-6d62-4a1f-8081-317603bd5f8d/13103_minato-ku_pref_2025_citygml_1_op.zip
curl -LO https://assets.cms.plateau.reearth.io/assets/ae/e2fc78-4e4a-4173-9d64-b0e02a916aee/13108_koto-ku_pref_2025_citygml_1_op.zip
mkdir -p 13103_minato-ku_pref_2025_citygml_1_op 13108_koto-ku_pref_2025_citygml_1_op
unzip -q 13103_minato-ku_pref_2025_citygml_1_op.zip -d 13103_minato-ku_pref_2025_citygml_1_op/
unzip -q 13108_koto-ku_pref_2025_citygml_1_op.zip -d 13108_koto-ku_pref_2025_citygml_1_op/
```

注意: zipにはトップフォルダが含まれないため、必ず `-d` で区ごとのフォルダに展開すること
（同じ場所に展開すると区境メッシュのファイルが上書きされ壊れる）。
