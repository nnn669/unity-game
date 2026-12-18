# Coin Catcher · Unity 2D 小游戏

一个「接金币躲炸弹」的 2D 小游戏：Unity 2022.3 LTS + 代码程序化生成场景，GitHub Actions 自动构建 WebGL 并发布到 GitHub Pages，手机浏览器直接玩。

## 玩法

- 左右拖动（鼠标 / 触摸）或按 `←` `→` / `A` `D` 移动篮子
- 接黄色金币 +1 分，碰到红色炸弹 -1 命（共 3 命）
- 分数越高速度越快、炸弹越多；结束后点击 / 空格 / R 重开

## 项目结构

```
Assets/Scripts/GameBootstrap.cs   # 全部游戏逻辑：运行时自建相机、角色、敌人、UI、音效
Assets/Editor/AutoBuild.cs        # 无头构建入口 BuildWebGL：生成场景 → 设参数 → 出 WebGL 包
Packages/manifest.json            # 内置模块依赖
ProjectSettings/ProjectVersion.txt # Unity 2022.3.62f1
.github/workflows/build.yml       # 构建 WebGL + 上传 Artifact + 部署 GitHub Pages
.github/workflows/get-license.yml # 生成 .alf 激活文件（获取个人免费许可证用）
```

场景 `Assets/Scenes/Main.unity` 不提交，由 `AutoBuild.BuildWebGL` 在 CI 中程序化创建，所以仓库里只需维护代码。

## 首次启用构建（3 个 Secrets）

仓库 **Settings → Secrets and variables → Actions** 添加：

| Secret | 内容 |
| --- | --- |
| `UNITY_LICENSE` | `Unity_lic.ulf` 文件的完整文本 |
| `UNITY_EMAIL` | Unity 账号邮箱 |
| `UNITY_PASSWORD` | Unity 账号密码 |

还没有 `.ulf` 时：

1. 运行工作流 **Get Unity Activation File (.alf)**
2. 下载产出的 `.alf` 文件
3. 打开 https://license.unity3d.com/manual ，登录 Unity 账号（可免费注册），上传 `.alf`，选择 Personal（免费）许可证，下载 `Unity_lic.ulf`
4. 把 `.ulf` 的文件内容（整段 XML 文本）填进 `UNITY_LICENSE`

之后 push 到 `main` 会自动：构建 WebGL → 上传 `webgl-build` Artifact → 部署到 GitHub Pages。
构建完成后游戏地址：`https://nnn669.github.io/unity-game/`

## 改玩法

所有玩法参数都在 `Assets/Scripts/GameBootstrap.cs` 里：

- `PLAY_HALF_W`：玩法区域半宽
- `UpdateSpawner` / `SpawnItem`：掉落间隔、速度、炸弹概率、金币密度
- `Collect`：接金币 / 炸弹的效果（分数、命数、震屏）
- `OnGUI`：HUD 文本与结束界面
