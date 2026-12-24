# ArchiveHelper — Jellyfin 分类归档插件

Jellyfin 控制台侧边栏插件（与「媒体上传」同级），把「待整理」目录里的媒体文件按类型归档到本地磁盘的图片 / 视频书库，支持回收站与视频缩略图。

- 插件页名称：分类归档
- 插件 GUID：`3f8e2f4a-9c1d-4b7e-8a52-6d1f0c3b7e91`
- 当前版本：1.0.0.0
- 目标 ABI：10.9.9.0（在 Jellyfin 10.9 / 10.10 系列控制台页面测试）

## 功能

- 控制台「分类归档」页：列出待整理目录中的文件，支持全选 / 单选、缩略图预览、按类型归档
- 归档目标：图片 / 视频分别落到配置的本地磁盘目录（可插拔盘符，不做自动扫描）
- 回收站：删除进回收站，可单个或全部恢复到待整理
- 视频缩略图：调用 ffmpeg 抽帧，磁盘缓存，缓存目录可清理
- 自适应布局，移动端（手机浏览器）可操作

## 相关插件

- **媒体上传**（RemoteUpload，作者 GrandguyJS，MIT）：本插件的「待整理目录」默认读取该插件配置中的 `uploaddir`，未安装或读不到时回退到 `<程序数据目录上级>/uploads/待整理`。本仓库**不包含**该插件的任何代码或二进制文件。

## 安装

**方式一：下载安装包（推荐，不用编译）**

1. 打开 [Releases](https://github.com/qz-vvanna/jellyfin-plugin-archivehelper/releases) 下载 `ArchiveHelper-1.0.0.0.zip`
2. 解压得到 `ArchiveHelper.dll` 与 `meta.json`，放进 Jellyfin 插件目录：

   ```
   <Jellyfin 程序数据目录>/plugins/ArchiveHelper/
   ├── ArchiveHelper.dll
   └── meta.json
   ```

3. 重启 Jellyfin，控制台侧边栏出现「分类归档」

**方式二：取仓库内的文件**：用 `dist/ArchiveHelper.dll` 与仓库根目录的 `meta.json`，其余同上。

下面的目录结构供参考：

   ```
   <Jellyfin 程序数据目录>/plugins/ArchiveHelper/
   ├── ArchiveHelper.dll
   └── meta.json
   ```

2. 重启 Jellyfin。
3. 控制台 → 侧边栏出现「分类归档」，与「媒体上传」同级。

## 配置

页面内可设置：

- 待整理目录：默认读取「媒体上传」插件配置里的 `uploaddir`；读不到时回退到 `<程序数据目录上级>/uploads/待整理`
- 图片 / 视频归档目标目录
- 回收站目录

默认书库名「待整理」在源码中以字符串形式出现（`ArchiveController.cs` / `archive.html`），如需改名请自行替换后重新编译。

## 关于源码

`src/ArchiveHelper/` 下的 C# 与 HTML 资源由发布版 DLL 反编译整理而来，用作 GPL-2.0 意义上的「对应源码」参考，**不是一份可直接构建的工程**：

- 已修补反编译产生的非法语句（`RuntimeHelpers.CreateSpan`、`(Guid)(ref x)` 等）
- 仍残留反编译器常见问题：`File.xxx` 与 `ControllerBase.File(...)` 方法名冲突、`System.IO` / `System.Linq` / `System.Xml.Linq` 等 using 缺失、`Enumerator<>`、`SpecialFolder` 等类型未加命名空间

因此：

- 想直接使用插件，请用 `dist/ArchiveHelper.dll`
- 想二次开发，建议基于 Jellyfin 官方插件模板（`jellyfin-plugin-template`）重建工程，把 `ArchiveController.cs` 与 `archive.html` 作为逻辑参考移植
- 若要尝试恢复构建，需要补齐 using 并把 `File.*` 显式写成 `System.IO.File.*`；依赖程序集通过 `-p:JellyfinDir=<Jellyfin 安装目录>` 传入（`ArchiveHelper.csproj` 已预留该属性，无默认值）

## 许可证

GPL-2.0。本插件引用 Jellyfin 服务器程序集（`MediaBrowser.*`、`Jellyfin.Data` 等）并以其插件接口运行，按 GPL-2.0 作为衍生作品发布，全文见 `LICENSE`。

Jellyfin 本体同样以 GPL v2 发布，详见 <https://github.com/jellyfin/jellyfin>。

## 隐私说明

仓库与发布包内**不含**任何个人环境信息：没有本机用户名、盘符路径、局域网 IP、端口、Jellyfin API Key、用户 ID、账号或服务器地址。页面通过浏览器本地登录态（`localStorage` / `window.ApiClient`）向同源服务器请求数据，不向任何第三方域名发请求（资源内无 http/https 外链）。

## 免责

个人自用插件，按现状提供，不保证适配所有 Jellyfin 版本与文件类型；归档操作会移动文件，使用前请自行备份重要数据。
