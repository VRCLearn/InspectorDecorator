<p align="center">
  <a href="https://github.com/VRCLearn/UnityDecorator"><img src="../Packages/com.vrclearn.inspectordecorator/Documentation~/UnityDecorator.svg" width="84" alt="UnityDecorator"></a>
</p>

<p align="center">
  <a href="../README.md">English</a> &nbsp; · &nbsp; <a href="README.ja-JP.md">日本語</a> &nbsp; · &nbsp; <a href="README.ko-KR.md">한국어</a> &nbsp; · &nbsp; <strong>简体中文</strong> &nbsp; · &nbsp; <a href="README.zh-TW.md">繁體中文</a>
</p>

<h1 align="center"><img src="assets/demos/zh-CN/overview.svg" width="100%" alt="InspectorDecorator · 选择历史与书签。 固定窗口，批量复制和粘贴组件。"></h1>

<p align="center">
  <a href="#install-via-git"><img src="assets/buttons/zh-CN/upm.svg" alt="通过 Git 安装"></a>
  <a href="https://github.com/VRCLearn/InspectorDecorator/releases/latest"><img src="assets/buttons/zh-CN/download.svg" alt="下载 .unitypackage"></a>
  <a href="https://vrclearn.github.io/InspectorDecorator/"><img src="assets/buttons/zh-CN/vpm.svg" alt="通过 VPM 安装"></a>
</p>

<p align="center">Unity 2022.3+ &nbsp; · &nbsp; 仅限编辑器 &nbsp; · &nbsp; <a href="#installation">安装</a> &nbsp; · &nbsp; <a href="#usage">使用指南</a></p>

## 主要功能

### 选择历史与书签

用箭头前后浏览选择历史。把对象或资源拖到顶栏即可添加书签，也可以**右键点击顶栏**添加当前选择。

<p align="center"><img src="assets/demos/zh-CN/bookmarks.svg" alt="选择历史与书签"></p>

### 浮动组件检查器

**按住 Alt 点击组件标题栏**，即可在独立窗口中查看和编辑组件。点击图钉可让窗口在失去焦点后保持打开。**按住 Alt 拖动标题栏**可直接固定窗口。

<p align="center"><img src="assets/demos/zh-CN/pin.svg" alt="浮动组件检查器"></p>

### 批量复制与粘贴

依次点击所需组件标题栏上的**复制图标**。选择目标对象后，点击 **粘贴组件** 批量添加组件。一次撤销即可还原整批操作。

<p align="center"><img src="assets/demos/zh-CN/clipboard.svg" alt="批量复制与粘贴"></p>

<a id="installation" name="installation"></a>

## 安装

需要 **Unity 2022.3 或更高版本**。每个项目只安装一份，插件仅在编辑器中运行。

<a id="install-via-git" name="install-via-git"></a>

### 通过 Git 安装

在 Package Manager 中选择 **Add package from git URL**，输入下方地址。要固定版本，请在地址末尾加上 `#` 和[发行标签](https://github.com/VRCLearn/InspectorDecorator/releases)。

```text
https://github.com/VRCLearn/InspectorDecorator.git?path=/Packages/com.vrclearn.inspectordecorator
```

如果已有本地源码，请选择 **Add package from disk**，然后选择 `Packages/com.vrclearn.inspectordecorator/package.json`。

### VPM & UnityPackage

**使用 VCC 或 ALCOMD3？** [添加 VPM 仓库](https://vrclearn.github.io/InspectorDecorator/)，然后在项目中安装 **InspectorDecorator**。VPM 会同时安装 [VRCIcons](https://github.com/VRCLearn/VRCIcons) 1.0.0 或更高版本。

<details>
<summary><strong>手动添加 VPM 仓库</strong></summary>

将以下地址复制到包管理器中。

```text
https://vrclearn.github.io/InspectorDecorator/index.json
```

</details>

<details>
<summary><strong>直接下载 UnityPackage</strong></summary>

从[最新发行版](https://github.com/VRCLearn/InspectorDecorator/releases/latest)下载 `.unitypackage` 并导入 Unity。文件位于 `Assets/VRCLearn/InspectorDecorator`。

</details>

**UPM 和 UnityPackage** 均不会安装 VPM 依赖项。无需安装其他 Decorator 插件或 VRCIcons 也能使用本工具。

<a id="usage" name="usage"></a>

## 使用指南

打开 **Tools → UnityDecorator → InspectorDecorator → Settings**，或在 Preferences 中选择 **UnityDecorator → InspectorDecorator**。

<details>
<summary><strong>选择历史与书签</strong></summary>

箭头可前后浏览当前编辑器会话的选择历史。拖入游戏对象或资源，或右键点击顶栏添加当前选择。拖动书签排序，右键可移到最前或移除，中键直接移除。

</details>

<details>
<summary><strong>组件窗口与剪贴板</strong></summary>

按住 Alt 点击标题栏打开临时窗口，空间允许时优先在检查器左侧显示。失去焦点后窗口会关闭，点击图钉可固定。按住 Alt 拖动可按组件原尺寸固定窗口，抓取点始终跟随指针。折叠的组件会按原宽度展开，原检查器中的组件保持折叠。

再次点击复制图标可将组件移出剪贴板。选中目标后点击 Add Component 下方的粘贴按钮批量添加。Transform 只能向已有 Transform 粘贴数值。要只粘贴数值，点击匹配标题栏上的剪贴板图标，有多个匹配项时从菜单选择。点击 × 清空剪贴板。

剪贴板保留复制时的数值。批量添加会将组件之间及指向所属对象的引用重新映射到目标。若有不兼容的组件或失效的场景引用，整批操作会取消。

</details>

<details>
<summary><strong>运行模式与字段操作</strong></summary>

运行时点击现有组件的 Save，记录点击时的数值。再次点击可取消。回到编辑模式后自动应用，仍需正常保存场景才能写入磁盘。仅在运行期间存在的对象和引用无法保留。

编辑模式下，将鼠标移到标准脚本字段上，点击重置图标或使用右键菜单。预制体实例只还原该字段的覆盖值。在设置中隐藏 Script 字段后，点击标准标题栏中的脚本图标可定位文件，双击打开。

</details>

<details>
<summary><strong>快捷键</strong></summary>

将焦点切到检查器。对单个组件操作时，将鼠标停在对应标题栏上。编辑文本或同时编辑多个对象时保留 Unity 原生操作。

**Ctrl/Cmd + Shift + E** 折叠全部组件，已全部折叠时展开。**Shift + E** 仅展开当前组件。**A** 切换启用状态。

**X** 在编辑模式下移除组件，默认关闭。可在「检视窗口快捷键 → 移除组件」开启。「移除前确认」默认开启，显示组件和 GameObject 名称。Transform 和其他组件必需的依赖项受保护。可撤销删除。

</details>

<details>
<summary><strong>偏好设置与数据</strong></summary>

外观设置可隐藏帮助、预设和 Script 字段。精简模式下悬停显示操作。「组件 → 启用图标补充包」默认开启，关闭后标题栏和浮动窗口恢复 Unity 原生图标。

默认每个组件最多打开三个窗口。调整「每个组件的窗口上限」或关闭「允许同一组件打开多个窗口」以复用一个窗口。图标和窗口上限与 HierarchyDecorator 分开设置，调低上限不会关闭已有窗口。

个人设置按项目保存在 `UserSettings/UnityDecorator/InspectorDecorator.Settings.asset`，书签保存在 `UserSettings/UnityDecorator/InspectorDecorator.Data.asset`。未保存场景的书签保留位置，首次保存场景时才写入磁盘。添加、排序和移除均支持撤销与重做。语言通过 EditorPrefs 共享，运行期间保存的值存入 SessionState，结束运行时读取并清除。

还原设置会保留书签和语言。自定义检查器仍自行绘制字段。标题栏功能依赖 Unity 内部接口，升级 Unity 后请核对。

</details>

## UnityDecorator 套件

[**UnityDecorator**](https://github.com/VRCLearn/UnityDecorator) · [ProjectDecorator](https://github.com/VRCLearn/ProjectDecorator) · [HierarchyDecorator](https://github.com/VRCLearn/HierarchyDecorator) · [AnimationDecorator](https://github.com/VRCLearn/AnimationDecorator) · [VRCIcons](https://github.com/VRCLearn/VRCIcons)

## 许可证

可选 [MIT](../LICENSE-MIT.md) 或 [Apache-2.0](../LICENSE-APACHE.md)（`MIT OR Apache-2.0`）。授权范围见 [NOTICE.md](../NOTICE.md)。
