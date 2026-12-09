# 团队协作流程

平台：GitHub（由原 Gitee 迁移；迁移尚未完成）。
官方仓库地址：待负责人确认后公布。迁移完成之前，不使用旧 Gitee 地址开始新任务，也不自行升级旧 Unity 工程。

## 分支
- main：验收后的稳定版本，不直接开发功能。
- develop：日常集成分支，由 ZBW 审核合并。
- 成员任务分支：从最新官方 develop 创建，一个任务一个分支，如 feat/exploration-map、feat/inventory-ui。

## 成员操作
1. 等待负责人确认 GitHub 新版 HDRP 基线已发布后，Fork 官方 GitHub 仓库到个人账号。
2. Clone 自己的 Fork，设置 upstream 指向官方 GitHub 仓库，拉取最新 develop，并基于它创建任务分支。
3. 在任务分支完成当周任务；提交并推送个人 Fork。
4. 发起 Pull Request（PR）：base repository 为官方仓库、base 为 develop；compare 为个人 Fork 的任务分支。注明完成内容并附所要求的测试场景、截图或录屏。
5. 根据审核意见在同一任务分支继续提交，PR 自动更新，负责人审核后合并。

## 负责人操作
1. 审核 PR，避免成员直接修改 main。
2. 将验收通过的 PR 合并进 develop，检查整合后能否运行。
3. 达到稳定里程碑后，再从 develop 向 main 提交发布 PR。
4. 下一周开始前，成员先同步官方 develop。

## 常用命令（需先用正式仓库链接替换占位符）
```bash
git remote add upstream <官方 GitHub 仓库 URL>
git fetch upstream
git switch -c feat/exploration-map upstream/develop
git add <本次任务文件>
git commit -m "feat: exploration map prototype"
git push -u origin feat/exploration-map
```

只提交本次相关源文件及 Unity .meta；不提交 Library、Temp、Logs、UserSettings、打包输出、个人缓存或本地回退备份。大文件以正式仓库的 Git LFS 配置为准。AI 开发约束与提示词由负责人另行提供。
