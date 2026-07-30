# LocalPackages

PLATEAU SDK for Unity の tarball を置くフォルダ。tgz は約800MBあるため Git 管理外（.gitignore 済み）。

## セットアップ手順

1. 以下から tarball をダウンロードしてこのフォルダに置く:
   https://github.com/Project-PLATEAU/PLATEAU-SDK-for-Unity/releases/download/v4.3.0/PLATEAU-SDK-for-Unity-v4.3.0.0.tgz
2. `Packages/manifest.json` がこのファイルを `file:../LocalPackages/...` で参照しているので、置くだけで Unity が読み込む。

バージョンを上げる場合は tgz を差し替えて manifest.json のファイル名を更新する。
