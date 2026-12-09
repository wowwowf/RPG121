# 技术指南

- Unity 6000.6.11f1，HDRP，Windows PC，照片级写实美术目标。
- 最新开发项目是负责人本地 Unity6HDRP-20261207。GitHub 迁移与正式基线尚待发布；旧 Gitee 版本不是当前开发起点。
- Unity 可重建项目的必要内容：Assets/、Packages/、ProjectSettings/及配套 .meta。不要提交 Library/、Temp/、Logs/、UserSettings/、Built/、verification/ 的原始模型、测试构建、日志、回退文件。
- 主线森林场景：Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity。
- 探索区预留：S01 南岸东侧 x140/z50、N01 北岸西侧 x118/z199。两个出口暂时封闭，待正式探索区交付后由 ZBW 接入。详见本地 verification/exploration-access-handoff.md。
- CZM 的探索区采用独立场景；CWG 的 UI 在独立测试场景或目录中制作。不要为任务修改同一个主线场景。
- 现有战斗原型：Assets/_Project/Scenes/Battle/BattlePrototype.unity；菜单 Chapter1 > Open Combat Prototype；BattlePrototypeModel.cs 为规则，BattlePrototypeView.cs 为占位 UI。第一周只保留原型，第二周再扩展正式战斗。
- 资产来源、授权需可追溯；原始 Tripo 压缩包与生成缓存不上传仓库。正式大资源使用负责人确认后的 Git LFS 配置。
- 项目可重建的缓存被清理后，首次打开 Unity 需要重新导入/编译，这是正常现象。
