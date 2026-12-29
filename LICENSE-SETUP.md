# Unity 许可设置（构建 APK 的唯一卡点）

Unity Personal 免费版现在不能离线手动激活，本地和 GitHub CI 构建都必须用 Unity 账号登录激活一次。

## sen 需要做的（二选一）
1. 注册免费 Unity ID：https://id.unity.com （邮箱注册即可，Personal 免费）
2. 然后选一条：
   - A. 把 Unity 账号邮箱+密码通过安全库给 Muse，Muse 在本机 Unity Hub/Editor 登录激活后本地构建 APK（密码不要发聊天里）
   - B. 自己在 GitHub 仓库 Settings > Secrets and variables > Actions 里加 UNITY_EMAIL、UNITY_PASSWORD（以及按 GameCI 文档生成的 UNITY_LICENSE），然后手动触发 Build Android APK 工作流

## 已实测
- GitHub CI run 52559858944 失败原因：Missing Unity License File（secrets 为空）
- 代码、项目、CI 工作流都已就绪，许可到位后即可出 APK
