# flight

Wii Sports Resort の「遊覧飛行」風フライトゲーム。
[Project PLATEAU](https://www.mlit.go.jp/plateau/) の3D都市モデルを使い、実在の東京臨海部(お台場・レインボーブリッジ・竹芝・豊洲)の上空を飛んでランドマークを発見していきます。

- エンジン: **Unity 6000.5.5f1**(URP)
- 都市データ: PLATEAU SDK for Unity v4.3.0(ローカルパッチ適用) + 2025年度 CityGML(港区・江東区)

## 必要なもの

- Unity Hub + **Unity 6000.5.5f1**
- Git + Git LFS(`brew install git-lfs && git lfs install`)
- ディスク空き容量 **約40GB**(SDK 2GB + CityGML元データ17GB + 生成シーン23GB)

## セットアップ手順

### 1. クローン

```sh
git lfs install
git clone https://github.com/na2kera/flight.git
cd flight
```

### 2. PLATEAU SDK の導入(初回のみ)

SDK本体(約800MB)と展開済みパッケージ(1.3GB)はGit管理外のため、手動で導入します。

```sh
# tarballを取得
curl -L -o LocalPackages/PLATEAU-SDK-for-Unity-v4.3.0.0.tgz \
  https://github.com/Project-PLATEAU/PLATEAU-SDK-for-Unity/releases/download/v4.3.0/PLATEAU-SDK-for-Unity-v4.3.0.0.tgz

# 埋め込みパッケージとして展開
tar -xzf LocalPackages/PLATEAU-SDK-for-Unity-v4.3.0.0.tgz -C Packages/
mv Packages/package Packages/com.synesthesias.plateau-unity-sdk
```

**重要**: SDK v4.3.0はUnity 6000.5でコンパイルエラーになるため、1箇所パッチが必要です。
`Packages/com.synesthesias.plateau-unity-sdk/Runtime/CityImport/Import/Convert/MaterialConvert/MaterialConverter.cs` の
`textureFileCache` 周りを修正します(詳細な diff は [LocalPackages/README.md](LocalPackages/README.md) を参照)。

### 3. Unityで開く

Unity Hub から本フォルダを Unity 6000.5.5f1 で開きます(初回はSDKのインポートで数分かかります)。

### 4. 景色(都市データ)のダウンロード

#### お手軽版: ミニ東京テストデータ(ダウンロード不要・約30秒)

SDK同梱のテストデータを使います。メニューから:

1. **Flight → Dev → Import MiniTokyo Test Data**
2. **Flight → Dev → Setup Flight Validation Scene**

#### 本番版: 東京臨海部(CityGML約2.8GBのDL+20〜30分のインポート)

G空間情報センターから港区・江東区の2025年度CityGMLを取得して展開します:

```sh
mkdir -p LocalPackages/CityGML && cd LocalPackages/CityGML
curl -LO https://assets.cms.plateau.reearth.io/assets/ea/d75459-6d62-4a1f-8081-317603bd5f8d/13103_minato-ku_pref_2025_citygml_1_op.zip
curl -LO https://assets.cms.plateau.reearth.io/assets/ae/e2fc78-4e4a-4173-9d64-b0e02a916aee/13108_koto-ku_pref_2025_citygml_1_op.zip
mkdir -p 13103_minato-ku_pref_2025_citygml_1_op 13108_koto-ku_pref_2025_citygml_1_op
unzip -q 13103_minato-ku_pref_2025_citygml_1_op.zip -d 13103_minato-ku_pref_2025_citygml_1_op/
unzip -q 13108_koto-ku_pref_2025_citygml_1_op.zip -d 13108_koto-ku_pref_2025_citygml_1_op/
```

※ zipにはトップフォルダが含まれないため、必ず `-d` で区ごとのフォルダへ展開してください。

その後、Unityのメニューから:

1. **Flight → Dev → Import Tokyo Waterfront (Server)** — 臨海部の範囲だけを選んでインポート(20〜30分)。
   完了すると都市は `CityTokyoWaterfront` シーン(Git管理外)へ自動分離されます
2. **Flight → Dev → Setup Waterfront Flight Scene** — 海面・機体・ランドマーク(レインボーブリッジ/フジテレビ/豊洲市場/東京ビッグサイトなど臨海部の20箇所)を配置

## 起動(プレイ)

1. `Assets/Scenes/SampleScene` を開く(都市が見えない場合は `CityTokyoWaterfront` シーンを右クリック→ *Open Scene Additive* で追加)
2. プレイボタンを押す

### 操作方法

| デバイス | 操作 |
|---|---|
| トラックパッド | カーソルで行きたい方向を指す(上=上昇・右=右旋回)。2本指スクロールで加減速 |
| ゲームパッド | 左スティック=姿勢、右/左トリガー=加減速 |
| キーボード | WASD=姿勢(W=機首下げ)、左Shift=加速、左Ctrl=減速 |

iポイント(青い波紋の「i」マーク)を通過すると発見となり、地名と説明が表示されます。

## 開発メモ

- 都市入りシーン(`CityMiniTokyo` / `CityTokyoWaterfront`)は**数GB〜23GB級になるためGit管理外**です。誤ってコミットしないでください(GitHubの100MB制限に抵触します)
- PLATEAUサーバーからの直接インポートは微小テクスチャの逐次リクエストで極端に遅いため、CityGML zip一括DL方式を採用しています
- SDKのローカルパッチや取得手順の詳細: [LocalPackages/README.md](LocalPackages/README.md)

## 出典・ライセンス表記

本プロジェクトは国土交通省 [Project PLATEAU](https://www.mlit.go.jp/plateau/) の3D都市モデル(東京都港区・江東区 2025年度)を使用しています。
出典: 「3D都市モデル(Project PLATEAU)」(国土交通省) — [G空間情報センター](https://front.geospatial.jp/plateau_portal_site/)で公開されているオープンデータを加工して作成。
