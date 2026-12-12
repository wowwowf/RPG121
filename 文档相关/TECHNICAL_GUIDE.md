# 技术指南

- Unity 6000.6.11f1，HDRP，Windows PC，照片级写实美术目标。
- 工程根目录为 C:/GameObjects/rpg-3d-project。GitHub 仓库 wowwowf/RPG121，当前使用 main。
- Unity 可重建项目的必要内容：Assets/、Packages/、ProjectSettings/及配套 .meta。不要提交 Library/、Temp/、Logs/、UserSettings/、Built/、verification/ 的原始模型、测试构建、日志、回退文件。
- 主线森林场景：Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity。
- 暮根幽谷是森林唯一的探索区入口，位于木桥前溪边（约 x132.05/z90）。待正式场景交付后由 ZBW 接入。详见《借春序章与探索区接入》。
- 探索区使用独立场景，接入前检查构建列表和返回点。
- 现有战斗原型：Assets/_Project/Scenes/Battle/BattlePrototype.unity；菜单 Chapter1 > Open Combat Prototype；BattlePrototypeModel.cs 为规则，BattlePrototypeView.cs 为占位 UI。正式战斗排期待定。
- 资产来源、授权需可追溯；原始 Tripo 压缩包与生成缓存不上传仓库。正式大资源使用负责人确认后的 Git LFS 配置。
- 项目可重建的缓存被清理后，首次打开 Unity 需要重新导入/编译，这是正常现象。
