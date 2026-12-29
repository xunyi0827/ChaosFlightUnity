# 胡闹客舱 ChaosFlight Unity 版

原创低多边形客舱协作小游戏（Unity 2022.3 LTS，安卓）。玩法：第三人称控制空乘在过道走动，
去餐车/柜子拿餐食、饮料、毛毯（双手最多拿 2 样），走到乘客跟前交付；处理气流倾斜、
行李掉落、小火情（拿灭火器）、乘客闹事（安抚）；航班计时结束结算分数。
所有模型、美术、文案均为程序化原创生成，不含任何第三方游戏素材。无广告。

## 联机（局域网）
- 同一 WiFi 下：一人点「创建房间（主机）」，其他人点「加入房间」，列表里会出现主机房间，点选加入；也可以手动输入主机 IP 加入（兜底）。
- 2-4 人协作，主机权威同步乘客需求/交付/事件/分数。单人点「单人飞行」即可。
- 网络层：Unity 官方 Netcode for GameObjects 1.8.1 + UnityTransport，UDP 7777；房间发现用 UDP 广播 47777。

## 操作
左虚拟摇杆移动，右下角「互动」键：拿取/交付/安抚/灭火/扶行李。编辑器里 WASD+空格。

## 构建
Unity 2022.3.62f1 + Android Build Support，打开项目后菜单 ChaosFlight/Build Android APK，
或命令行：Unity -batchmode -projectPath . -executeMethod ChaosFlight.Editor.BuildScript.BuildAndroid -quit
GitHub Actions 工作流见 .github/workflows/build-android.yml（需要 UNITY_LICENSE/UNITY_EMAIL/UNITY_PASSWORD secrets）。
