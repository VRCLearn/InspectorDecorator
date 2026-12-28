# 使用指南

[InspectorDecorator](README.zh-TW.md)

<a id="installation" name="installation"></a>

## 安裝

需要 **Unity 2022.3 或更高版本**。每個專案只安裝一份，外掛程式僅在編輯器中執行。

<a id="install-via-git" name="install-via-git"></a>

### 透過 Git 安裝

在 Package Manager 中選擇 **Add package from git URL**，輸入下方網址。要固定版本，請在網址末尾加上 `#` 和[發行標籤](https://github.com/VRCLearn/InspectorDecorator/releases)。

```text
https://github.com/VRCLearn/InspectorDecorator.git?path=/Packages/com.vrclearn.inspectordecorator
```

如果已有本機原始碼，請選擇 **Add package from disk**，然後選擇 `Packages/com.vrclearn.inspectordecorator/package.json`。

### VPM & UnityPackage

**使用 VCC 或 ALCOMD3？** [新增 VPM 套件庫](https://vrclearn.github.io/InspectorDecorator/)，然後在專案中安裝 **InspectorDecorator**。VPM 會一併安裝 EditorIcons 和 VRCIcons。

<details>
<summary><strong>手動新增 VPM 套件庫</strong></summary>

將以下網址貼到套件管理員中。

```text
https://vrclearn.github.io/InspectorDecorator/index.json
```

</details>

<details>
<summary><strong>直接下載 UnityPackage</strong></summary>

從[最新發行版](https://github.com/VRCLearn/InspectorDecorator/releases/latest)下載 `.unitypackage` 並匯入 Unity。檔案位於 `Assets/VRCLearn/InspectorDecorator`。

</details>

透過 Git 或 UnityPackage 安裝時，預設使用 Unity 原始圖示。需要其他圖示時，再安裝 [EditorIcons](https://github.com/VRCLearn/EditorIcons) 和 VRCIcons 等圖示庫。

<a id="usage" name="usage"></a>

## 使用指南

開啟 **Tools → UnityDecorator → InspectorDecorator → Settings**，或在 Preferences 中選擇 **UnityDecorator → InspectorDecorator**。

<details>
<summary><strong>選擇記錄與收藏</strong></summary>

箭頭可前後瀏覽目前編輯器工作階段的選擇記錄。拖入遊戲物件或資產，或右鍵點選頂端工具列新增目前選擇。拖曳收藏排序，右鍵可移至最前或移除，中鍵直接移除。

</details>

<details>
<summary><strong>元件視窗與剪貼簿</strong></summary>

按住 Alt 點選標題列開啟臨時視窗，空間允許時優先在檢查器左側顯示。失去焦點後視窗會關閉，點選圖釘可固定。按住 Alt 拖曳可按元件原尺寸固定視窗，抓取點始終跟隨游標。收合的元件會按原寬度展開，原檢查器中的元件維持收合。

再次點選複製圖示可將元件移出剪貼簿。選取目標後點選 Add Component 下方的貼上按鈕批次新增。Transform 只能向已有 Transform 貼上數值。要只貼上數值，點選相符的標題列上的剪貼簿圖示，有多個比對項時從選單選擇。點選 × 清除剪貼簿。

剪貼簿保留複製時的數值。批次新增會將元件之間及指向所屬物件的引用重新對應到目標。若有不兼容的元件或失效的場景引用，整批操作會取消。

</details>

<details>
<summary><strong>播放模式與欄位操作</strong></summary>

播放時點選現有元件的 Save，記錄點選時的數值。再次點選可取消。回到編輯模式後自動套用，仍需正常儲存場景才能寫入磁碟。僅在播放期間存在的物件和引用無法保留。

編輯模式下，將滑鼠移到標準指令碼欄位上，點選重設圖示或使用右鍵選單。Prefab 執行個體只復原該欄位的覆寫值。在設定中隱藏 Script 欄位後，點選標準標題列中的指令碼圖示可定位檔案，按兩下開啟。

</details>

<details>
<summary><strong>快速鍵</strong></summary>

將焦點切到檢查器。對單一元件操作時，將滑鼠停在對應標題列上。編輯文字或同時編輯多個物件時保留 Unity 原生操作。

**Ctrl/Cmd + Shift + E** 收合全部元件，已全部收合時展開。**Shift + E** 僅展開目前元件。**A** 切換啟用狀態。

**X** 在編輯模式下移除元件，預設關閉。可在「檢視視窗快捷鍵 → 移除元件」開啟。「移除前確認」預設開啟，顯示元件和 GameObject 名稱。Transform 和其他元件必需的相依套件受保護。可復原刪除。

</details>

<details>
<summary><strong>偏好設定與資料</strong></summary>

外觀設定可隱藏幫助、預設和 Script 欄位。精簡模式下停留顯示操作。「元件 → 啟用圖示補充包」預設開啟，關閉後標題列和浮動視窗恢復 Unity 原生圖示。

預設每個元件最多開啟三個視窗。調整「每個元件的視窗上限」或關閉「允許同一元件開啟多個視窗」以重複使用一個視窗。圖示和視窗上限與 HierarchyDecorator 分開設定，調低上限不會關閉已有視窗。

個人設定按專案儲存在 `UserSettings/UnityDecorator/InspectorDecorator.Settings.asset`，收藏儲存在 `UserSettings/UnityDecorator/InspectorDecorator.Data.asset`。未儲存場景的收藏保留位置，首次儲存場景時才寫入磁碟。新增、排序和移除均支援復原與重做。語言透過 EditorPrefs 共用，播放期間儲存的值存入 SessionState，結束播放時讀取並清除。

復原設定會保留收藏和語言。自訂檢查器仍自行繪製欄位。標題列功能依賴 Unity 內部介面，升級 Unity 後請核對。

</details>
