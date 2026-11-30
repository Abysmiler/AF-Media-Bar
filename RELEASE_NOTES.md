# AF Media Bar 1.8.0 — Nons 联动、频谱重做与封面取色

新增 Nons Player 播放队列联动（实验性功能），重做频谱样式与专辑封面取色，并带来逐来源歌词代理与统一设备电量。

项目将在下个版本更名为 AF Desktop，会有更低的占用、更好看的外观以及更多新功能！
将会花很长的时间打磨，绝对不会辜负大家的期待！💕

## 🎧 Nons Player 联动

<details>
<summary>联动 Nons Player：任务栏查看播放队列与单击切歌</summary>

Nons Player 是一款轻量、跨平台、支持多音源的音乐播放器。本版本接入 Nons 本地开放 API 并新增播放队列实验入口，可在任务栏直接打开队列面板查看播放队列歌曲，快捷切歌。

</details>

## 🎨 外观与频谱

<details>
<summary>重做频谱跟随与六种样式</summary>

统一设置页预览与真实频谱视觉，新增面积曲线、光点等六种样式并默认使用面积曲线。提高柱数与内容高度上限，统一渐变并默认关闭峰值标记；采集改为状态对账，减少设备通知引发的反复重建。

</details>

<details>
<summary>强调色支持从专辑封面取色</summary>

在「外观 → 强调色」中新增「从专辑封面取色」。切歌时自动提取封面主色并保证与深浅背景的最低对比度，同步更新应用与控件强调色；没有封面时自动回退系统强调色。

</details>

<details>
<summary>封面边缘进度升级并新增注水样式</summary>

封面边缘进度改为紧贴轮廓的细线描边，并新增「注水」样式，从底部以双层错相位水波呈现播放进度，仅在播放且可见时驱动动画。放大替身同步进度环与水波相位，消除放大缩回时的闪烁。

</details>

## 🎵 歌词与取词

<details>
<summary>按来源配置歌词代理并测试连通性</summary>

在「歌词 → 歌词来源代理」中可逐个为音源选择跟随系统或直连（默认跟随系统，仅作用于歌词请求），并支持一键测试网络连通性，汽水音乐返回 200 空响应时准确识别为不可达。优化列表行布局，测试结果不再挤动按钮，也不再出现空白悬停标签。

</details>

<details>
<summary>Apple Music 原名还原与罗马音补全</summary>

支持将 Apple Music 译名还原为原名后再检索歌词（含手动取词规则），提升外语曲目命中率。补齐 QQ 音乐罗马音并保留酷狗 KRC 内嵌罗马音；罗马音补取按本轮剩余时间执行，超时后保留已获取的正文与译文。

</details>

<details>
<summary>改进本地双语歌词拆分与取词稳定性</summary>

按时间戳保守拆分本地 LRC、ASS 和 SRT 文件中的正文、译文与音译。修复繁简转换触发同一句歌词重复滚动、中点写法与 QQ 音乐括号别名拖累 LRCLIB 取词及酷狗偏移问题；等待新曲目时长稳定后再取词，并对失败请求逐步延长重试间隔。

</details>

## 🧩 小组件与完整面板

<details>
<summary>统一设备电量、性能项完整名称回归</summary>

合入统一设备电量功能并补齐观察器防抖与边界处理；性能小组件新增「纯数值 2」显示样式，显示完整的性能项名称。

</details>

## 🔧 稳定性与迁移准备

<details>
<summary>SMTC 串行宿主与未来更名更新兼容</summary>

移除第三方 SMTC 封装，改用自有串行 STA 宿主统一处理媒体读取、封面拉取与播放控制，并融合酷狗与网易云读取层校验。同时为后续仓库更名为 `af-desktop/AF-Desktop` 提前预留更新清单与亮点目录回退端点，保障老版本平滑收到后续版本通知。

</details>

## 下载与安装

系统要求与安装方式见 [README](https://github.com/af-desktop/AF-Media-Bar#readme)。安装包和便携版均自带 .NET 运行时。

- `AFMediaBar-Setup-v1.8.0-win-x64.exe`：安装版。
- `AFMediaBar-v1.8.0-win-x64.zip`：便携版，解压即用。

请使用同一 Release 的 `SHA256SUMS.txt` 核对下载文件。

## 贡献者

感谢 [Gorden-86](https://github.com/Gorden-86)、[jiamingl610-design](https://github.com/jiamingl610-design)、[Tz-WIND](https://github.com/Tz-WIND)、[leter6626](https://github.com/leter6626)和 [DustOn-CL](https://github.com/DustOn-CL)的贡献，以及反馈问题和支持项目的用户。
