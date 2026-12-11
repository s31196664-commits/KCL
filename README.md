# KCL

Windows 上的便携 Minecraft 启动器，由 KK 制作。打开默认进入 Java 版，右上角可以切换到 Windows 基岩版。KCL 在微光 3.3.0 的基础上继续开发，保留账户、实例、下载与管理功能，重新设计了界面。

[下载 KCL](https://github.com/s31196664-commits/KCL/releases/latest/download/KCL.zip) · [下载对应源码](https://github.com/s31196664-commits/KCL/releases/latest/download/KCL-source.zip) · [全部版本](https://github.com/s31196664-commits/KCL/releases) · [反馈](https://github.com/s31196664-commits/KCL/issues)

![KCL 启动界面](docs/kcl-home.png)

## 安装与启动

1. 下载并解压 KCL.zip。压缩包里只有 KCL.exe。
2. 把 KCL.exe 放进可写的独立文件夹，再双击运行。支持 Windows 10 / 11 x64，无需单独安装 .NET；需要的 Java 由启动器按需准备。
3. 在「下载 → 原版游戏」选择版本和加载器。装过 Minecraft 的话，也可以在首页点击「添加游戏文件夹」，选中包含 versions 文件夹的游戏根目录。
4. 回到「启动」，选择账号、游戏文件夹和版本，再点击「启动游戏」。

![KCL 启动页](docs/KCL-home.png)

## 账号与版本

| 场景 | 操作 |
| --- | --- |
| 本地离线单人 | 「启动 → 离线」，填 3–16 位英文字母、数字或下划线。名称参与生成离线 UUID，改名可能让同一个存档把你当作另一位玩家。 |
| Microsoft 正版登录 | 发布者配置获准的 KCL 应用后，首页选择「正版 → 登录」，在 Microsoft 系统浏览器中完成授权。浏览器回调不通时可改用设备码。未配置的构建见 [登录应用配置](docs/microsoft-login.md)。 |
| 下载 Java 版 | 「下载 → 原版游戏」可浏览正式版、快照、远古版与愚人节版本，并配置 Forge、NeoForge、Fabric、Quilt 等加载器。OptiFine、Iris 等选项按游戏和加载器兼容性显示。 |
| 模组、整合包和材质 | 在「下载」选模组、整合包、资源包或光影，可按游戏版本、加载器与来源筛选；已下载资源也可从首页导入或管理。 |
| Java 与内存 | 「设置 → 常规」检测或指定 Java；「性能优化」设置内存与渲染兼容选项。建议先使用自动分配。 |
| Windows 基岩版 | 从右上角切换。可检测正式版和 Preview、通过 Microsoft Store 安装、启动已安装的游戏，以及导入支持的基岩资源。账户由游戏内管理。 |

Modrinth 可直接使用。CurseForge 需要 API Key；GitHub Token 为可选项，主要用于提高访问 GitHub API 的限额。凭据由当前 Windows 用户加密保存，跨电脑或跨账户迁移后可能需要重新登录或填写。

## 便携目录与迁移

| 路径 | 内容 |
| --- | --- |
| KCL.exe | 启动器本体，数据不打包在 ZIP 内。 |
| KCL/data | 设置、加密账户和导入的背景。 |
| KCL/dependencies | 启动器下载的 Java 等依赖。 |
| KCL/downloads、KCL/logs、KCL/updates | 缓存与下载、日志、签名更新及更新备份。 |
| .minecraft | 便携 Java 版的版本、存档、模组与共享资源。 |

从微光或 KCL 3.4.0 升级：退出旧启动器后，把新 KCL.exe 放到旧程序所在的目录。若只有 WG，KCL 首次运行会将其迁移为 KCL；原生 .minecraft 原地保留。若 KCL 和 WG 同时存在，KCL 只用已有 KCL，不合并两个目录。需要同时使用两款启动器时，建议分开安装。

迁移这套便携安装时，应一起复制 KCL.exe、KCL 与 .minecraft。手动添加的外部游戏目录不会一起移动，搬到新电脑后可重新添加。删除整个游戏目录会删除该目录内的存档，建议先备份。

## 界面与更新

- 「设置 → 个性化」可以替换背景、调整透明度和关闭动效。关闭后保留静态玻璃样式，导航不再滑动；Windows 关闭系统动画时也会收敛动效。
- 「设置 → 版本更新」允许手动检查。更新包验证签名、构建编号和 SHA-256 后才会替换启动器，并保留旧程序的备份。更新源迁移到 KCLreleases 后，旧版若仍使用原地址，请优先从 GitHub 下载新版。
- 下载失败可先到「任务」查看进度和错误；启动失败可从「设置 → 查看日志」检查。提交反馈时，请附游戏版本、加载器、复现步骤，并删掉日志里的个人路径、令牌或密钥。

## 源码与编译

源码可在本仓库浏览，发行页的 KCL-source.zip 对应发布构建。代码使用 C#、WPF 和 .NET 8。项目由 KCL.csproj 定义，MainWindow.xaml 与各功能视图负责界面，PortableLayout.cs 管理数据迁移，Updates.cs 验证和应用更新。

```powershell
dotnet publish KCL.csproj -c Release -o artifacts
./artifacts/KCL.exe --self-test
```

可执行文件为 Windows x64 自包含单文件。自检报告保存在 KCL/logs/selftest-report.txt，部分检查会联网。仓库包含更新公钥，不包含签名私钥、玩家数据或 API 密钥。

## 致谢与许可

KCL 的布局参考 [PCL2（龙腾猫跃）](https://github.com/Meloong-Git/PCL)，界面、动效与图标独立制作。代码使用 [MIT 许可证](LICENSE)；Minecraft 纹理和第三方标志等仍由原权利方授权，见 [第三方说明](THIRD-PARTY-NOTICES.md)。KCL 与 Mojang、Microsoft 和 PCL2 没有隶属关系。

