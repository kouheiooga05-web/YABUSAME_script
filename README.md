# ゲーム開発スクリプト集

本リポジトリは、インターンシップ等のコード審査用に、私が作成したUnityゲームプロジェクトから**AIを用いて執筆したコードを抽出したもの**です。
※無料アセット等のライセンス保護および配布制限の観点から、アセットや3Dモデルを含むプロジェクト本体はプライベート環境にて管理しております。

---

## 公開プロジェクト一覧

### 1. ディスクワールド・ローグライクゲーム（仮称：Kusakun）
2D手描きスプライトと3D環境を融合させた、ディスク状の惑星を緑化するローグライクゲームです。
* **フォルダ名:** `01_Kusakun_3D`
* 01_Kusakun_3D_Roguelike/      
    └── Billboard                # 2Dのキャラがカメラの正面を向き続けるための処理
    └── Envirmentmanager.cs      # 緑化を進行させるための処理
    └── PlayerController.cs      # プレイヤーのコントロール
    └── TPSCameraContoroller.cs  # カメラの処理
    └── WaterSource.cs           # 水の処理
    └── WitheredGrass.cs         # 枯草の処理

### 2. YABUSAME
音ゲー×アクションの、銃を撃つ爽快感を目的としたゲームです。
* **フォルダ名:** `YABUSAME_code`
* 02_YABUSAME_code/
    ├── Editor/
    │   └── YabusameLevelEditor2.cs  # 的の配置
    ├── Feedback/
    │   └── BgmSyncManager.cs        # BGMの再生タイミング管理
    |   └── StageStartTrigger.cs     # 乗り物が開始ラインを超えたかの判定
    ├── Vehicle
    |   └── SplineFollower.cs        # Splineに乗り物を追従させる
    |   └── StageStartTrigger.cs     # コースを一周したかの判定とその後の処理
    └── Weapon
        └── TargetHitable.cs                # 的に中ったかの判定
        └── TargetHitable_break.cs          # 的の破壊演出
        └── YabusameAim2.cs                 # 以下4つのプログラムの分解元。わかりづらかったので分解した
        └── rYabusameCameraContoroller.cs   # カメラのコントロール
        └── YabusameShooter.cs              # 銃を撃つ処理
        └── YabusameStateManagerr.cs        # カメラの設定
        └── YabusameTargetScanner.cs        # 的にオートエイムをするスクリプト
---

## 開発環境
* Unity 6.4
* 言語: C#
* IDE: Visual Studio
