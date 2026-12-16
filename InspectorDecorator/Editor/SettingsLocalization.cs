// Copyright (c) 2026 VRCLearn.
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace VRCLearn.InspectorDecorator.Editor
{
    internal enum SettingsLanguage
    {
        Auto,
        English,
        Japanese,
        Korean,
        TraditionalChinese,
        SimplifiedChinese
    }

    [InitializeOnLoad]
    internal static class SettingsLocalization
    {
        private const string PreferenceKey = "com.vrclearn.unitydecorator.language";
        private const string LanguageListeners = PreferenceKey + ".listeners";
        private static readonly string[] LanguageCodes = { "auto", "en-US", "ja-JP", "ko-KR", "zh-TW", "zh-CN" };
        internal static readonly string[] LanguageNames = { "Auto", "English", "日本語", "한국어", "繁體中文", "简体中文" };

        private static readonly Dictionary<string, string[]> Translations = new Dictionary<string, string[]>
        {
            { "Language", new[] { "言語", "언어", "語言", "语言" } },
            { "Restore Defaults", new[] { "既定に戻す", "기본값 복원", "恢復預設", "恢复默认" } },
            { "No settings to reset", new[] { "リセットできる設定はありません", "초기화할 설정이 없습니다", "沒有可重設的設定", "暂无可重置的设置" } },
            { "Restore Default Settings", new[] { "既定の設定に戻す", "기본 설정 복원", "恢復預設設定", "恢复默认设置" } },
            { "Restore", new[] { "元に戻す", "복원", "恢復", "恢复" } },
            { "GitHub Repository", new[] { "GitHub リポジトリ", "GitHub 저장소", "GitHub 儲存庫", "GitHub 仓库" } },
            { "VRCLearn on GitHub", new[] { "GitHub の VRCLearn", "GitHub의 VRCLearn", "VRCLearn 的 GitHub 組織", "VRCLearn 的 GitHub 组织" } },
            { "Cancel", new[] { "キャンセル", "취소", "取消", "取消" } },
            { "Check for Updates", new[] { "更新を確認", "업데이트 확인", "檢查更新", "检查更新" } },
            { "Checking…", new[] { "確認中…", "확인 중…", "檢查中…", "检查中…" } },
            { "Open Release", new[] { "リリースを開く", "릴리스 열기", "開啟發行頁", "打开发布页" } },
            { "No public release", new[] { "公開版なし", "공개 버전 없음", "無公開版本", "无公开版本" } },
            { "Access limited", new[] { "アクセス制限", "접근 제한", "存取受限", "访问受限" } },
            { "Check failed", new[] { "確認失敗", "확인 실패", "檢查失敗", "检查失败" } },
            { "Unknown version", new[] { "バージョン不明", "버전 알 수 없음", "版本未知", "版本未知" } },
            { "Local is newer", new[] { "ローカル版が新しい", "로컬 버전이 최신", "本機版本較新", "本地版本较新" } },
            { "Up to date", new[] { "最新版です", "최신 버전", "已是最新版", "已是最新版" } },
            { "Installed Tools", new[] { "インストール済みツール", "설치된 도구", "已安裝的工具", "已安装的工具" } },
            { "UnityDecorator Home", new[] { "UnityDecorator ホーム", "UnityDecorator 홈", "UnityDecorator 首頁", "UnityDecorator 首页" } },
            { "General", new[] { "一般", "일반", "一般", "常规" } },
            { "Visual", new[] { "外観", "모양", "外觀", "外观" } },
            { "Shortcuts", new[] { "ショートカット", "단축키", "快捷鍵", "快捷键" } },
            { "Show Bookmark Names", new[] { "ブックマーク名を表示", "즐겨찾기 이름 표시", "顯示收藏名稱", "显示收藏名称" } },
            { "Navigation", new[] { "ナビゲーション", "탐색", "導覽", "导航" } },
            { "Show Navigation Bar", new[] { "ナビゲーションバーを表示", "탐색 표시줄 표시", "顯示導覽列", "显示导航栏" } },
            { "Drag objects or assets to bookmark them. Drag to reorder, middle-click to remove.", new[] { "オブジェクトやアセットをドラッグしてブックマークに追加。ドラッグで並べ替え、中クリックで削除。", "오브젝트나 에셋을 드래그해 즐겨찾기에 추가하세요. 드래그로 순서를 바꾸고 가운데 클릭으로 제거합니다.", "拖入物件或資產即可收藏。拖曳排序，按中鍵移除。", "拖入对象或资源即可收藏。拖动排序，中键取消收藏。" } },
            { "Components", new[] { "コンポーネント", "컴포넌트", "元件", "组件" } },
            { "Enable Icon Packs", new[] { "アイコンパックを有効にする", "아이콘 팩 활성화", "啟用圖示補充包", "启用图标补充包" } },
            { "Allow Multiple Windows per Component", new[] { "同じコンポーネントの複数ウィンドウを許可", "같은 컴포넌트에 여러 창 허용", "允許同一元件開啟多個視窗", "允许同一组件打开多个窗口" } },
            { "Windows per Component", new[] { "コンポーネントごとの上限", "컴포넌트당 최대 창 수", "每個元件的視窗上限", "每个组件的窗口上限" } },
            { "Each tool counts windows separately for each component instance. At the limit, an existing window gets focus.", new[] { "各ツールがコンポーネントのインスタンスごとにウィンドウ数を数えます。上限に達すると既存のウィンドウにフォーカスします。", "각 도구는 컴포넌트 인스턴스별로 창 수를 따로 계산합니다. 한도에 도달하면 기존 창에 포커스합니다.", "每個工具分別計算各元件實例的視窗數。達到上限時會切換至已開啟的視窗。", "每个工具分别统计同一组件实例的窗口数。达到上限时会切换到已打开的窗口。" } },
            { "Alt-click to Open, Alt-drag to Pin", new[] { "Alt＋クリックで開く、Alt＋ドラッグで固定", "Alt+클릭으로 열기, Alt+드래그로 고정", "Alt＋點擊開啟，Alt＋拖曳固定", "Alt＋点击打开，Alt＋拖动固定" } },
            { "Copy Multiple Components", new[] { "複数のコンポーネントをコピー", "여러 컴포넌트 복사", "複製多個元件", "复制多个组件" } },
            { "Save Changes in Play Mode", new[] { "再生中の変更を保存", "플레이 모드 변경 사항 저장", "儲存播放模式中的變更", "保存播放模式下的改动" } },
            { "Click Save on a component to keep its current values when Play Mode ends. Click again to cancel.", new[] { "コンポーネントの保存ボタンで、クリック時の値を再生終了後に反映します。もう一度クリックすると取り消せます。", "컴포넌트의 저장을 클릭하면 그 시점의 값이 플레이 모드 종료 후 적용됩니다. 다시 클릭하면 취소됩니다.", "按一下元件上的儲存按鈕，結束播放時套用當下的值。再次按一下可取消。", "点击组件上的保存按钮，退出播放时应用点击那一刻的值。再次点击可取消。" } },
            { "Reset Script Fields", new[] { "スクリプトのフィールドをリセット", "스크립트 필드 초기화", "重設腳本欄位", "重置脚本字段" } },
            { "Hover a field to reset it or use its context menu. Prefab overrides revert to the prefab value.", new[] { "フィールドにマウスを重ねるか、右クリックでリセットします。プレハブでは上書きした値を元に戻します。", "필드에 마우스를 올리거나 우클릭 메뉴에서 초기화하세요. 프리팹 오버라이드는 프리팹 값으로 돌아갑니다.", "將游標移到欄位或按右鍵即可重設。預製物件的覆寫項目會還原為原始值。", "悬停时点击重置按钮，或使用右键菜单。预制体实例中被覆盖的字段会恢复为预制体的值。" } },
            { "Component Headers", new[] { "コンポーネントのヘッダー", "컴포넌트 헤더", "元件標題列", "组件标题栏" } },
            { "Minimal Mode", new[] { "最小表示", "최소 모드", "精簡模式", "精简模式" } },
            { "Show component actions on hover. Keep the context menu available.", new[] { "マウスを重ねると操作ボタンを表示します。メニューは常に使用できます。", "마우스를 올리면 작업 버튼이 표시됩니다. 메뉴는 항상 사용할 수 있습니다.", "游標停留時才顯示操作按鈕，選單仍可隨時使用。", "悬停时显示操作按钮，菜单始终可用。" } },
            { "Hide Help", new[] { "ヘルプを非表示", "도움말 숨기기", "隱藏說明", "隐藏帮助" } },
            { "Hide Presets", new[] { "プリセットを非表示", "프리셋 숨기기", "隱藏預設集", "隐藏预设" } },
            { "Hide Script Field", new[] { "スクリプト欄を非表示", "스크립트 필드 숨기기", "隱藏腳本欄位", "隐藏脚本字段" } },
            { "Click the script icon to locate the script. Double-click to open it.", new[] { "アイコンをクリックしてスクリプトを表示し、ダブルクリックで開きます。", "스크립트 아이콘을 클릭하여 위치를 찾고 더블 클릭하여 엽니다.", "按一下腳本圖示可定位腳本，按兩下可開啟。", "单击脚本图标可定位脚本，双击可打开。" } },
            { "Animations", new[] { "アニメーション", "애니메이션", "動畫", "动画" } },
            { "Expand and Collapse", new[] { "展開と折りたたみ", "펼치기 및 접기", "展開與摺疊", "展开和折叠" } },
            { "Remove Component", new[] { "コンポーネントの削除", "컴포넌트 제거", "移除元件", "移除组件" } },
            { "Confirm Before Removing", new[] { "削除前に確認", "제거 전 확인", "移除前確認", "移除前确认" } },
            { "Remove {0} from “{1}”?", new[] { "「{1}」から {0} を削除しますか？", "“{1}”에서 {0}을(를) 제거할까요?", "要從「{1}」移除 {0} 嗎？", "要从“{1}”移除 {0} 吗？" } },
            { "X is off by default and unavailable in Play Mode.", new[] { "X は既定でオフです。再生モードでは使用できません。", "X는 기본적으로 꺼져 있으며 재생 모드에서는 사용할 수 없습니다.", "X 預設關閉，播放模式下無法使用。", "X 默认关闭，播放模式下不可用。" } },
            { "Inspector Shortcuts", new[] { "インスペクターのショートカット", "인스펙터 단축키", "檢視視窗快捷鍵", "检视窗口快捷键" } },
            { "Focus the Inspector and hover a component header. Shortcuts pause while typing.", new[] { "インスペクターにフォーカスしてヘッダーにマウスを重ねます。文字入力中は無効です。", "인스펙터에 포커스를 두고 컴포넌트 헤더에 마우스를 올리세요. 입력 중에는 단축키가 꺼집니다.", "先讓檢視視窗取得焦點，再將游標移到元件標題列。輸入文字時暫停快速鍵。", "先让检视窗口获得焦点，再把鼠标移到组件标题栏。输入文字时暂停快捷键。" } },
            { "Collapse or Expand All", new[] { "すべて開閉", "모두 접기 또는 펼치기", "全部摺疊或展開", "全部折叠或展开" } },
            { "Expand Only This Component", new[] { "このコンポーネントだけ展開", "이 컴포넌트만 펼치기", "僅展開此元件", "仅展开当前组件" } },
            { "Restore the default settings for {0}? Your data, language and other tools’ settings will be kept.", new[] { "{0} の設定を既定に戻しますか？データ、言語、他のツールの設定は保持されます。", "{0} 설정을 기본값으로 복원할까요? 데이터, 언어 및 다른 도구의 설정은 유지됩니다.", "要恢復 {0} 的預設設定嗎？將保留個人資料、語言和其他工具的設定。", "要恢复 {0} 的默认设置吗？将保留个人数据、语言和其他工具的设置。" } },
            { "Back", new[] { "戻る", "뒤로", "後退", "后退" } },
            { "Forward", new[] { "進む", "앞으로", "前進", "前进" } },
            { "Reveal Bookmark", new[] { "ブックマークを表示", "즐겨찾기 표시", "定位收藏項目", "定位收藏项" } },
            { "No matching bookmarks", new[] { "一致するブックマークがありません", "일치하는 즐겨찾기 없음", "沒有符合的收藏", "没有匹配的收藏" } },
            { "More Bookmarks", new[] { "その他のブックマーク", "즐겨찾기 더 보기", "更多收藏", "更多收藏" } },
            { "Object unavailable", new[] { "オブジェクトが見つかりません", "오브젝트를 찾을 수 없음", "物件無法使用", "对象不可用" } },
            { "Add Bookmark", new[] { "ブックマークを追加", "즐겨찾기 추가", "新增收藏", "添加收藏" } },
            { "Remove Bookmark", new[] { "ブックマークから削除", "즐겨찾기에서 제거", "移除收藏", "取消收藏" } },
            { "Move Bookmark", new[] { "ブックマークを移動", "즐겨찾기 이동", "移動收藏", "移动收藏" } },
            { "Move to Front", new[] { "先頭に移動", "맨 앞으로 이동", "移至最前", "移到最前" } },
            { "Toggle Component", new[] { "コンポーネントの有効と無効を切り替え", "컴포넌트 켜기 및 끄기", "切換元件啟用狀態", "切换组件启用状态" } },
            { "Copy Component", new[] { "コンポーネントをコピー", "컴포넌트 복사", "複製元件", "复制组件" } },
            { "Remove from Clipboard", new[] { "クリップボードから削除", "클립보드에서 제거", "從剪貼簿移除", "从剪贴板移除" } },
            { "Paste Component Values", new[] { "コンポーネントの値を貼り付け", "컴포넌트 값 붙여넣기", "貼上元件值", "粘贴组件值" } },
            { "Paste Components", new[] { "コンポーネントを貼り付け", "컴포넌트 붙여넣기", "貼上元件", "粘贴组件" } },
            { "Paste {0} Component", new[] { "コンポーネントを {0} 個貼り付け", "컴포넌트 {0}개 붙여넣기", "貼上 {0} 個元件", "粘贴 {0} 个组件" } },
            { "Paste {0} Components", new[] { "コンポーネントを {0} 個貼り付け", "컴포넌트 {0}개 붙여넣기", "貼上 {0} 個元件", "粘贴 {0} 个组件" } },
            { "Paste values in a matching header", new[] { "同じ種類のヘッダーで貼り付け", "같은 유형의 헤더에서 붙여넣기", "在同類元件標題列貼上", "在同类组件标题栏粘贴" } },
            { "Clear Component Clipboard", new[] { "クリップボードを空にする", "컴포넌트 클립보드 비우기", "清空元件剪貼簿", "清空组件剪贴板" } },
            { "Keep Play Mode Values", new[] { "再生中の値を保存", "플레이 모드 값 저장", "保留播放模式中的值", "保留播放模式下的值" } },
            { "Cancel Saved Values", new[] { "値の保存を取り消す", "값 저장 취소", "取消儲存", "取消保存" } },
            { "Could not restore component or scene reference", new[] { "コンポーネントまたはシーン参照を復元できません", "컴포넌트 또는 씬 참조를 복원할 수 없습니다", "無法還原元件或場景參照", "无法恢复组件或场景引用" } },
            { "Cannot add these components to this object.", new[] { "このオブジェクトにコンポーネントを追加できません。", "이 오브젝트에 컴포넌트를 추가할 수 없습니다.", "無法將這些元件加入此物件。", "无法将这些组件添加到此对象。" } },
            { "Could not paste these component values.", new[] { "コンポーネントの値を貼り付けられません。", "컴포넌트 값을 붙여넣을 수 없습니다.", "無法貼上這些元件值。", "无法粘贴这些组件值。" } },
            { "This component is required or read-only.", new[] { "このコンポーネントは必須または読み取り専用です。", "필수 또는 읽기 전용 컴포넌트입니다.", "這個元件為必要元件或唯讀。", "该组件为必需组件或只读。" } },
            { "This component references an object created during Play Mode.", new[] { "このコンポーネントは再生中に作成されたオブジェクトを参照しています。", "이 컴포넌트는 플레이 중에 생성된 오브젝트를 참조합니다.", "此元件參照了播放時建立的物件。", "该组件引用了播放时创建的对象。" } },
            { "Reset to Prefab Value", new[] { "プレハブの値に戻す", "프리팹 값으로 초기화", "還原預製物件的值", "恢复为预制体的值" } },
            { "Reset to Script Default", new[] { "スクリプトの既定値に戻す", "스크립트 기본값으로 초기화", "還原腳本預設值", "恢复为脚本默认值" } },
            { "No default value for this field.", new[] { "このフィールドに既定値がありません。", "이 필드에 기본값이 없습니다.", "此欄位沒有預設值。", "该字段没有默认值。" } },
            { "Pin", new[] { "固定", "고정", "釘選", "固定" } },
            { "Unpin", new[] { "固定解除", "고정 해제", "取消釘選", "取消固定" } },
            { "Close", new[] { "閉じる", "닫기", "關閉", "关闭" } },
        };

        private static readonly Dictionary<string, GUIContent> Contents = new Dictionary<string, GUIContent>();
        private static SettingsLanguage language = SettingsLanguage.Auto;
        private static SettingsLanguage automaticLanguage = SettingsLanguage.English;

        static SettingsLocalization()
        {
            // DockArea can deserialize GUIContent owners before Unity permits native
            // preference and system-language queries. Static lookups stay managed-only.
            EditorApplication.update += InitializeLanguage;
        }

        private static void InitializeLanguage()
        {
            EditorApplication.update -= InitializeLanguage;
            automaticLanguage = AutomaticLanguage();
            // Share changes inside this editor without requiring another Decorator assembly.
            var domain = AppDomain.CurrentDomain;
            var listeners = domain.GetData(LanguageListeners) as Action;
            domain.SetData(LanguageListeners, listeners + ApplyLanguage);
            ApplyLanguage();
        }

        private static void ApplyLanguage()
        {
            language = LoadLanguage();
            // Auto may still be Auto while its resolved language changed from the
            // safe English fallback. Refresh existing GUIContent references as well.
            RefreshContents();
            UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
        }

        private static void RefreshContents()
        {
            foreach (KeyValuePair<string, GUIContent> entry in Contents)
            {
                int separator = entry.Key.IndexOf('\0');
                entry.Value.text = Text(entry.Key.Substring(0, separator));
                entry.Value.tooltip = Text(entry.Key.Substring(separator + 1));
            }
            LanguageChanged?.Invoke();
        }

        internal static event Action LanguageChanged;

        private static SettingsLanguage LoadLanguage()
        {
            int index = Array.IndexOf(LanguageCodes, EditorPrefs.GetString(PreferenceKey, "auto"));
            return index < 0 ? SettingsLanguage.English : (SettingsLanguage)index;
        }

        private static SettingsLanguage AutomaticLanguage()
        {
            switch (Application.systemLanguage)
            {
                case SystemLanguage.Japanese:
                    return SettingsLanguage.Japanese;
                case SystemLanguage.Korean:
                    return SettingsLanguage.Korean;
                case SystemLanguage.ChineseTraditional:
                    return SettingsLanguage.TraditionalChinese;
                case SystemLanguage.Chinese:
                case SystemLanguage.ChineseSimplified:
                    return SettingsLanguage.SimplifiedChinese;
                default:
                    return SettingsLanguage.English;
            }
        }

        internal static SettingsLanguage Language
        {
            get => language;
            set
            {
                if ((int)value < 0 || (int)value >= LanguageCodes.Length || language == value)
                    return;

                EditorPrefs.SetString(PreferenceKey, LanguageCodes[(int)value]);
                (AppDomain.CurrentDomain.GetData(LanguageListeners) as Action)?.Invoke();
            }
        }

        internal static string Text(string source)
        {
            SettingsLanguage resolvedLanguage = language == SettingsLanguage.Auto ? automaticLanguage : language;
            if (string.IsNullOrEmpty(source) || resolvedLanguage == SettingsLanguage.English)
                return source;

            return Translations.TryGetValue(source, out string[] translations) ? translations[(int)resolvedLanguage - (int)SettingsLanguage.Japanese] : source;
        }

        internal static GUIContent Content(string text, string tooltip = null)
        {
            string key = text + "\0" + tooltip;
            if (!Contents.TryGetValue(key, out GUIContent content))
            {
                content = new GUIContent(Text(text), Text(tooltip));
                Contents.Add(key, content);
            }
            return content;
        }

    }
}
