# 2026-12-10 南区森林整体样貌

南岸入口至桥头两侧补了 40 棵树林乔木与 110 株分组蕨类。树冠填补开阔坡面，多保留路心和临水处的直晒。树下使用现有地表层重混合 23,622 个纹理权重像素。原地形高度、主路和支路路线保留。新增树干碰撞避开主路和 S01 预留走廊。

验收图见 south-woodland-before/after-1 至 4。Windows 独立构建零错误，主路自动通行至 z204.03。RTX 5060 Laptop 在 1080p 的固定机位结果中，南岸 77.9 FPS，P95 13.4 ms，桥段 61.1 FPS，古树入口 51.6 FPS。南岸由上一轮的 92.3 FPS 降至 77.9 FPS。本轮保留实际树冠覆盖，全线运动中稳定 60 FPS 仍需专项验收。

## Unity 技术总结

C# 编辑器工具用 Terrain.SampleHeight 和 TerrainData.GetSteepness筛选落点，用 Physics.OverlapSphere 跳过已有碰撞，通过 PrefabUtility.InstantiatePrefab 复用扫描树资源，并用 LODGroup.SetLODs 控制树木近远级别和蕨群可见距离。地表通过 GetAlphamaps 和 SetAlphamaps 编辑复制出来的 TerrainData，Terrain 与 TerrainCollider 仍共同引用同一份高度数据。

Inspector 可手动移动个别树和调整 LOD 阈值。编辑器脚本用于批量分布与同机位截图，运行时由 Unity 根据屏幕占比选择可见几何。后续可用 Frame Debugger 检查新增树冠的阴影和透明植被开销。原路肩 TerrainData 仍在项目内，需要回退时可恢复其场景引用并移除 South woodland infill 组。
