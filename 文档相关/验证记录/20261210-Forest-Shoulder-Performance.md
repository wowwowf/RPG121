# 2026-12-10 森林南岸样板与性能记录

- NorthGate_Sanctum 南岸 z58–91 的路肩调整了 1,388 个地表混合像素，复用草、土、苔藓和落叶层，加出不规则的路肩斑块。保留旧 TerrainData、地形高度和细草渲染距离。
- 森林南北 HDRP Volume 的最大阴影距离由 110 米改为 70 米。近景阴影、接触阴影、水面反射和体积雾设置保留。细草从 80 米缩到 55 米的实验未见稳定收益，未采用。
- 固定机位前后对照见 verification/south-shoulder-before-*.png 和 verification/south-shoulder-after-*.png；阴影对照与离屏 GPU 回读见 verification/forest-shadow-125-*.png 和 verification/forest-shadow-ab.txt。全主路自动通行见 verification/forest-shoulder-full-route.log。
- RTX 5060 Laptop，1920×1080，D3D11，独立窗口固定机位，关闭 VSync。南岸 71.7→92.3、桥段 52.5→60.8、古树入口 49.2→50.9、石屋 58.9→58.6、北岸出口 74.8→73.0 FPS。每机位采样五秒，各构建各跑一轮。结果含运行波动，连续行走和其他 GPU 仍需复测。

## Unity 技术总结

TerrainData.GetAlphamaps 读取每点的各地表层权重，C# 用 SmoothStep 和 PerlinNoise 计算路肩范围和斑块，再用 SetAlphamaps 写回。Terrain 和 TerrainCollider 指向同一副本，渲染地表权重变化，碰撞继续使用原高度值。

HDRP 的 Volume 通过 HDShadowSettings.maxShadowDistance 限制有效阴影距离，南北 Volume 随角色位置混合。Inspector 可直接修改这项资产参数。Editor 脚本负责可重复的场景加工和定点对照，Windows Player 用运行时探针采样帧间隔。离屏同步回读包含读回成本，用于同条件对照。实际帧表现以独立 Player 为准。后续学习重点是 Unity Profiler GPU 模块和 Frame Debugger，定位古树入口的阴影、植被与透明像素开销。
