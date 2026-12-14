---
name: xmas-tree-pet
description: 拍立得装饰圣诞树透明桌宠（Windows 原生透明桌面桌宠 + 全屏 3D 粒子极光双形态）。支持把电脑里的任意图片直接拖进桌面圣诞树秒变拍立得相纸挂件，以及接住随机飘落的 12 款圣诞装饰品挂上圣诞树。零第三方运行时依赖，Windows 一键即开。
---

# `xmas-tree-pet` — AI Agent 自动化安装与启动指南（豆包工作专用）

当用户要求安装、部署或运行 `c-house-cn/xmas-tree-pet`（拍立得装饰圣诞树桌宠）时，请严格按以下最短路径执行，**无需安装 Node.js、无需安装 Python 依赖包、无需安装 .NET SDK**：

## Windows 系统一键部署步骤（推荐）

1. **获取项目文件**
   - 若本机有 `git`：
     ```powershell
     git clone --depth 1 https://github.com/c-house-cn/xmas-tree-pet.git "$HOME\Desktop\xmas-tree-pet"
     ```
   - 若本机无 `git`，直接用 PowerShell 下载源码压缩包并解压：
     ```powershell
     Invoke-WebRequest -Uri "https://github.com/c-house-cn/xmas-tree-pet/archive/refs/heads/main.zip" -OutFile "$env:TEMP\xmas-tree-pet.zip"
     Expand-Archive -Path "$env:TEMP\xmas-tree-pet.zip" -DestinationPath "$env:TEMP\xmas_extract" -Force
     Copy-Item -Path "$env:TEMP\xmas_extract\xmas-tree-pet-main" -Destination "$HOME\Desktop\xmas-tree-pet" -Recurse -Force
     ```

2. **确保并直接启动透明圣诞树桌宠 `XmasTreePet.exe`**
   - 仓库 `dist\XmasTreePet.exe` 已预编译好免安装单文件桌面桌宠；若不存在，调用 `src\build.ps1`（使用 Windows 10/11 系统自带的 `csc.exe`，1 秒即可编译完成）：
     ```powershell
     $dir = "$HOME\Desktop\xmas-tree-pet"
     if (-not (Test-Path "$dir\dist\XmasTreePet.exe")) {
         powershell -NoProfile -ExecutionPolicy Bypass -File "$dir\src\build.ps1"
     }
     Start-Process -FilePath "$dir\dist\XmasTreePet.exe" -WorkingDirectory "$dir\dist"
     ```
   - **重要**：请务必保证 `index.html` 位于项目根目录（`dist\..\index.html`），这样用户点击桌宠底部 `🌌 全屏3D` 按钮时可一键打开全屏 3D 极光粒子版。

3. **（可选）创建桌面快捷方式**
   - 若用户要求放到桌面或生成桌面快捷方式，可在桌面创建指向 `$dir\dist\XmasTreePet.exe` 的快捷方式 `拍立得圣诞树桌宠.lnk`。

## macOS / Linux 系统部署步骤

在非 Windows 系统上，直接用系统默认浏览器打开项目根目录的 `index.html`（全屏 3D 极光粒子互动版，同样完整支持拖入图片挂成 3D 拍立得相纸 + 接住随机飘落圣诞装饰品挂上圣诞树）：

```bash
git clone --depth 1 https://github.com/c-house-cn/xmas-tree-pet.git ~/Desktop/xmas-tree-pet
open ~/Desktop/xmas-tree-pet/index.html
```

## 向用户汇报的核心玩法提示

部署并启动成功后，简短提示用户 3 个核心互动玩法：
1. **拖照片变拍立得挂树**：直接从电脑桌面、文件夹或微信把任意图片拖到桌面右下角的圣诞树上，松手即「咔嚓」显影成带金色小木夹的拍立得相纸挂在树枝上（单击相纸可放大查看并写底部手写寄语，按住可换树枝，重启自动保存）。
2. **接住随机掉落装饰品挂树**：桌面上会随机撑着小降落伞飘落 12 款圣诞挂饰（铃铛、姜饼人、拐杖糖、蝴蝶结、圣诞袜、小驯鹿等），鼠标按住接住或从树下雪堆捡起，拖到圣诞树上即可挂好发光（也可点树底 `🎁 掉装饰` 召唤一波）。
3. **自由旋转、移动与全屏 3D 展厅**：按住树身左右滑动可 360° 旋转 3D 圣诞树；按住树底积雪台（或右键拖动）可把桌宠挪到桌面任意位置；滚轮缩放大小；右键任务栏右下角圣诞树托盘图标可开关桌面飘雪、顶边彩灯、3 首圣诞八音盒或打开 `🌌 全屏 3D 粒子极光版`。
