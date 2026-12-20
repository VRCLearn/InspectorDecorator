<p align="center">
  <a href="https://github.com/VRCLearn/UnityDecorator"><img src="../Packages/com.vrclearn.inspectordecorator/Documentation~/UnityDecorator.svg" width="84" alt="UnityDecorator"></a>
</p>

<p align="center">
  <a href="../README.md">English</a> &nbsp; · &nbsp; <a href="README.ja-JP.md">日本語</a> &nbsp; · &nbsp; <strong>한국어</strong> &nbsp; · &nbsp; <a href="README.zh-CN.md">简体中文</a> &nbsp; · &nbsp; <a href="README.zh-TW.md">繁體中文</a>
</p>

<h1 align="center"><img src="assets/demos/ko-KR/overview.svg" width="100%" alt="InspectorDecorator · 선택 기록과 북마크. 컴포넌트 고정과 복사, 붙여넣기."></h1>

<p align="center">
  <a href="https://vrclearn.github.io/InspectorDecorator/"><img src="assets/buttons/ko-KR/vpm.svg" alt="VPM으로 설치"></a>
  <a href="https://github.com/VRCLearn/InspectorDecorator/releases/latest"><img src="assets/buttons/ko-KR/download.svg" alt=".unitypackage 다운로드"></a>
  <a href="#install-via-git"><img src="assets/buttons/ko-KR/upm.svg" alt="Git으로 설치"></a>
</p>

<p align="center">Unity 2022.3+ &nbsp; · &nbsp; 에디터 전용 &nbsp; · &nbsp; <a href="#installation">설치</a> &nbsp; · &nbsp; <a href="#usage">사용 안내</a></p>

## 주요 기능

### 선택 기록과 북마크

화살표로 이전 선택을 다시 확인하세요. 오브젝트나 에셋을 위쪽 바에 드래그하거나 **바를 우클릭**해 현재 선택을 북마크에 추가하세요.

<p align="center"><img src="assets/demos/ko-KR/bookmarks.svg" alt="선택 기록과 북마크"></p>

### 플로팅 인스펙터

**Alt 키를 누른 채 컴포넌트 헤더를 클릭**해 별도 창을 엽니다. 핀을 누르면 포커스를 옮겨도 창이 유지됩니다. **Alt 키를 누른 채 드래그**하면 바로 고정됩니다.

<p align="center"><img src="assets/demos/ko-KR/pin.svg" alt="플로팅 인스펙터"></p>

### 여러 컴포넌트 복사

원하는 헤더마다 **복사 아이콘**을 클릭하세요. 대상을 선택하고 **컴포넌트 붙여넣기**로 한꺼번에 추가합니다. 실행 취소 한 번으로 모두 되돌릴 수 있습니다.

<p align="center"><img src="assets/demos/ko-KR/clipboard.svg" alt="여러 컴포넌트 복사"></p>

<a id="installation" name="installation"></a>

## 설치

**Unity 2022.3 이상**이 필요합니다. 프로젝트마다 한 번만 설치하세요. 에디터에서만 실행됩니다.

<a id="install-via-git" name="install-via-git"></a>

### Git으로 설치

Package Manager에서 **Add package from git URL**을 선택하고 아래 URL을 입력하세요. 특정 버전을 고정하려면 끝에 `#`과 [릴리스 태그](https://github.com/VRCLearn/InspectorDecorator/releases)를 붙이세요.

```text
https://github.com/VRCLearn/InspectorDecorator.git?path=/Packages/com.vrclearn.inspectordecorator
```

로컬에 소스가 있다면 **Add package from disk**를 선택한 다음 `Packages/com.vrclearn.inspectordecorator/package.json`을 지정하세요.

### VPM & UnityPackage

**VCC 또는 ALCOMD3를 사용하시나요?** [VPM 저장소를 추가](https://vrclearn.github.io/InspectorDecorator/)한 다음 프로젝트에 **InspectorDecorator**를 설치하세요. VPM이 [VRCIcons](https://github.com/VRCLearn/VRCIcons) 1.0.0 이상도 함께 설치합니다.

<details>
<summary><strong>VPM 저장소 직접 추가</strong></summary>

다음 URL을 패키지 관리자에 붙여 넣으세요.

```text
https://vrclearn.github.io/InspectorDecorator/index.json
```

</details>

<details>
<summary><strong>UnityPackage 직접 다운로드</strong></summary>

[최신 릴리스](https://github.com/VRCLearn/InspectorDecorator/releases/latest)에서 `.unitypackage`를 내려받아 Unity로 임포트하세요. 파일은 `Assets/VRCLearn/InspectorDecorator`에 설치됩니다.

</details>

**UPM과 UnityPackage**는 VPM 종속 패키지를 설치하지 않습니다. 다른 Decorator 패키지나 VRCIcons 없이도 사용할 수 있습니다.

<a id="usage" name="usage"></a>

## 사용 안내

**Tools → UnityDecorator → InspectorDecorator → Settings**를 열거나 Preferences에서 **UnityDecorator → InspectorDecorator**를 선택하세요.

<details>
<summary><strong>선택 기록과 북마크</strong></summary>

화살표로 이동하는 기록은 현재 에디터 세션에만 남습니다. 게임 오브젝트나 에셋을 바에 드래그하거나 바를 우클릭해 현재 선택을 추가하세요. 드래그로 순서를 바꾸고 우클릭으로 맨 앞으로 이동하거나 삭제할 수 있습니다. 가운데 버튼으로도 삭제할 수 있습니다.

</details>

<details>
<summary><strong>컴포넌트 작업</strong></summary>

헤더를 Alt 키와 함께 클릭하면 가능하면 인스펙터 왼쪽에 임시 창이 열립니다. 포커스를 잃으면 닫히므로 계속 열어 두려면 핀을 누르세요. Alt 키를 누른 채 드래그하면 원래 크기와 잡은 지점을 유지한 채 고정됩니다. 접힌 컴포넌트는 원래 너비로 펼쳐지고 기존 인스펙터에서는 접힌 상태로 남습니다.

복사 아이콘을 다시 누르면 클립보드에서 제외됩니다. 대상을 선택하고 Add Component 아래의 붙여넣기 버튼으로 추가하세요. Transform은 기존 Transform에 값만 붙여넣을 수 있습니다. 값만 변경하려면 일치하는 헤더의 클립보드를 누르고 후보가 여러 개면 메뉴에서 고르세요. × 버튼으로 비웁니다.

복사한 시점의 값이 유지됩니다. 일괄 추가 시 복사한 컴포넌트 간 참조와 소유자 참조는 대상에 맞게 다시 연결됩니다. 추가할 수 없는 항목이나 끊어진 씬 참조가 있으면 전체 작업이 취소됩니다.

</details>

<details>
<summary><strong>플레이 모드 변경 사항과 필드</strong></summary>

플레이 중 기존 컴포넌트의 Save를 누르면 그 시점의 값이 기록됩니다. 다시 누르면 취소됩니다. 편집 모드로 돌아오면 값이 적용됩니다. 디스크에 남기려면 씬을 저장하세요. 플레이 중에만 존재하는 오브젝트와 참조는 유지할 수 없습니다.

편집 모드에서 표준 스크립트 필드에 마우스를 올리고 초기화 아이콘이나 컨텍스트 메뉴를 사용하세요. 프리팹 인스턴스에서는 해당 오버라이드만 되돌립니다. 설정에서 Script 필드를 숨기면 기본 헤더의 스크립트 아이콘을 클릭해 파일을 찾고 더블클릭해 열 수 있습니다.

</details>

<details>
<summary><strong>단축키</strong></summary>

인스펙터에 포커스를 두고 개별 작업은 해당 헤더에 마우스를 올립니다. 텍스트 입력과 다중 오브젝트 편집 중에는 Unity 기본 동작이 유지됩니다.

**Ctrl/Cmd + Shift + E**로 모두 접거나 모두 접혀 있으면 펼칩니다. **Shift + E**로 해당 항목만 펼치고 **A**로 활성 상태를 전환합니다.

**X**는 편집 모드에서 컴포넌트를 제거합니다. 기본적으로 꺼져 있으며 ‘인스펙터 단축키 → 컴포넌트 제거’에서 켭니다. ‘제거 전 확인’은 기본으로 켜져 있고 컴포넌트와 GameObject 이름을 표시합니다. Transform과 필수 종속 항목은 보호됩니다. 실행 취소로 복원할 수 있습니다.

</details>

<details>
<summary><strong>환경 설정과 데이터</strong></summary>

모양 설정에서 도움말, 프리셋, Script 필드를 숨길 수 있습니다. 간소화 모드에서는 마우스를 올리면 동작이 표시됩니다. ‘컴포넌트 → 아이콘 팩 활성화’는 기본으로 켜져 있으며 끄면 헤더와 플로팅 창에 Unity 기본 아이콘이 표시됩니다.

창은 기본적으로 컴포넌트당 세 개까지 열 수 있습니다. ‘컴포넌트당 최대 창 수’를 바꾸거나 ‘같은 컴포넌트에 여러 창 허용’을 꺼서 하나만 사용하세요. 아이콘과 창 제한은 HierarchyDecorator와 독립적입니다. 상한을 낮춰도 기존 창은 닫히지 않습니다.

프로젝트별 개인 설정은 `UserSettings/UnityDecorator/InspectorDecorator.Settings.asset`, 북마크는 `UserSettings/UnityDecorator/InspectorDecorator.Data.asset` 파일에 저장됩니다. 저장하지 않은 씬의 북마크는 순서를 유지하다가 씬을 처음 저장할 때 기록됩니다. 추가, 순서 변경, 삭제는 실행 취소와 다시 실행을 지원합니다. 언어는 EditorPrefs로 공유하며 플레이 중 저장한 값은 SessionState에 보관한 뒤 플레이 종료 시 사용하고 지웁니다.

초기화해도 북마크와 언어는 유지됩니다. 사용자 지정 인스펙터는 자체 필드를 그립니다. 헤더 통합은 내부 API를 사용하므로 Unity 업그레이드 시 확인하세요.

</details>

## UnityDecorator 도구 모음

[**UnityDecorator**](https://github.com/VRCLearn/UnityDecorator) · [ProjectDecorator](https://github.com/VRCLearn/ProjectDecorator) · [HierarchyDecorator](https://github.com/VRCLearn/HierarchyDecorator) · [AnimationDecorator](https://github.com/VRCLearn/AnimationDecorator) · [VRCIcons](https://github.com/VRCLearn/VRCIcons)

## 라이선스

[MIT](../LICENSE-MIT.md) 또는 [Apache-2.0](../LICENSE-APACHE.md) 중 선택하세요(`MIT OR Apache-2.0`). 허용 범위는 [NOTICE.md](../NOTICE.md)를 참조하세요.
