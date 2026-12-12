# 《还昼》Unity 开发技术笔记（2026-12-09，待收工汇总）

## 实际使用的 Unity 技术
- Terrain / TerrainData / TerrainLayer：读取高度和坡度，编辑 AlphaMap 中每个层的权重，控制路肩、车辙、河岸与北岸苔藓的材质渐变。TerrainCollider 始终与 Terrain 共用数据。编辑器可在 Paint Texture 中手动完成；代码负责用统一规则批量处理。
- AssetDatabase.CopyAsset / LoadAssetAtPath / CreateAsset / GetDependencies：复制带子资源的地形数据、保存独立资产和清理本轮失败临时资产；直接 Instantiate 地形数据时 AlphaMap 子资源丢失，通过 CopyAsset 纠正。
- Material / Shader / HDMaterial.ValidateMaterial / TextureImporter：调整 HDRP 材质的法线强度、透射、裁切阈值、贴图和导入质量；调用 ValidateMaterial 更新实际 Shader 关键字。对应 Inspector 材质和 Import Settings。
- Light / HDAdditionalLightData：将桥头点光和补光对齐灯芯，调整强度、距离和散射；方向光 angularDiameter 控制树影软硬。不是新渲染算法。
- Volume / GradientSky / LocalVolumetricFog：改变天空底部色调及两个局部雾盒的散射、距离与边缘，不改变剧情明暗梯度和总曝光。
- WaterSurface：微调波浪、粗糙度、折射与散射，河面仍使用原有网格和空气墙。
- DecalProjector：使用扫描落叶纹理投射局部不规则材质斑块，无碰撞体。
- MeshRenderer / LODGroup：远处小植物在屏幕高度比低于阈值时剔除，保持近景原几何；不能将其称为全自动模型简化。
- Collider / CapsuleCollider / MeshCollider / CharacterController：碰撞代理按4m网格分组，保留形状和角色物理；通过层区分相机忽略的低植被、玩家可碰撞的边界与高实体。
- Physics.CapsuleCast / Raycast / GetIgnoreLayerCollision：验证物理过滤和墙体实际阻挡。504次胶囊检测不是游戏中所有可能输入的穷举验证。
- EditorSceneManager / EditorApplication / MenuItem：编辑器脚本加载、保存场景及只读验收菜单；Batch Mode 运行测试。Unity 本地窗口不可见不代表实际帧率。
- RenderPipeline.SubmitRenderRequest / RenderTexture / AsyncGPUReadback：实际渲染1080p并等待GPU回读，建立可重复的离屏采样，不能视为游戏 FPS。
- BuildPipeline.BuildPlayer：生成 Windows 独立构建，确认当前项目可以构建。隐藏窗口测得异常万帧级数据，无效，未用其判断性能。

## C# 知识
- 条件语句、循环、局部函数、数组、索引、泛型、Dictionary、HashSet、LINQ：逐像素处理材质权重、按网格聚合碰撞、检索组件和资源、统计测试结果。
- Vector2/Vector3、Quaternion、Mathf.Lerp、SmoothStep、InverseLerp、PerlinNoise：平滑环境过渡，计算坡度、局部空间坐标和灯光朝向。
- 静态类和静态入口方法、Editor 生命周期、异常与退出码：独立执行批量任务、检查错误；不属于游戏运行时核心玩法。
- 文件 I/O：保存日志、PNG 截图和备份。

## 数据流与依赖
1. Terrain 层和原始扫描贴图 -> AlphaMap 权重及 TerrainLayer -> TerrainLit/HDRP -> 屏幕；TerrainData 同时供 TerrainCollider 读取。
2. 植被世界坐标 -> 分组键 -> GameObject + 多个 Collider -> Unity PhysX；CharacterController.Move 在物理系统中处理阻挡；CameraOrbit 排除 RouteBoundary 层。
3. 角色 z 位置 -> HdrpNorthTransition -> North Volume 权重；方向光 Cookie 是空间光暗遮罩，避免仅靠屏幕曝光过渡。
4. 场景和摄像机 -> HDRP -> RenderTexture -> GPU 回读 -> 图像/耗时；BuildPipeline -> 独立可执行文件。

## 建议优先学习
1. TerrainData、TerrainLayer 与 AlphaMap 的含义和规范化权重。
2. PBR：反照率、法线、粗糙度、金属度、遮罩通道；导入设置与 Shader 关键字。
3. Collider、Layer Collision Matrix、CharacterController、SphereCast/CapsuleCast。
4. Transform 局部/世界坐标、Quaternion、SmoothStep、PerlinNoise。
5. HDRP Volume、Cookie、光源类型、反射、阴影与局部体积雾。
6. GameObject 数量、Renderer 数量、LOD、GPU/CPU帧时间及 Profiler；离屏测试与实际 FPS 的区别。
7. Unity 编辑器脚本、AssetDatabase、BuildPipeline、可恢复的资源版本管理。

待补：最后一次实机验收与用户决定；后续需要建模/上游贴图烘焙的内容单独记录，不立即提请用户。

- 后续专项：13个原缺失遮罩的材质由匹配的原始 ORM/ARM 贴图重排为 HDRP Mask；岩石使用真实 roughness 反相得到 smoothness，TerrainLayer 复用同一遮罩；审计97组贴图角色，未发现颜色空间/法线类型错误。

## 下午新增技术
- Blender Python FBX导入/Decimate/导出：将新古树及八个高精度原始模型转换成可实时使用的网格，保存原始ZIP。Unity中MeshFilter/MeshRenderer/Material组装，原始贴图通过TextureImporter和HDRP Mask处理；MeshCollider和原始物理代理保留。LODGroup按屏幕相对高度选择近远网格，古树近55万、远约15万；树木资产近18万、远复用原低模。
- 灯光：Light/HDAdditionalLightData分离表面光与体积光，移远雾光来源，保持原表面光；复用真实灯笼模型新增2盏暖灯。
- Mesh.CombineMeshes按8米区块合并扫描草簇319个，CapsuleCollider独立，RouteBoundary层保留角色物理并让相机忽略。
- C#：矩阵TRS、网格顶点与UV、三角形索引、泛型、LINQ、Dictionary、随机种子与PerlinNoise；编辑器代码只用于资源加工，运行时通过LOD/渲染/物理系统读取资产。
- 学习重点：网格和UV、LOD屏幕高度与相机距离、PBR通道及色彩空间、静态与动态光源、体积照明、批处理与对象数的差异；不要把减面等同建模或把通行测试等同FPS测试。
