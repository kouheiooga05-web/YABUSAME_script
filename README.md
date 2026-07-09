# ゲーム開発スクリプト集

本リポジトリは、インターンシップ等のコード審査用に、私が作成したUnityゲームプロジェクトから**AIを用いて執筆したコードを抽出したもの**です。
※無料アセット等のライセンス保護および配布制限の観点から、アセットや3Dモデルを含むプロジェクト本体はプライベート環境にて管理しております。

---

## 開発環境
* **Unity:** 6.4
* **言語:** C#
* **IDE:** Visual Studio

---

## 公開プロジェクト一覧

### 1. ディスクワールド・ローグライクゲーム（仮称：Kusakun）
2D手描きスプライトと3D環境を融合させた、ディスク状の惑星を緑化するローグライクゲームです。

* **フォルダ名:** `Kusakun_code`

```text
Kusakun_code/
└── Scripts/
    ├── Billboard.cs             # 2Dのキャラがカメラの正面を向き続けるための処理
    ├── EnvironmentManager.cs    # 緑化を進行させるための処理
    ├── PlayerController.cs      # プレイヤーのコントロール
    ├── TPSCameraController.cs   # カメラの処理
    ├── WaterSource.cs           # 水の処理
    └── WitheredGrass.cs         # 枯草の処理
```

### 2. YABUSAME
音ゲー×アクションの、銃を撃つ爽快感を目的としたゲームです。
* **フォルダ名:** `YABUSAME_code`
```text
YABUSAME_code/
├── Editor/
│   └── YabusameLevelEditor2.cs      # 的の配置エディタ
├── Feedback/
│   └── BgmSyncManager.cs            # BGMの再生タイミング管理
├── Vehicle/
│   ├── SplineFollower.cs            # Splineに乗り物を追従させる処理
│   └── StageStartTrigger.cs         # 乗り物が開始ラインを超えたか・コースを一周したかの判定と処理
└── Weapon/
    ├── TargetHitable.cs             # 的に当たったかの判定
    ├── TargetHitable_break.cs       # 的の破壊演出
    ├── YabusameAim2.cs              # 以下の4プログラムの分解元（リファクタリング前）
    ├── YabusameCameraController.cs  # カメラのコントロール
    ├── YabusameShooter.cs           # 銃を撃つ処理
    ├── YabusameStateManager.cs      # カメラやゲームの状態設定
    └── YabusameTargetScanner.cs     # 的にオートエイムをするスクリプト
```
---
