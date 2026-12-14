// Copyright (c) 2026 VRCLearn.
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace InspectorDecorator.Editor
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

        // English source text is the fallback. Columns: Japanese, Korean, traditional and simplified Chinese.
        private static readonly Dictionary<string, string[]> Translations = new Dictionary<string, string[]>
        {
            { "Language", new[] { "言語", "언어", "語言", "语言" } },
            { "Restore Default Settings", new[] { "既定の設定に戻す", "기본 설정 복원", "恢復預設設定", "恢复默认设置" } },
            { "Restore", new[] { "元に戻す", "복원", "恢復", "恢复" } },
            { "Restore Defaults", new[] { "既定に戻す", "기본값 복원", "恢復預設", "恢复默认" } },
            { "Reset shared language to Auto", new[] { "共通の言語設定を自動に戻しますか？", "공유 언어를 자동으로 되돌리시겠습니까?", "將共用語言恢復為自動偵測？", "将共享语言恢复为自动检测？" } },
            { "No settings to reset", new[] { "リセットできる設定はありません", "초기화할 설정이 없습니다", "沒有可重設的設定", "暂无可重置的设置" } },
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
            { "GitHub Repository", new[] { "GitHub リポジトリ", "GitHub 저장소", "GitHub 儲存庫", "GitHub 仓库" } },
            { "General", new[] { "一般", "일반", "一般", "常规" } },
            { "Visual", new[] { "外観", "모양", "外觀", "外观" } },
            { "Icons", new[] { "アイコン", "아이콘", "圖示", "图标" } },
            { "Remove", new[] { "削除", "제거", "移除", "移除" } },
            { "Cancel", new[] { "キャンセル", "취소", "取消", "取消" } },
            { "Show", new[] { "表示", "표시", "顯示", "显示" } },
            { "Enable Icons", new[] { "アイコンを有効化", "아이콘 활성화", "啟用圖示", "启用图标" } },
            { "Inspector Toolbar", new[] { "Inspector ツールバー", "Inspector 도구 모음", "Inspector 工具列", "Inspector 工具栏" } },
            { "Show Header Shortcuts", new[] { "ヘッダーショートカットを表示", "헤더 바로 가기 표시", "顯示標題快捷入口", "显示标题快捷入口" } },
            { "Show Favorites Button", new[] { "お気に入りボタンを表示", "즐겨찾기 버튼 표시", "顯示收藏按鈕", "显示收藏按钮" } },
            { "Component Icons", new[] { "コンポーネントアイコン", "컴포넌트 아이콘", "元件圖示", "组件图标" } },
            { "Show Component Icons", new[] { "コンポーネントアイコンを表示", "컴포넌트 아이콘 표시", "顯示元件圖示", "显示组件图标" } },
            { "Click To Toggle Component", new[] { "クリックでコンポーネントを切り替え", "클릭으로 컴포넌트 전환", "點擊切換元件", "点击切换组件" } },
            { "Will clicking the icon toggle the component", new[] { "アイコンをクリックしてコンポーネントの有効状態を切り替えます。", "아이콘을 클릭하여 컴포넌트의 활성 상태를 전환합니다.", "點擊圖示以切換元件的啟用狀態。", "点击图标以切换组件的启用状态。" } },
            { "Click to toggle; Alt-click to inspect.", new[] { "クリックで切り替え、Alt+クリックで検査。", "클릭하여 전환하고 Alt+클릭하여 검사합니다.", "點擊切換，Alt+點擊檢視。", "点击切换，Alt+点击检查。" } },
            { "Alt-click to inspect.", new[] { "Alt+クリックで検査。", "Alt+클릭하여 검사합니다.", "Alt+點擊檢視。", "Alt+点击检查。" } },
            { "Dim Disabled Components", new[] { "無効なコンポーネントを暗くする", "비활성 컴포넌트 흐리게", "淡化停用的元件", "淡化禁用的组件" } },
            { "Favorites", new[] { "お気に入り", "즐겨찾기", "收藏", "收藏" } },
            { "Inspector Favorites", new[] { "Inspector のお気に入り", "Inspector 즐겨찾기", "Inspector 收藏", "Inspector 收藏" } },
            { "Bookmark Object", new[] { "オブジェクトをお気に入りに追加", "오브젝트 즐겨찾기 추가", "收藏物件", "收藏对象" } },
            { "Remove Bookmark", new[] { "お気に入りから削除", "즐겨찾기 해제", "取消收藏", "取消收藏" } },
            { "Open Favorites", new[] { "お気に入りを開く", "즐겨찾기 열기", "開啟收藏", "打开收藏" } },
            { "Inspect", new[] { "インスペクターを開く", "Inspector 열기", "檢視", "检查" } },
            { "Inspect Component", new[] { "コンポーネントを検査", "컴포넌트 검사", "檢視元件", "检查组件" } },
            { "Inspect Object", new[] { "オブジェクトを検査", "오브젝트 검사", "檢視物件", "检查对象" } },
            { "Right-click for favorites", new[] { "右クリックでお気に入りを表示", "오른쪽 클릭으로 즐겨찾기", "右鍵開啟收藏選項", "右键打开收藏选项" } },
            { "Add Selection", new[] { "選択項目を追加", "선택 항목 추가", "新增選取項目", "添加所选项" } },
            { "Drag objects, components or assets here", new[] { "オブジェクト、コンポーネント、アセットをここにドラッグ", "오브젝트, 컴포넌트 또는 에셋을 여기에 드래그", "將物件、元件或資源拖曳至此", "将对象、组件或资源拖到此处" } },
            { "No favorites yet", new[] { "お気に入りはまだありません", "즐겨찾기가 없습니다", "尚無收藏", "暂无收藏" } },
            { "No matching favorites", new[] { "一致するお気に入りがありません", "일치하는 즐겨찾기가 없습니다", "沒有符合的收藏", "没有匹配的收藏" } },
            { "Unavailable", new[] { "利用できません", "사용 불가", "無法使用", "不可用" } },
            { "Target missing or scene not loaded", new[] { "対象がないか、シーンが読み込まれていません", "대상이 없거나 씬이 로드되지 않았습니다", "目標遺失或場景尚未載入", "目标丢失或场景尚未加载" } },
            { "Move Up", new[] { "上へ移動", "위로 이동", "向上移動", "上移" } },
            { "Move Down", new[] { "下へ移動", "아래로 이동", "向下移動", "下移" } },
            { "Pin", new[] { "固定", "고정", "固定", "固定" } },
            { "Unpin", new[] { "固定を解除", "고정 해제", "取消固定", "取消固定" } },
            { "Close", new[] { "閉じる", "닫기", "關閉", "关闭" } },
            { "Missing Script", new[] { "スクリプトがありません", "누락된 스크립트", "遺失腳本", "缺失脚本" } },
            { "Restore the default Inspector settings? Favorites will be kept.", new[] { "Inspector 設定を既定値に戻しますか？お気に入りは保持されます。", "Inspector 설정을 복원할까요? 즐겨찾기는 유지됩니다.", "要恢復 Inspector 預設設定嗎？收藏會保留。", "要恢复 Inspector 默认设置吗？收藏会保留。" } },
            { "The target is unavailable. Reopen its scene.", new[] { "対象を利用できません。シーンを開き直してください。", "대상을 사용할 수 없습니다. 씬을 다시 여세요.", "目標無法使用。請重新開啟其場景。", "目标不可用。请重新打开其场景。" } },
            { "Favorite(s) added", new[] { "お気に入りを追加しました", "즐겨찾기 추가됨", "已新增收藏", "已添加收藏" } },
            { "Personal favorites are saved in UserSettings/UnityDecorator/InspectorDecorator.Data.asset.", new[] { "個人のお気に入りは UserSettings/UnityDecorator/InspectorDecorator.Data.asset に保存されます。", "개인 즐겨찾기는 UserSettings/UnityDecorator/InspectorDecorator.Data.asset에 저장됩니다.", "個人收藏儲存於 UserSettings/UnityDecorator/InspectorDecorator.Data.asset。", "个人收藏保存在 UserSettings/UnityDecorator/InspectorDecorator.Data.asset。" } },
        };

        private static readonly Dictionary<string, GUIContent> Contents = new Dictionary<string, GUIContent>();
        private static readonly Dictionary<string, GUIContent[]> EnumContents = new Dictionary<string, GUIContent[]>();
        private static SettingsLanguage language;
        private static SettingsLanguage automaticLanguage = SettingsLanguage.English;

        static SettingsLocalization()
        {
            // A first GUI access can happen while DockArea is being serialized.
            // Read EditorPrefs on the next editor tick, never in the type initializer.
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
            // Auto can stay selected while its resolved language changes at startup.
            RefreshContents();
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

        private static void RefreshContents()
        {
            // Update existing GUIContent references, including cached tabs and context menus.
            foreach (KeyValuePair<string, GUIContent> entry in Contents)
            {
                int separator = entry.Key.IndexOf('\0');
                entry.Value.text = Text(entry.Key.Substring(0, separator));
                entry.Value.tooltip = Text(entry.Key.Substring(separator + 1));
            }

            LanguageChanged?.Invoke();
            UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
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

        internal static GUIContent Icon(string icon, string tooltip)
        {
            GUIContent content = Content(string.Empty, tooltip);
            content.image = EditorGUIUtility.IconContent(icon).image;
            return content;
        }

        internal static GUIContent[] EnumLabels(string[] names)
        {
            string key = string.Join("\0", names);
            if (!EnumContents.TryGetValue(key, out GUIContent[] labels))
            {
                labels = new GUIContent[names.Length];
                for (int i = 0; i < names.Length; i++)
                    labels[i] = Content(names[i]);
                EnumContents.Add(key, labels);
            }
            return labels;
        }
    }
}
