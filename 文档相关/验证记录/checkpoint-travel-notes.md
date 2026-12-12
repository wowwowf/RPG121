# 第一章传送与存档验证

- 主菜单新游戏进入森林原出生点（约 x128/z32）。森林南端 x128/z10 接现有测试城镇，城镇入口在出生点东侧约 4 米。城镇返回森林落在 x128/z15，避开传送触发器。北端旧传送占位停用，S01/N01 等待正式目的地。
- 场景到达后自动保存。Esc 暂停菜单提供继续、保存进度和返回主菜单。保存进度落盘后才显示成功。主菜单继续游戏使用存档记录的场景、坐标和朝向。
- Unity Play Mode 验证主菜单新游戏、CharacterController 触发双向传送、两端落点、独立文件写读、手动保存位置与朝向、任务旗标恢复。日志 checkpoint-travel-final.log。
- Windows 构建包括启用的 5 个场景，0 个构建错误。独立进程已验证能初始化主菜单，并能从已有测试档识别进度。Windows 中的完整交互流程尚待复测。构建与启动日志 checkpoint-windows-build.log、checkpoint-windows-launch.log、checkpoint-windows-restart.log。测试档由 HUANZHOU_QA_SAVE_PATH 隔离。
- 回退场景备份在 verification/checkpoint-travel-before/。备份对应这轮 Unity 场景变更前的工作区。
- 北岸出口两个视角的同步渲染回读测试已写入 forest-exit-cost-isolation.txt。方向光阴影和远处景物影响都比 SSR 更明显。两组分别关掉整类效果的测量仅用于定位。下一步在保留实际画面的前提下单项试验，并用 Windows 路线帧时间验收。
## 2026-12-11 取消主动跳跃与森林阴影优化

- 删除 PlayerMove 的起跳、跳跃输入缓存、宽限时间和调试显示，并移除键盘与手柄的两条 Jump 映射。保留走跑、下落、斜坡贴地与 CharacterController 碰撞。Unity 资产数据库枚举导入的 11 个动作片段，均为待机或走跑及其转向，没有独立跳跃资源。枚举见 no-jump-animation-audit.txt。
- 真实 PlayerMove 走跑往返 z25→204.05→24.91，11 项场景验收通过。传送及存读档回归通过，5 场景 Windows 包重新构建成功，0 错误。
- 47 个远处地被 Renderer 的距离裁剪试验没有稳定收益，已移除候选代码。方向光阴影图从 2304 调整为 1536，地图分辨率、地形、材质和碰撞沿用原设置。1080p 同步渲染回读中，北岸 z194 从 74.68 降至 71.02 ms，z202 从 76.32 降至 73.28 ms。该结果含 GPU 回读开销。对照图与数据为 forest-shadow-all-*。回退场景为 forest-shadow-2304-before.unity。
- 隐藏 Windows 路线基准报告内部渲染尺寸 0×0，数据无效。实际游戏帧率需在有画面输出的窗口复测。
- 已记录用户实测在城镇卡顿后闪回森林。按当前优先级延后处理。
