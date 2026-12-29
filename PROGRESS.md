# 胡闹客舱 Unity 安卓版 进度

- 2026-12-29 23:58 sen 要求:按原作玩法重做,安卓版,Unity引擎,局域网联机,不预留广告位。
- 版权边界:只借鉴玩法机制,模型/美术/名字/文案全部原创,不复制原作素材。
- 环境摸底:磁盘空闲148G,内存7.8G(可用约1.1G,紧张),4核,无现成Unity/dotnet。
- 路线:先写完整Unity项目(程序化生成场景),再攻构建(本机Unity许可 or GitHub Actions GameCI)。
- Codex(77625 gemini-3-flash, GPT协议)生成:Layout/GameState/PlayerController/CabinBuilder/PassengerView/LanDiscovery/Bootstrap/BuildScript,共约1200行。
- 审查修复:ClientNetworkTransform命名空间、EventSystem缺失、房间列表每帧重建、Solo自动开局、HUD挡触摸、CabinBuilder静态Destroy、鼠标点击误触互动。
- 联机选型:Netcode for GameObjects 1.8.1(官方,主机权威,UnityTransport UDP直连局域网,无需服务器);房间发现UDP广播47777+IP兜底。
- Unity 2022.3.62f1 Editor+Android模块后台下载中(~1.8MB/s)。
- GitHub公开仓库 https://github.com/xunyi0827/ChaosFlightUnity 已推送。
- CI实测(run 52559858944)失败:Missing Unity License File,UNITY_LICENSE/EMAIL/PASSWORD secrets为空。Personal版离线手动激活已被Unity关闭,CI/本地构建都需要Unity账号登录激活。
- Codex审查修复枚举byte/NetworkList字段初始化/SetConnectionData;我核对NGO1.8.1文档改运行时AddNetworkPrefab注册预制体。
- CI改手动触发,等许可secrets再跑。
- 本机Unity Editor下载中(4.15G,带宽约1.8MB/s,分段续传;曾因/tmp tmpfs 512M写满失败一次,已改workspace续传)。Android模块677M同步下载。
- 代码全部完成并推送,APK唯一卡点=Unity许可(需sen的Unity账号)。
- 本机Unity 2022.3.62f1 Editor下载解压完成,-version验证通过。-createManualActivationFile可生成.alf,但日志:No ULF license found / Token not found;Personal离线激活已被Unity关闭,仍需sen Unity账号登录激活。
- Android模块pkg已下载(677M),待许可后装入Editor/Data/PlaybackEngines/AndroidPlayer并补SDK/NDK/JDK。
