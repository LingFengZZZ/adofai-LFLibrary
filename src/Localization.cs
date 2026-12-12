namespace LFLibrary
{
    public static class Localization
    {
        public static int SystemLanguageCode = 1;
        public static int Resolve(int language)
        {
            if (language >= 1 && language <= 4) return language;
            return SystemLanguageCode >= 1 && SystemLanguageCode <= 4 ? SystemLanguageCode : 1;
        }

        internal static string Credit(int language, string role, string name)
        {
            string label = Text(language, role);
            return label + (Resolve(language) == 1 ? "：" : ": ") + (string.IsNullOrWhiteSpace(name) ? "—" : name);
        }

        public static string LanguageName(int language)
        {
            if (language == 0) return Text(0, "systemLanguage");
            switch (Resolve(language))
            {
                case 2: return "English";
                case 3: return "한국어";
                case 4: return "日本語";
                default: return "简体中文";
            }
        }

        public static string Text(int language, string key)
        {
            int l = Resolve(language);
            switch (key)
            {
                case "subtitle": return l == 2 ? "A Dance of Fire and Ice · Library" : l == 3 ? "얼불춤 · 라이브러리" : l == 4 ? "A Dance of Fire and Ice · ライブラリ" : "冰与火之舞 · 谱面库";
                case "all": return l == 2 ? "All Levels" : l == 3 ? "전체 레벨" : l == 4 ? "すべての譜面" : "全部谱面";
                case "workshop": return l == 2 ? "Workshop" : l == 3 ? "창작마당" : l == 4 ? "ワークショップ" : "创意工坊";
                case "local": return l == 2 ? "Local Levels" : l == 3 ? "로컬 레벨" : l == 4 ? "ローカル譜面" : "本地谱面";
                case "favorites": return l == 2 ? "Favorites" : l == 3 ? "즐겨찾기" : l == 4 ? "お気に入り" : "我的收藏";
                case "settings": return l == 2 ? "Settings" : l == 3 ? "설정" : l == 4 ? "設定" : "设置";
                case "refresh": return l == 2 ? "Refresh Levels" : l == 3 ? "레벨 새로고침" : l == 4 ? "譜面を更新" : "刷新谱面";
                case "backCustom": return l == 2 ? "Back to Custom Levels" : l == 3 ? "커스텀 레벨로 돌아가기" : l == 4 ? "カスタム譜面へ戻る" : "返回自定义关卡";
                case "hint": return l == 2 ? "F8 Toggle\nEsc Original UI\n↑ ↓ Select · Enter Play\n\nFavorites and tags are saved locally" : l == 3 ? "F8 전환\nEsc 원본 화면\n↑ ↓ 선택 · Enter 플레이\n\n즐겨찾기와 태그는 로컬에 저장됩니다" : l == 4 ? "F8 切替\nEsc オリジナル画面\n↑ ↓ 選択 · Enter プレイ\n\nお気に入りとタグはローカル保存" : "F8 切换界面\nEsc 返回原版\n↑ ↓ 选择 · Enter 开始\n\n收藏与标签保存在本地";
                case "library": return l == 2 ? "Library" : l == 3 ? "라이브러리" : l == 4 ? "ライブラリ" : "谱面选择";
                case "chartPst": return l == 2 ? "PST" : l == 3 ? "PST" : l == 4 ? "PST" : "PST";
                case "chartPrs": return l == 2 ? "PRS" : l == 3 ? "PRS" : l == 4 ? "PRS" : "PRS";
                case "chartFtr": return l == 2 ? "FTR" : l == 3 ? "FTR" : l == 4 ? "FTR" : "FTR";
                case "chartByd": return l == 2 ? "BYD" : l == 3 ? "BYD" : l == 4 ? "BYD" : "BYD";
                case "summary": return l == 2 ? "Summary" : l == 3 ? "요약" : l == 4 ? "概要" : "概要";
                case "recommendations": return l == 2 ? "Recommended charts" : l == 3 ? "추천 채보" : l == 4 ? "おすすめ譜面" : "推荐谱面";
                case "selectedChart": return l == 2 ? "Selected chart" : l == 3 ? "선택한 채보" : l == 4 ? "選択中の譜面" : "当前谱面";
                case "filters": return l == 2 ? "Search & filters" : l == 3 ? "검색 및 필터" : l == 4 ? "検索・絞り込み" : "搜索与筛选";
                case "referencePlay": return l == 2 ? "▶  Start" : l == 3 ? "▶  게임 시작" : l == 4 ? "▶  プレイ" : "▶  开始游戏";
                case "startButton": return l == 2 ? "▶  Play" : l == 3 ? "▶  시작" : l == 4 ? "▶  プレイ" : "▶  开始游玩";
                case "summaryButton": return l == 2 ? "···  Summary" : l == 3 ? "···  요약" : l == 4 ? "···  概要" : "···  概要";
                case "search": return l == 2 ? "Search title, artist, mapper or tags…" : l == 3 ? "제목, 아티스트, 제작자 또는 태그 검색…" : l == 4 ? "曲名、アーティスト、譜面制作者、タグを検索…" : "搜索歌曲、艺术家、谱师或标签…";
                case "clear": return l == 2 ? "Clear" : l == 3 ? "지우기" : l == 4 ? "クリア" : "清空";
                case "grid": return l == 2 ? "View: Grid" : l == 3 ? "보기: 격자" : l == 4 ? "表示：グリッド" : "视图：网格";
                case "carousel": return l == 2 ? "View: Carousel" : l == 3 ? "보기: 회전목마" : l == 4 ? "表示：カルーセル" : "视图：转盘";
                case "sortTitle": return l == 2 ? "Sort: Title" : l == 3 ? "정렬: 제목" : l == 4 ? "並べ替え：タイトル" : "排序：标题";
                case "sortArtist": return l == 2 ? "Sort: Artist" : l == 3 ? "정렬: 아티스트" : l == 4 ? "並べ替え：アーティスト" : "排序：艺术家";
                case "sortAuthor": return l == 2 ? "Sort: Mapper" : l == 3 ? "정렬: 제작자" : l == 4 ? "並べ替え：譜面制作者" : "排序：谱师";
                case "sortDifficulty": return l == 2 ? "Sort: Difficulty" : l == 3 ? "정렬: 난이도" : l == 4 ? "並べ替え：難易度" : "排序：难度";
                case "sortRecent": return l == 2 ? "Sort: Recent" : l == 3 ? "정렬: 최근 플레이" : l == 4 ? "並べ替え：最近プレイ" : "排序：最近游玩";
                case "previewHint": return l == 2 ? "Select a level to preview" : l == 3 ? "레벨을 선택해 미리보기" : l == 4 ? "譜面を選択してプレビュー" : "选择谱面查看预览";
                case "detail": return l == 2 ? "Level Details" : l == 3 ? "레벨 정보" : l == 4 ? "譜面詳細" : "谱面详情";
                case "emptyTitle": return l == 2 ? "Select a level" : l == 3 ? "레벨을 선택하세요" : l == 4 ? "譜面を選択" : "选择一张谱面";
                case "emptyArtist": return l == 2 ? "Click a card to preview details" : l == 3 ? "카드를 클릭해 상세 정보를 확인하세요" : l == 4 ? "カードをクリックして詳細を表示" : "点击卡片试听并查看详情";
                case "description": return l == 2 ? "Description" : l == 3 ? "설명" : l == 4 ? "譜面紹介" : "谱面简介";
                case "noDescription": return l == 2 ? "No description provided." : l == 3 ? "설명이 없습니다." : l == 4 ? "紹介文はありません。" : "该谱面暂无简介。";
                case "descriptionLoading": return l == 2 ? "Loading description…" : l == 3 ? "설명 불러오는 중…" : l == 4 ? "紹介文を読み込み中…" : "正在读取谱面简介…";
                case "descriptionReadError": return l == 2 ? "Could not read description. Refresh to retry." : l == 3 ? "설명을 읽지 못했습니다. 새로고침해 주세요." : l == 4 ? "紹介文を読み込めません。更新してください。" : "简介读取失败，请刷新后重试。";
                case "tags": return l == 2 ? "Personal tags, separated by spaces" : l == 3 ? "개인 태그를 공백으로 구분" : l == 4 ? "個人タグ（スペース区切り）" : "个人标签，用空格分隔";
                case "favorite": return l == 2 ? "☆ Add to Favorites" : l == 3 ? "☆ 즐겨찾기에 추가" : l == 4 ? "☆ お気に入りに追加" : "☆ 加入收藏";
                case "favorited": return l == 2 ? "★ Favorited" : l == 3 ? "★ 즐겨찾기됨" : l == 4 ? "★ お気に入り" : "★ 已收藏";
                case "openFolder": return l == 2 ? "Open Level Folder" : l == 3 ? "레벨 폴더 열기" : l == 4 ? "譜面フォルダを開く" : "打开所在文件夹";
                case "play": return l == 2 ? "Play" : l == 3 ? "플레이" : l == 4 ? "プレイ" : "开始游玩";
                case "browse": return l == 2 ? "Browse Folder" : l == 3 ? "폴더 보기" : l == 4 ? "フォルダを開く" : "浏览文件夹";
                case "original": return l == 2 ? "Original UI" : l == 3 ? "원본 화면" : l == 4 ? "オリジナル画面" : "原版界面";
                case "done": return l == 2 ? "Done" : l == 3 ? "완료" : l == 4 ? "完了" : "完成";
                case "theme": return l == 2 ? "Theme color" : l == 3 ? "테마 색상" : l == 4 ? "テーマカラー" : "主题色";
                case "iconColors": return l == 2 ? "Icon colors" : l == 3 ? "아이콘 색상" : l == 4 ? "アイコンの配色" : "图标颜色";
                case "iconColorsHint": return l == 2 ? "On: original game coloring. Off: source image appearance. Applies to cards and detail icons." : l == 3 ? "켜기: 게임 원본 색상. 끄기: 이미지 파일의 원래 모습. 카드 및 상세 아이콘에 적용됩니다." : l == 4 ? "オン：ゲーム本来の配色。オフ：画像ファイルの元の表示。カードと詳細アイコンに適用します。" : "打开：使用原版游戏的图标配色；关闭：保留图片源文件样式。对卡片和详情图标生效。";
                case "on": return l == 2 ? "On" : l == 3 ? "켜기" : l == 4 ? "オン" : "打开";
                case "off": return l == 2 ? "Off" : l == 3 ? "끄기" : l == 4 ? "オフ" : "关闭";
                case "applyTheme": return l == 2 ? "Apply Theme" : l == 3 ? "테마 적용" : l == 4 ? "テーマを適用" : "应用主题色";
                case "themeHint": return l == 2 ? "Theme color applies to accents and controls." : l == 3 ? "테마 색상은 강조 요소와 컨트롤에 적용됩니다." : l == 4 ? "テーマカラーはアクセントと操作部に適用されます。" : "主题色会应用到强调元素和控件。";
                case "language": return l == 2 ? "Interface language" : l == 3 ? "인터페이스 언어" : l == 4 ? "表示言語" : "界面语言";
                case "languageButton": return l == 2 ? "Language" : l == 3 ? "언어" : l == 4 ? "言語" : "语言";
                case "systemLanguage": return l == 2 ? "Follow system" : l == 3 ? "시스템 설정" : l == 4 ? "システム設定" : "跟随系统";
                case "resultWord": return l == 2 ? "results" : l == 3 ? "개 결과" : l == 4 ? "件" : "个结果";
                case "totalWord": return l == 2 ? "total" : l == 3 ? "전체" : l == 4 ? "全" : "共";
                case "refreshing": return l == 2 ? "Refreshing levels…" : l == 3 ? "레벨 새로고침 중…" : l == 4 ? "譜面を更新中…" : "正在刷新谱面…";
                case "empty": return l == 2 ? "No levels match the current filter." : l == 3 ? "조건에 맞는 레벨이 없습니다." : l == 4 ? "条件に一致する譜面がありません。" : "没有符合条件的谱面。";
                case "settingsError": return l == 2 ? "Invalid theme color. Use #RRGGBB." : l == 3 ? "잘못된 테마 색상입니다. #RRGGBB 형식을 사용하세요." : l == 4 ? "テーマカラーが無効です。#RRGGBB を使用してください。" : "主题色格式无效，请使用 #RRGGBB。";
                case "themeApplied": return l == 2 ? "Theme applied to the interface." : l == 3 ? "테마를 인터페이스에 적용했습니다." : l == 4 ? "テーマカラーを適用しました。" : "主题色已应用到整个界面。";
                case "seizureWarning": return l == 2 ? "⚠ Photosensitive seizure warning" : l == 3 ? "⚠ 광과민성 발작 경고" : l == 4 ? "⚠ 光過敏性発作の警告" : "⚠ 光敏感癫痫警告";
                case "difficulty": return l == 2 ? "Difficulty" : l == 3 ? "난이도" : l == 4 ? "難易度" : "难度";
                case "composer": return l == 2 ? "Artist" : l == 3 ? "작곡가" : l == 4 ? "作曲者" : "曲师";
                case "mapper": return l == 2 ? "Mapper" : l == 3 ? "제작자" : l == 4 ? "譜面制作者" : "谱师";
                case "statusReady": return l == 2 ? "Click a card to preview · Enter to play · Ctrl+F to search" : l == 3 ? "카드를 클릭해 미리보기 · Enter 플레이 · Ctrl+F 검색" : l == 4 ? "カードをクリックしてプレビュー · Enter プレイ · Ctrl+F 検索" : "点击试听 · Enter 开始游玩 · Ctrl+F 搜索";
                case "statusEmpty": return l == 2 ? "No levels match the current filter." : l == 3 ? "조건에 맞는 레벨이 없습니다." : l == 4 ? "条件に一致する譜面がありません。" : "没有符合条件的谱面。";
                case "playCount": return l == 2 ? "Plays" : l == 3 ? "플레이 횟수" : l == 4 ? "プレイ回数" : "游玩次数";
                case "loadingIndex": return l == 2 ? "Loading level index…" : l == 3 ? "레벨 목록 불러오는 중…" : l == 4 ? "譜面リストを読み込み中…" : "读取游戏谱面索引…";
                case "themeHexHint": return l == 2 ? "HEX, for example #61B7E8" : l == 3 ? "HEX, 예: #61B7E8" : l == 4 ? "HEX（例: #61B7E8）" : "HEX，例如 #61B7E8";
                case "launcherOpen": return l == 2 ? "Open LFLibrary [F8]" : l == 3 ? "LFLibrary 열기 [F8]" : l == 4 ? "LFLibrary を開く [F8]" : "打开 LFLibrary   [F8]";
                case "workshopTag": return l == 2 ? "Workshop" : l == 3 ? "창작마당" : l == 4 ? "ワークショップ" : "创意工坊";
                case "localTag": return l == 2 ? "Local" : l == 3 ? "로컬" : l == 4 ? "ローカル" : "本地";
                case "folderTag": return l == 2 ? "Folder" : l == 3 ? "폴더" : l == 4 ? "フォルダ" : "文件夹";
                case "loadFailed": return l == 2 ? "Could not start the level: " : l == 3 ? "레벨을 시작하지 못했습니다: " : l == 4 ? "譜面を開始できません: " : "加载失败：";
                case "openFolderFailed": return l == 2 ? "Could not open the folder: " : l == 3 ? "폴더를 열지 못했습니다: " : l == 4 ? "フォルダを開けません: " : "打开文件夹失败：";
                case "refreshFailed": return l == 2 ? "Refresh failed. Check the original interface for details." : l == 3 ? "새로고침에 실패했습니다. 원본 화면에서 오류를 확인하세요." : l == 4 ? "更新に失敗しました。オリジナル画面でエラーを確認してください。" : "刷新失败，请返回原版查看错误。";
                case "statsButton": return l == 2 ? "Records" : l == 3 ? "기록" : l == 4 ? "記録" : "数据记录";
                case "statsTitle": return l == 2 ? "Play records" : l == 3 ? "플레이 기록" : l == 4 ? "プレイ記録" : "数据记录";
                case "statsClears": return l == 2 ? "Clears" : l == 3 ? "클리어 횟수" : l == 4 ? "クリア回数" : "通关次数";
                case "statsDeaths": return l == 2 ? "Deaths" : l == 3 ? "사망 횟수" : l == 4 ? "ミス回数" : "死亡次数";
                case "statsBestAcc": return l == 2 ? "Best accuracy" : l == 3 ? "최고 정확도" : l == 4 ? "最高精度" : "最佳准度";
                case "statsBestJudge": return l == 2 ? "Best judgement" : l == 3 ? "최고 판정" : l == 4 ? "最高判定" : "最佳判定";
                case "close": return l == 2 ? "Close" : l == 3 ? "닫기" : l == 4 ? "閉じる" : "关闭";
                case "playedLabel": return l == 2 ? "Played {0}×" : l == 3 ? "{0}회 플레이" : l == 4 ? "プレイ {0} 回" : "游玩 {0} 次";
                case "judgeNone": return "—";
                case "judgePure": return l == 2 ? "Pure Perfect" : l == 3 ? "퓨어 퍼펙트" : l == 4 ? "ピュアパーフェクト" : "纯完美";
                case "judgePerfect": return l == 2 ? "Perfect" : l == 3 ? "퍼펙트" : l == 4 ? "パーフェクト" : "完美";
                case "judgeClear": return l == 2 ? "Cleared" : l == 3 ? "클리어" : l == 4 ? "クリア" : "通关";
                case "judgeLenient": return l == 2 ? "Lenient" : l == 3 ? "관대" : l == 4 ? "緩め" : "宽判";
                case "judgeNormal": return l == 2 ? "Normal" : l == 3 ? "표준" : l == 4 ? "標準" : "标判";
                case "judgeStrict": return l == 2 ? "Strict" : l == 3 ? "엄격" : l == 4 ? "厳しめ" : "严判";
                case "difficultyAll": return l == 2 ? "All difficulties" : l == 3 ? "모든 난이도" : l == 4 ? "すべての難易度" : "全部难度";
                case "difficultyRange": return l == 2 ? "Difficulty {0} – {1}" : l == 3 ? "난이도 {0} – {1}" : l == 4 ? "難易度 {0} – {1}" : "难度 {0} – {1}";
                case "statsPlaysGame": return l == 2 ? "Plays (game)" : l == 3 ? "플레이 횟수(게임)" : l == 4 ? "プレイ回数(ゲーム)" : "游玩次数（游戏）";
                case "statsClearsMod": return l == 2 ? "Clears (mod)" : l == 3 ? "클리어 횟수(mod)" : l == 4 ? "クリア回数(mod)" : "通关次数（mod）";
                case "statsDeathsMod": return l == 2 ? "Deaths (mod)" : l == 3 ? "사망 횟수(mod)" : l == 4 ? "ミス回数(mod)" : "死亡次数（mod）";
                case "statsMinDeaths": return l == 2 ? "Fewest deaths (game)" : l == 3 ? "최소 사망(게임)" : l == 4 ? "最少ミス(ゲーム)" : "最少死亡（游戏）";
                case "statsBestAccMod": return l == 2 ? "Best X-accuracy (mod)" : l == 3 ? "최고 X정확도(mod)" : l == 4 ? "最高X精度(mod)" : "最佳X准度（mod）";
                case "statsBestJudgeMod": return l == 2 ? "Best judgement (mod)" : l == 3 ? "최고 판정(mod)" : l == 4 ? "最高判定(mod)" : "最佳判定（mod）";
                case "modNotRecorded": return l == 2 ? "Not recorded by mod" : l == 3 ? "mod 기록 없음" : l == 4 ? "mod 未記録" : "mod未记录";
                case "brightnessShort": return l == 2 ? "Bri" : l == 3 ? "밝" : l == 4 ? "明" : "明";
                case "backgroundLabel": return l == 2 ? "Background" : l == 3 ? "배경" : l == 4 ? "背景" : "背景";
                case "wpMountain": return l == 2 ? "Mountains" : l == 3 ? "산" : l == 4 ? "山" : "山景";
                case "wpAbstract": return l == 2 ? "Abstract" : l == 3 ? "추상" : l == 4 ? "抽象" : "抽象";
                case "wpSolid": return l == 2 ? "Solid" : l == 3 ? "단색" : l == 4 ? "単色" : "纯色";
                default: return key;
            }
        }

        public static string Source(int language, LibrarySource source)
        {
            switch (source)
            {
                case LibrarySource.Workshop: return Text(language, "workshop");
                case LibrarySource.Local: return Text(language, "local");
                case LibrarySource.Favorites: return Text(language, "favorites");
                default: return Text(language, "all");
            }
        }
    }
}
