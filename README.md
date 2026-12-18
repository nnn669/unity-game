# Unity 游戏项目（骨架）

Android 手机上写代码（Minis）→ GitHub Actions 用 GameCI 构建 WebGL → 自动部署 GitHub Pages，手机浏览器直接玩。

当前仓库只有**构建流水线 + 空白项目骨架**，玩法代码等确定后再往里加。

## 目录

```
Assets/Editor/AutoBuild.cs        # 无头构建入口：程序化创建空场景 → 设参数 → 构建 WebGL 到 Builds/WebGL
Packages/manifest.json            # 内置模块依赖
ProjectSettings/ProjectVersion.txt # Unity 2022.3.62f1 LTS
.github/workflows/build.yml       # 构建 WebGL + 上传 Artifact + 部署 GitHub Pages
.github/workflows/get-license.yml # 生成 .alf 激活文件（获取个人免费许可证用）
```

## 开发约定

- 不提交场景 `.unity` 文件：`AutoBuild.cs` 在 CI 中程序化生成场景并加入 Build Settings
- 游戏逻辑建议用 `[RuntimeInitializeOnLoadMethod]` 在运行时构建对象，或后续改成代码生成场景，纯文本即可维护

## 首次启用构建（3 个 Secrets）

仓库 **Settings → Secrets and variables → Actions** 添加：

| Secret | 内容 |
| --- | --- |
| `UNITY_LICENSE` | `Unity_lic.ulf` 文件的完整文本 |
| `UNITY_EMAIL` | Unity 账号邮箱 |
| `UNITY_PASSWORD` | Unity 账号密码 |

还没有 `.ulf` 时：运行工作流 **Get Unity Activation File (.alf)** → 下载 `.alf` → 打开 https://license.unity3d.com/manual 登录 Unity 账号，上传 `.alf`，选 Personal（免费）许可证，下载 `Unity_lic.ulf` → 整段文本填入 `UNITY_LICENSE`。

之后 push 到 `main` 会自动构建并部署，游戏地址：`https://nnn669.github.io/unity-game/`
