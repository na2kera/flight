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
