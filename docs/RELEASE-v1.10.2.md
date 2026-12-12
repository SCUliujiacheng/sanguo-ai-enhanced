# v1.10.2 · 直接进入游戏主菜单

打开游戏后，加载完成即进入《三国群英传》原主菜单。本版使用 Unity 6 的启动设置关闭了「Made with Unity」动画。[Android ARM64 安装包](https://github.com/SCUliujiacheng/sanguo-ai-enhanced/releases/download/v1.10.2/sanguo-ai-enhanced-v1.10.2-arm64.apk)

已有 v1.10.1 的玩家保留已安装的游戏，打开新 APK 选择“更新”即可。新旧版包名、签名相同，Android 版本代码从 17 升至 18。只支持 32 位应用的手机可继续使用 v1.10.0。[安装与存档](https://github.com/SCUliujiacheng/sanguo-ai-enhanced/blob/v1.10.2/docs/INSTALL.md) · [32 位旧版](https://github.com/SCUliujiacheng/sanguo-ai-enhanced/releases/download/v1.10.0/sanguo-ai-enhanced-v1.10.0.apk)

## 构建

使用 Unity 6000.0.85f2、IL2CPP 和 ARM64 构建，目标为 Android API 35。已从签名 APK 读回启动画面与 Unity 标志两个设置，均为关闭。引擎与游戏原生库通过 16 KiB 对齐检查。[本版实际使用的 Unity 构建脚本](https://github.com/SCUliujiacheng/sanguo-ai-enhanced/blob/v1.10.2/scripts/unity/SanguoAndroidBuild.cs)

## 安卓验证

在同一台仅支持 64 位应用的 Android 15 模拟器上，从启动前开始录屏并逐帧对照。v1.10.1 录到 97 帧 Unity 标志，v1.10.2 的 365 帧中为 0 帧，加载后直接出现原主菜单。

从 v1.10.1 覆盖安装后，两个测试存档的文件校验值与更新前一致。通过“继续游戏”载入了北伐中原的曹睿存档，核对到 231 年、28 城、34 将，并进入洛阳地图。
