# 🐉 MonsterSystem for Unity

### \~ The "Monster RPG" Maker Framework \~

[](https://unity.com/)
[](https://www.google.com/search?q=LICENSE)
[](https://www.google.com/search?q=CONTRIBUTING.md)

**MonsterSystem** は、Unity上で「ポケモンライクなRPG」を制作するための強力なエディター拡張フレームワークです。
RPGツクールのような直感的な操作感で、モンスター、技、アイテム、トレーナーといった膨大なデータを一元管理できます。

-----

## ✨ 主な機能

  - **🛠 統合データベース・エディター**: 1つのウィンドウ（Monster DB）ですべてのゲームデータを管理。
  - **📁 フォルダ自動構築**: データの保存先を気にする必要はありません。システムが自動でフォルダを作成し、アセットを整理します。
  - **🆔 自動IDスロット割り当て**: 新規データ作成時にユニークなIDを自動付与。IDベースの管理を容易にします。
  - **⚡ 高速アクセス**: シングルトン設計により、ゲーム実行中にどこからでも `MonsterDatabase.Instance` でデータにアクセス可能。
  - **📊 拡張可能なデータ構造**:
      - **Monsters**: 種族値、タイプ、特性、習得技、進化。
      - **Moves**: 威力、命中、PP、攻撃分類（物理/特殊/変化）。
      - **Items/Abilities/Trainers**: ゲームに不可欠な各種テンプレートを完備。

-----

## 🚀 インストール

Unityの **Package Manager** を使用して簡単に導入できます。

1.  Unityで `Window > Package Manager` を開きます。
2.  `+` ボタンをクリックし、**"Add package from git URL..."** を選択。
3.  以下のURLを入力します：
    ```text
    https://github.com/YOUR_USERNAME/YOUR_REPOSITORY.git?path=/Assets/MonsterSystem
    ```

-----

## 📖 使い方

### 1\. データベースの作成

メニューバーの `Window > Monster Database` を開き、画面の指示に従って `MonsterDatabase` アセットを作成してください。

### 2\. データの作成と編集

エディター上部のタブ（Monster / Move / Item / Ability / Trainer）を切り替えて、データを追加します。

  - **＋ボタン**: 新しいアセットを自動生成し、リストに追加します。
  - **右パネル**: 選択した項目の詳細を直接インスペクターで編集できます。

### 3\. スクリプトからの利用

ゲーム中でデータを取り出すには、以下のコードを使用します：

```csharp
// ID 1番のモンスター情報を取得
MonsterData myMonster = MonsterDatabase.Instance.GetMonsterByID(1);

Debug.Log($"出会ったモンスター: {myMonster.monsterName}");
Debug.Log($"タイプ1: {myMonster.Type1}");
```

-----

## 🗺 ロードマップ

  - [x] 統合データベース・エディター
  - [x] CSVインポート/エクスポート
  - [ ] タイルセット・歩行グラフィック管理システム
  - [ ] ツクール風イベント実行エンジン
  - [ ] ターン制バトルシステム・テンプレート

-----

## 🤝 貢献

バグ報告、機能提案、プルリクエストは大歓迎です！

## 📄 ライセンス

このプロジェクトは **MIT License** の下で公開されています。商用・非商用問わず、自由にご利用いただけます。
