# v1.10.1 · Android ARM64 测试版

本版把游戏引擎和 v1.10.0 的游戏逻辑重新编译为 ARM64。安装包约 53.4 MiB，支持只运行 64 位应用的安卓设备。32 位旧机仍可下载 v1.10.0。[下载 ARM64 版](https://github.com/SCUliujiacheng/sanguo-ai-enhanced/releases/download/v1.10.1/sanguo-ai-enhanced-v1.10.1-arm64.apk) · [下载 32 位旧版](https://github.com/SCUliujiacheng/sanguo-ai-enhanced/releases/download/v1.10.0/sanguo-ai-enhanced-v1.10.0.apk)

## 从 v1.10.0 更新

保留已安装的游戏，打开新 APK，选择“更新”。进入“继续游戏”后，先核对存档的君主和年份。卸载旧版会有丢失本地存档的风险。[安装与存档说明](https://github.com/SCUliujiacheng/sanguo-ai-enhanced/blob/v1.10.1/docs/INSTALL.md)

两个版本的包名均为 `com.castle6.sanguo.sangx`，版本代码从 16 升至 17。签名工具核对了两个 APK 的证书，SHA-256 均为 `9e39ce1ac568d89b90c09cc54915bacd6d0100b943a6d69bc2d9bbd60e76271c`。发布附件中的 `SHA256SUMS.txt` 用于核对下载的 APK 文件。

## 验证范围

- **安卓启动与操作**　在仅支持 64 位应用的 Android 15 模拟器上，v1.10.0 因缺少匹配架构而无法安装。v1.10.1 安装成功，系统识别为 `arm64-v8a`。冷启动后通过触控选择剧本、拖动难度滑条，选曹操进入官渡争锋，查看内政、战略地图与许昌城。新局难度默认 0%。
- **安卓存盘与读档**　在官渡争锋存入曹操的战局，关闭进程并重新启动后，读回 200 年、10 城、25 将。在同一模拟器导入 v1.10.0 写出的第八槽测试旧档，经“继续游戏”进入北伐中原，核对到 231 年、曹睿、28 城、34 将。旧版无法安装在该模拟器上，系统从旧版原地更新的全过程尚待兼容两版的手机验证。
- **旧存档数据**　在电脑上用 v1.10.0 的存档代码写出北伐中原第 231 年的战局，再用新版逻辑读取并另存。测试核对了 28 城、34 将、城库的 43,221 金及 +187% 难度。另存后的 XML 各字段一致。
- **原生库**　游戏使用 Unity 2022.3.62f3 和 IL2CPP。引擎、启动库与游戏逻辑均已验证为 AArch64 ELF64，加载段通过 16 KiB 对齐检查。模拟器使用 4 KiB 内存页，由宿主转译执行 ARM64 代码。小米 HyperOS 实机运行情况仍待验证。
