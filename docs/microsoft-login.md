# KCL 的 Microsoft 正版登录

## 玩家如何登录

安装了已配置 KCL 登录应用的版本后，在主界面点「正版 → 登录」。在系统浏览器的 Microsoft 登录页选择拥有 Minecraft Java 版的个人账号并授权，然后返回 KCL 等待验证。

浏览器跳转失效时，可在登录窗口里选「改用设备码」。只在 Microsoft 自己的网页中填写账号、密码和代码。

如果 KCL 显示「登录应用未配置」，是发行包尚未配置应用，并非玩家账号有问题。没有获准的 KCL 应用时，改用设备码也不会跳过 Mojang 的应用审核。

## 发布者配置一次

1. 在 [Microsoft Entra 管理中心](https://entra.microsoft.com/) 使用有权注册应用的目录创建名为 KCL 的应用，选择支持个人 Microsoft 账号的账户类型。
2. 在「身份验证」中添加「移动和桌面应用程序」平台，登记回调地址 **http://localhost/oauth/callback**。如果要支持设备码，在高级设置启用「允许公共客户端流」。桌面应用不需要分发客户端密钥。
3. 从「概览」取得这个应用的「应用程序（客户端）ID」。按照 [Mojang 的 Java 游戏服务 API 审核说明](https://help.minecraft.net/hc/en-us/articles/16254801392141-New-Java-Edition-Game-Service-API-Review-or-Application-Process) 申请 API 访问，等待应用获准。Microsoft 网页授权成功与 Mojang 批准不是同一件事。
4. 获批后，在构建时填入 KCL 自己的应用 GUID：

    dotnet publish KCL.csproj -c Release -o artifacts -p:KclMicrosoftClientId=YOUR-KCL-APPLICATION-ID

预览版也能在「设置 → 账户与下载 → Microsoft 应用 Client ID」填入已获准的应用 ID。留空时使用发行版内置的 KCL 应用。应用 ID 本身不是密钥；密码、刷新令牌、授权码不应写入配置或发给他人。

## 实现与排查

- 浏览器登录使用 [Microsoft OAuth 授权码流程与 PKCE](https://learn.microsoft.com/en-us/entra/identity-platform/v2-oauth2-auth-code-flow)。KCL 使用随机 state 校验回调，只在本机回环地址临时监听。
- [设备码登录](https://learn.microsoft.com/en-us/entra/identity-platform/v2-oauth2-device-code)与浏览器授权使用同一个 KCL 应用 ID；后续都要通过 Xbox 和 Minecraft 服务验证 Java 档案。
- **Minecraft 403、应用注册无效：** 确认 KCL 的应用 ID 已通过 Mojang 审核。不要用目录 ID、账户邮箱或其他软件的应用 ID。
- **浏览器显示回调不匹配：** 检查是否选择桌面应用平台，回调路径是否一致。临时端口由 KCL 选择。
- **找不到 Java 档案：** 确认所选账号拥有 Java 版权益，并已在官方启动器创建 Java 玩家名。
- **已有账号：** 仍按最初登录使用的应用 ID 刷新。更换应用不会把原刷新令牌转交给新应用；原授权失效时需重新登录。账户文件继续按 Windows 用户加密。
