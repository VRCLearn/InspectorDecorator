<p align="center">
  <a href="https://github.com/VRCLearn/UnityDecorator"><img src="../Packages/com.vrclearn.inspectordecorator/Documentation~/UnityDecorator.svg" width="84" alt="UnityDecorator"></a>
</p>

<p align="center">
  <a href="../README.md">English</a> &nbsp; · &nbsp; <strong>日本語</strong> &nbsp; · &nbsp; <a href="README.ko-KR.md">한국어</a> &nbsp; · &nbsp; <a href="README.zh-CN.md">简体中文</a> &nbsp; · &nbsp; <a href="README.zh-TW.md">繁體中文</a>
</p>

<h1 align="center"><img src="assets/demos/ja-JP/overview.svg" width="100%" alt="InspectorDecorator · 選択履歴とブックマーク。 コンポーネントの固定とコピー。"></h1>

<p align="center">
  <a href="https://vrclearn.github.io/InspectorDecorator/"><img src="assets/buttons/ja-JP/vpm.svg" alt="VPM でインストール"></a>
  <a href="https://github.com/VRCLearn/InspectorDecorator/releases/latest"><img src="assets/buttons/ja-JP/download.svg" alt=".unitypackage をダウンロード"></a>
  <a href="#install-via-git"><img src="assets/buttons/ja-JP/upm.svg" alt="Git でインストール"></a>
</p>

<p align="center">Unity 2022.3+ &nbsp; · &nbsp; エディター専用 &nbsp; · &nbsp; <a href="#installation">インストール</a> &nbsp; · &nbsp; <a href="#usage">使い方</a></p>

## 主な機能

### 選択履歴とブックマーク

矢印で選択履歴を移動します。オブジェクトやアセットを上部バーにドラッグするか、**バーを右クリック** して現在の選択を登録します。

<p align="center"><img src="assets/demos/ja-JP/bookmarks.svg" alt="選択履歴とブックマーク"></p>

### フローティングインスペクター

**コンポーネントの見出しを Alt＋クリック** すると別ウィンドウで開きます。ピンを押すとフォーカスを移しても閉じません。**Alt＋ドラッグ** すると最初から固定されます。

<p align="center"><img src="assets/demos/ja-JP/pin.svg" alt="フローティングインスペクター"></p>

### 複数コンポーネントのコピー

各見出しの **コピーアイコン** をクリックします。貼り付け先を選び、**コンポーネントを貼り付け** でまとめて追加できます。1 回の Undo で元に戻せます。

<p align="center"><img src="assets/demos/ja-JP/clipboard.svg" alt="複数コンポーネントのコピー"></p>

<a id="installation" name="installation"></a>

## インストール

**Unity 2022.3 以降**が必要です。プロジェクトごとに 1 つだけインストールしてください。エディター内でのみ動作します。

<a id="install-via-git" name="install-via-git"></a>

### Git でインストール

Package Manager で **Add package from git URL** を選び、次の URL を入力します。バージョンを固定するには末尾に `#` と[リリースタグ](https://github.com/VRCLearn/InspectorDecorator/releases)を付けます。

```text
https://github.com/VRCLearn/InspectorDecorator.git?path=/Packages/com.vrclearn.inspectordecorator
```

ローカルに取得済みの場合は **Add package from disk** を選び、`Packages/com.vrclearn.inspectordecorator/package.json` を指定します。

### VPM & UnityPackage

**VCC または ALCOMD3 をお使いの場合**は、[VPM リポジトリを追加](https://vrclearn.github.io/InspectorDecorator/)し、プロジェクトに **InspectorDecorator** をインストールします。VPM では [VRCIcons](https://github.com/VRCLearn/VRCIcons) 1.0.0 以降も一緒にインストールされます。

<details>
<summary><strong>VPM リポジトリを手動で追加する</strong></summary>

次の URL をパッケージマネージャーに貼り付けます。

```text
https://vrclearn.github.io/InspectorDecorator/index.json
```

</details>

<details>
<summary><strong>UnityPackage を直接ダウンロードする</strong></summary>

[最新リリース](https://github.com/VRCLearn/InspectorDecorator/releases/latest)から `.unitypackage` をダウンロードし、Unity にインポートします。ファイルは `Assets/VRCLearn/InspectorDecorator` に配置されます。

</details>

**UPM と UnityPackage** では VPM の依存パッケージはインストールされません。他の Decorator ツールや VRCIcons がなくても単独で使えます。

<a id="usage" name="usage"></a>

## 使い方

**Tools → UnityDecorator → InspectorDecorator → Settings** を開くか、Preferences で **UnityDecorator → InspectorDecorator** を選びます。

<details>
<summary><strong>選択履歴とブックマーク</strong></summary>

矢印でたどれる履歴はエディターのセッション中だけ残ります。ゲームオブジェクトやアセットをバーにドラッグするか、バーを右クリックして選択中の項目を登録します。ドラッグで並べ替え、右クリックで先頭への移動や解除、中クリックで解除できます。

</details>

<details>
<summary><strong>コンポーネントの操作</strong></summary>

見出しを Alt＋クリックすると、空きがあればインスペクターの左側に一時ウィンドウが開きます。フォーカスを失うと閉じます。ピンを押すと固定できます。Alt＋ドラッグではつかんだ位置と元のサイズを保ったまま固定します。折りたたんだ項目は元の幅で展開され、元のインスペクターは閉じたままです。

コピーアイコンをもう一度押すと対象から外れます。追加するには貼り付け先を選び、Add Component の下の貼り付けボタンを押します。Transform は既存の Transform に値だけを貼り付けられます。値だけを変更する場合は一致する見出しのクリップボードを押し、候補が複数あれば選びます。× でクリアします。

コピー時点の値が保持されます。一括追加ではコピーしたコンポーネント間の参照と所有者への参照が貼り付け先に付け替えられます。追加できない項目やリンク切れのシーン参照があると処理全体が取り消されます。

</details>

<details>
<summary><strong>再生中の変更とフィールド</strong></summary>

再生中に既存コンポーネントの Save をクリックすると、その時点の値が記録されます。もう一度押すと取り消せます。編集モードに戻ると値が適用されるので、ディスクに残すにはシーンを保存します。再生中のみ存在するオブジェクトや参照は保持できません。

編集モードで標準スクリプトのフィールドにカーソルを合わせ、リセットアイコンか右クリックメニューを使います。プレハブインスタンスではその項目のオーバーライドを戻します。Script 欄を設定で非表示にすると、標準見出しのスクリプトアイコンをクリックしてファイルを選択し、ダブルクリックで開けます。

</details>

<details>
<summary><strong>ショートカット</strong></summary>

インスペクターにフォーカスを移します。個別操作では見出しにカーソルを合わせます。文字入力中や複数選択時は Unity 標準の操作が優先されます。

**Ctrl/Cmd + Shift + E** ですべて折りたたみ、全項目が閉じていれば展開します。**Shift + E** で対象だけを展開し、**A** で有効状態を切り替えます。

**X** は編集モードで対象を削除します。既定ではオフです。「インスペクターのショートカット → コンポーネントの削除」で有効にします。「削除前に確認」は既定でオンで、対象と GameObject の名前が表示されます。Transform と必須の依存先は保護され、削除は Undo で戻せます。

</details>

<details>
<summary><strong>環境設定とデータ</strong></summary>

外観設定でヘルプ、プリセット、Script 欄を隠せます。簡易モードではホバー時に操作が表示されます。「コンポーネント → アイコンパックを有効にする」をオフにすると見出しと別ウィンドウで Unity 標準アイコンを使います。既定はオンです。

ウィンドウは各コンポーネントにつき既定で 3 枚までです。「コンポーネントごとの上限」で変更するか「同じコンポーネントの複数ウィンドウを許可」をオフにして再利用します。アイコンと上限は HierarchyDecorator と独立し、上限を下げても開いているウィンドウは残ります。

個人設定は `UserSettings/UnityDecorator/InspectorDecorator.Settings.asset`、ブックマークは `UserSettings/UnityDecorator/InspectorDecorator.Data.asset` にプロジェクトごとに保存します。未保存シーンの登録は順序を保って初回保存時に書き込みます。追加・並べ替え・解除は Undo と Redo に対応します。言語は EditorPrefs で共有し、再生中の記録は SessionState に保持して再生終了時に消費します。

初期化してもブックマークと言語は保持されます。カスタムインスペクターは独自にフィールドを描画します。見出しの機能は内部 API を使うため Unity 更新時に動作を確認してください。

</details>

## UnityDecorator ツールセット

[**UnityDecorator**](https://github.com/VRCLearn/UnityDecorator) · [ProjectDecorator](https://github.com/VRCLearn/ProjectDecorator) · [HierarchyDecorator](https://github.com/VRCLearn/HierarchyDecorator) · [AnimationDecorator](https://github.com/VRCLearn/AnimationDecorator) · [VRCIcons](https://github.com/VRCLearn/VRCIcons)

## ライセンス

[MIT](../LICENSE-MIT.md) または [Apache-2.0](../LICENSE-APACHE.md)（`MIT OR Apache-2.0`）を選べます。許諾範囲は [NOTICE.md](../NOTICE.md) をご覧ください。
