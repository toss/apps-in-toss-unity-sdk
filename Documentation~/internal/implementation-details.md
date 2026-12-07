# 구현 지점 색인

"이 동작은 어느 파일에 있나"를 빠르게 찾기 위한 색인입니다. 동작 자체의 설명은 공개 문서에 있고, 여기에는 코드 위치만 둡니다.

> **대상**: SDK 기여자. 빌드가 무엇을 하는지는 [빌드 파이프라인](https://developers-apps-in-toss.toss.im/documentation/unity/build/build-process)을 보세요.

## 빌드

| 관심사 | 구현 지점 |
|--------|-----------|
| 빌드 진입점 | `Editor/AITConvertCore.cs` — `Init`, `DoExport` |
| PlayerSettings 자동 구성과 복원 | `Editor/AITBuildInitializer.cs` |
| 빌드 전 설정 검증 | `Editor/AITBuildValidator.cs` |
| 에러 코드와 사용자 안내 문구 | `Editor/AITExportErrorCatalog.cs` |
| WebGL 산출물 복사 | `Editor/Package/WebGLBuildCopier.cs` |
| PlayerPrefs 영속화 플레이스홀더 치환·실효값 계산 | `Editor/Package/WebGLBuildCopier.cs` — `%AIT_PLAYERPREFS_PERSISTENCE%` 치환, `EffectivePlayerPrefsPersistence()`. 동작 설명은 [PlayerPrefs 영속화](https://developers-apps-in-toss.toss.im/documentation/unity/add-features/playerprefs) |
| vite·ait 빌드 실행 | `Editor/Package/GraniteBuildRunner.cs` |
| 플레이스홀더 치환과 사용자 파일 병합 | `Editor/Package/BuildConfigMerger.cs` |
| 설치 스킵 마커 | `Editor/Package/PnpmInstallStateMarker.cs` |
| 도메인 리로드 후 복원 | `Editor/AITBuildSession.cs`, `Editor/AITBuildSessionRecovery.cs` |

## WebGL 템플릿

SDK의 `WebGLTemplates/AITTemplate/`이 원본이고, `Editor/AITTemplateManager.cs`가 프로젝트의 `Assets/WebGLTemplates/`로 복사합니다. `AITBuildInitializer`가 `PlayerSettings.WebGL.template`을 `PROJECT:AITTemplate`으로 지정합니다.

사용자가 편집하는 영역과 마커 계약은 [빌드 커스터마이징](https://developers-apps-in-toss.toss.im/documentation/unity/build/build-customization)에 있습니다.

## 내장 Node.js

`Editor/AITNodeJSDownloader.cs`가 단일 출처입니다. 시스템 설치를 쓰지 않고 항상 내장 바이너리를 내려받아 씁니다.

| 항목 | 위치 |
|------|------|
| 버전 | `NODE_VERSION` 상수 |
| SHA256 체크섬 | 같은 파일 상단, 출처 주석 포함 |
| 재시도 횟수 | `MAX_DOWNLOAD_RETRIES` 상수 |
| 설치 경로 | macOS·Linux `~/.ait-unity-sdk/nodejs/v<버전>/<플랫폼>/`, Windows `%LOCALAPPDATA%\ait-unity-sdk\nodejs\v<버전>\<플랫폼>\` |

다운로드 소스는 세 곳을 순서대로 시도합니다.

```text
1. https://nodejs.org           (공식)
2. https://cdn.npmmirror.com
3. https://repo.huaweicloud.com
```

패키지 매니저는 pnpm이고, 버전 핀의 단일 출처는 `.github/sdk-versions.json`입니다. `Editor/AITPackageManagerHelper.cs`의 `PNPM_VERSION`과 `package.json`들의 `packageManager`는 `.github/scripts/sdk-update/sync-sdk-versions.cjs apply`가 이 파일에서 써 넣는 값입니다. 동기화 규칙은 CLAUDE.md의 "버전 핀 동기화"를 참조하세요.

## 설정 저장소

설정은 `Assets/AppsInToss/Editor/AITConfig.asset`(ScriptableObject)에 저장됩니다. 필드 정의와 기본값은 `Editor/AITEditorScriptObject.cs`, 편집 UI는 `Editor/AITConfigurationWindow*.cs`에 있습니다.

배포 키는 프로젝트 파일에 저장하지 않습니다. `AIT > Set Deploy Key (배포 키 설정)`(`Editor/Menu/AITDeployKeyWindow.cs`)가 키를 표준 입력으로 `pnpm exec ait token add <프로필>`에 넘겨 ait CLI 자격 증명(홈 디렉터리)에 저장하고, 에디터는 프로필 이름만 EditorPrefs(`AppsInToss.DeployProfile`)에 둡니다. 로직은 `Editor/Menu/AITDeployKeyStore.cs`, 표준 입력 전달은 `AITPlatformHelper.ExecuteCommand`의 `stdinInput` 인자입니다. 과거 `Assets/AppsInToss/Editor/AITCredentials.asset`에 있던 키는 `Editor/Menu/AITLegacyCredentialsMigration.cs`가 프로필로 옮기고, `AITCredentials` 클래스는 이 마이그레이션용으로만 남아 있습니다. `Editor/AITGitGuard.cs`는 레거시 에셋이 커밋되지 않도록 계속 감시합니다.

> **참고**: 필수 입력은 앱 ID 하나입니다. 검증 규칙은 `Editor/AITBuildValidator.cs`가 단일 출처이며, 사용자 관점 설명은 [FAQ](https://developers-apps-in-toss.toss.im/documentation/unity/first-steps/faq)에 있습니다.

devtools(`@apps-in-toss/devtools`) 설정은 빌드 프로필이 아니라 `AITConfig.asset`의 `AITDevtoolsSettings` 필드입니다. 활성화 게이트와 Vite 환경 변수 주입은 `Editor/Menu/DevtoolsSupport.cs`(`ShouldEnable`, `AddEnvVars`)가 단일 출처입니다.

## 배포

`Editor/Menu/AITDeployManager.cs`가 `AIT/Deploy for Online Test` / `AIT/Deploy Release Candidate` 두 메뉴를 공통 메서드 `RunDeploy(DeployKind kind)`로 처리합니다. `DeployKind` enum(`Test`/`Production`)이 `cleanBuild` 여부와 `-m/--memo` 접두사(`[Test]`/`[Production]`)를 결정합니다 — 그 외 빌드 프로필(`productionProfile`)과 `ait deploy --profile <프로필>` 호출 자체는 두 종류가 동일합니다. 선택한 프로필에 저장된 키가 없으면 `EnsureDeployProfile`이 안내 다이얼로그로 키 설정 창을 열 수 있게 하고 배포를 중단합니다.

`ait deploy`는 kind와 무관하게 항상 콘솔 QR 테스트 환경(`intoss-private://`)에 배포합니다. 실제 심사·출시는 이 CLI가 아니라 배포 완료 후 콘솔 UI에서 이뤄지는 별도 액션입니다.

배포 성공 시 뜨는 `DeploySuccessWindow`는 두 kind 모두 QR + URL을 보여주고, `Production`일 때만 "콘솔 열기" 버튼(콘솔 베이스 URL로 이동 — deploymentId 딥링크는 콘솔 라우트 미확인 상태라 후속 과제)을 추가로 표시합니다.

## Local Debug 라이브 리로드

`AIT/Local Debug/Rebuild & Reload Browser`는 WebGL을 다시 빌드한 뒤 `Editor/Menu/AITDevReload.cs`가 `ait-build/.ait-reload` 신호 파일을 갱신합니다. `BuildConfig~/vite.config.ts`의 `aitRebuildReloadPlugin`이 이 파일을 감시해 연결된 브라우저 탭을 새로 고칩니다(파일 이름은 양쪽이 일치해야 합니다). `AIT/Local Debug/Auto Rebuild on Save`(기본 꺼짐, EditorPrefs `AppsInToss.AutoRebuildOnSave`)를 켜면 `Editor/Menu/AITAutoRebuild.cs`의 AssetPostprocessor가 에셋 저장을 감지해 3초 디바운스, 10초 쿨다운으로 같은 재빌드를 호출합니다. 메뉴 진입점은 `Editor/AppsInTossMenu.cs`와 `AppsInTossMenu.DevServer.cs`입니다.

과거 있었던 `AIT/Production Server`(로컬 서버 + 샌드박스 앱 연동)는 3.0.0부터 샌드박스 앱 연동이 불가능해지면서 제거되었습니다. 로컬 서버는 이제 Local Debug(devtools mock, 내부적으로는 여전히 `ServerType.Dev` 단일 값) 하나뿐이며, `Editor/AITServerStateManager.cs`의 서버 상태 관리도 단일 서버 기준으로 단순화되어 있습니다.

## 런타임

| 관심사 | 구현 지점 |
|--------|-----------|
| jslib 브릿지 인프라와 예외 | `Runtime/SDK/AITCore.cs` |
| SDK 이벤트 로깅 | `Runtime/Helpers/AIT.PerformanceLogger.cs` |
| 포그라운드·백그라운드 전환 | `Runtime/Helpers/AIT.VisibilityHelper.cs` |
| 배너 광고 | `Runtime/Helpers/AIT.BannerAd.cs`, `AITBannerAdView.cs` |
| Sentry 태그·컨텍스트 | `Runtime/Sentry/AITSentryIntegration.cs`. release 이름은 빌드 번호를 알면 `apps-in-toss.unity@X.Y.Z+N`, 모르면 `@X.Y.Z`이고 번호는 태그 `ait.sdk_revision`에도 담깁니다 |
| Sentry 화면·노출·클릭 추적 | `Runtime/Sentry/AITSentryAnalytics.cs` |
| IL2CPP 스트리핑 방지 | `Runtime/Sentry/link.xml` |
| PlayerPrefs 영속화(IDBFS syncfs 미러링) | `WebGLTemplates/AITTemplate/Runtime/ait-playerprefs.js`. 동작 설명은 [PlayerPrefs 영속화](https://developers-apps-in-toss.toss.im/documentation/unity/add-features/playerprefs) |
| PlayerPrefs 레거시 origin 마이그레이션 어댑터 | `ait-playerprefs.js` — 아래 "PlayerPrefs 레거시 origin 마이그레이션" 절 |

## SDK 버전 정책과 업데이트 권장

`sdk-policy.json`을 `Editor/AITDeprecationChecker.cs`가 main 브랜치에서 fetch해 한 번 캐시합니다. 필드는 다음과 같습니다.

| 필드 | 동작 |
|------|------|
| `minVersion` | 미만이면 지원 종료. 빌드·배포 메뉴를 막고 시작 팝업을 반복합니다(`IsDeprecated`, `ShowDeprecationDialogPersistent`). |
| `recommendedVersion` | 최소 버전 이상, 이 값 미만이면 업데이트 권장 대상입니다. |
| `deniedVersions` | 에디터는 읽지 않습니다. Release·Beta Release·SDK Update 워크플로가 읽어 목록에 든 버전을 내지 않습니다. |
| `enforceRecommendedVersion` | `true`면 권장 대상의 빌드·배포를 차단합니다. 필드가 없거나 파싱·조회에 실패하면 `false`(fail-open)이고, `minVersion`을 읽지 못한 정책에서도 켜지지 않습니다. `schemaVersion`은 1을 유지합니다. |

`minVersion`, `recommendedVersion`, `deniedVersions`는 `X.Y.Z`와 `X.Y.Z+N` 두 형식을 받습니다. `X.Y.Z`는 그 버전의 모든 빌드를, `X.Y.Z+N`은 그 빌드만 가리킵니다. 빌드 번호를 알 수 없는 설치는 0으로 보므로 어떤 `+N`보다 낮습니다. 업데이트 확인은 계속 별칭 태그 `release/vX.Y.Z`를 대상으로 합니다.

판단은 `EvaluateRecommendation(current, min, recommended, enforce)`가 `RecommendationLevel`(`None`/`Warn`/`Block`)로 정합니다. 최소 버전 미만은 `None`이라 기존 지원 종료 경로가 처리합니다.

| 지점 | Warn | Block |
|------|------|-------|
| 에디터 시작 팝업 (`ShowRecommendationDialogOncePerSession`) | 에디터 세션당 1회 | 같음. 문구만 차단을 알립니다. |
| 빌드·배포 메뉴와 Local Debug Start·Restart 메뉴 6곳, 그리고 `AITSettingsHelper` 빌드 버튼 2곳 (`BlockIfDeprecated` → `BlockIfRecommendationGate`) | 호출마다 "업데이트/그래도 진행" | 호출마다 차단 다이얼로그 후 중단. `_upgradeInProgress`여도 유지 |
| 설정 창 배너 (`DrawDeprecationBanner`) | `MessageType.Warning` | `MessageType.Error` |
| batch 모드 | 경고 로그만 남기고 통과 | 에러 로그를 남기고 중단 |

- **세션 1회 보장** — 정적 생성자(`[InitializeOnLoad]`)는 도메인 리로드와 스크립트 재컴파일마다 `delayCall`로 `OnEditorReady`를 부릅니다. 그래서 `SessionState` 키(`RECOMMENDATION_SESSION_KEY`)로 막습니다. `SessionState`는 리로드를 넘어 유지되고 에디터를 끄면 사라집니다. 유효한 업그레이드 태그가 없으면 키를 남기지 않고 다음 기회에 다시 시도합니다.
- **다운그레이드 금지** — `UpgradeToLatest`는 태그 조회에 실패하면 `FALLBACK_UPGRADE_TAG`(v2.4.1)로 갑니다. 권장 경로는 `IsRecommendationTarget`이 `false`면 업데이트 버튼을 내지 않고 `UpgradeToLatest`도 부르지 않습니다. 이때 Warn은 경고 로그 후 통과, Block은 수동 업데이트를 안내하는 확인 다이얼로그 후 중단합니다.
- **CI와 batch** — CI 빌드(`E2EBuildRunner`, `AITBatchBuild`)는 메뉴 메서드를 거치지 않고 `AITConvertCore.DoExport`를 직접 부르므로 이 게이트를 지나지 않습니다. 메뉴를 batch로 부르더라도 대화나 `UpgradeToLatest` 없이 로그로만 처리합니다. Warn 로그는 경고라 CI 실패로 이어지지 않습니다.
- **설정 창 배너** — `OnGUI`에서 네트워크나 프로세스를 새로 부르지 않습니다. 태그가 아직 조회되지 않았으면 `delayCall`에서 한 번만 조회하고 다시 그립니다. 업데이트 버튼은 유효 태그가 확인된 뒤에만 보입니다.
- **차단 스위치의 도달 범위** — 이 코드가 든 태그만 영향을 받습니다. `enforceRecommendedVersion`을 `true`로 바꾸면 `recommendedVersion` 미만 중 이 코드가 든 태그(현재는 3.0.x)가 재릴리즈 없이 차단됩니다. 이 코드가 없는 2.x 태그와 `release/v3.0.1-beta.*` 태그는 그대로입니다. 되돌리려면 `false`로 되돌리면 됩니다(에디터를 다시 켜면 반영).
- **문구** — `BuildRecommendationMessage`(Warn)와 `BuildBlockMessage`(Block)는 순수 함수입니다. 3.0.x에는 두 문구 모두 `AIT.MigrationGetOriginStorage()` 안내가 붙고, Block 문구에는 "계속 진행" 표현을 넣지 않습니다.
- **`AIT.MigrationGetOriginStorage()` 확인 결과** — Android 에뮬레이터(WebView 134)에서 3.0.5 번들을 한 번 연 뒤 3.9 번들로 호출해 JS와 C# 모두 성공했습니다. 복합 keyPath도 역직렬화됩니다. IndexedDB 11.5MB까지 약 1~2.5초였고, 그보다 큰 덤프와 iOS는 확인하지 못했습니다. web-framework의 대기 시간은 60초 고정이라 C#의 `timeoutMs=0`이어도 60초에 실패합니다. 콘솔 QR 같은 비공개 환경에서 그 기기로 3.0.x 번들을 연 적이 없으면 이전 origin 페이지가 403을 돌려주고, 호스트가 HTTP 오류를 바로 전달하지 않아 호출이 60초 뒤 타임아웃으로 끝납니다. 이 타임아웃을 SDK 결함으로 보지 말고 먼저 3.0.x 번들을 연 적이 있는지 확인합니다.

## PlayerPrefs 레거시 origin 마이그레이션

`WebGLTemplates/AITTemplate/Runtime/ait-playerprefs.js`의 어댑터입니다.

- **진입점 심볼** — `resolveLegacySource()`, `getPlatformLegacySource()`, `normalizeLegacyCandidates()`, `applyLegacyFiles()`, `tryLegacyImport()`, `__AIT_PP_LEGACY_SOURCE__` 오버라이드 훅, `state.legacyImport`/`legacyBackend`/`legacyBytes`/`legacyMs`.
- **창 판정·유지** — 마이그레이션 창 판정은 `snapshotHasScopedFile()`(매니페스트 부재 + "PlayerPrefs 0건 매니페스트"), 창 유지는 `pushScoped()`의 `remoteHasScoped` 가드(빈 매니페스트 생성 금지), 임포트 크기 상한은 `LEGACY_MAX_BYTES`/`LEGACY_MAX_B64_CHARS`.
- **심을 위치 관측** — 심을 위치(앱 디렉터리)는 추측하지 않습니다. Unity는 IDBFS를 `/idbfs` 자체에 마운트하므로(`prejs/IdbFs.js`의 `FS.mount(IDBFS, ..., '/idbfs')`) `mount.mountpoint`는 앱 디렉터리가 아니며, `/idbfs/<hash>`는 네이티브가 `main()` 안에서 만듭니다. `<hash>`는 빌드가 서비스되는 URL에서 유도돼 origin이 바뀌면 값이 달라지므로, 옛 경로를 그대로 심거나 로컬에 남은 유일한 `/idbfs/<hash>` 후보를 현재 앱 디렉터리로 간주해도(옛 `resolveAppDir()`, 삭제됨) 좌초 경로에 심게 됩니다. 지금은 `tryLegacyImport()`가 후보를 park만 하고(`armAppDirWatch()` → `legacyImport: 'deferred'`), 실제 심기는 관측 시점의 `tryPlantAt()`이 `pickLegacyTarget()`으로 리매핑해 수행합니다. 감시 해제는 `disarmAppDirWatch()` 단일 진입점이며 세 곳에서 불립니다 — `tryPlantAt()` 진입 즉시(성패 무관 1회성), 훅 예외 시, `pushScoped()` 성공 후 scoped 파일이 실렸을 때.
- **installNodeOpsHook 계약 3가지** — 관측 공급자는 `installNodeOpsHook()`으로, 마운트 루트 `node_ops`를 클론해 `lookup`/`mknod`를 감쌉니다. `lookup`은 미스에서만 불리므로(`FS.lookupNode`가 nameTable 히트를 먼저 소비 — `library_fs.js:225-244`, `:614-616` / `MEMFS.node_ops.lookup`은 무조건 ENOENT throw — `library_memfs.js:183-185`) 라이브 데이터 덮어쓰기가 구조적으로 불가능합니다. 계약: ① 훅 설치는 `armAppDirWatch()` 안에서만(레거시 소스가 없는 부팅에서는 엔진 객체를 참조 동일성까지 무변경 — 테스트 W10) ② `node_ops`는 절대 in-place 수정 금지(전역 공유 테이블 오염 — W7) ③ `armAppDirWatch()`는 반드시 부트 게이트 `finish()` 이전(W9).
- **방어선·상한** — warm boot 대비 depth-1 디렉터리 backfill(디렉터리 단위로 실패 격리 — 한 곳의 실패가 앱 디렉터리 관측을 죽이지 않게, 테스트 W18), 자기 FS 트래픽 재진입 가드(`inSelfFs`), 후보 mode는 `isFileMode()`로 정규 파일만 통과(`storeLocalEntry`가 그 외 타입을 `node type not supported`로 거부하는데 그 실패는 심는 시점에야 드러나 관측 기회를 태운다 — W17), 심기 성공 뒤의 뒤처리(로그/승격 push 예약)는 별도 try로 감싸 노드 반환을 보장(예외가 새면 호출부 catch가 원본 ENOENT로 위임해 Unity의 다음 `FS.mknod`가 EEXIST로 죽는다 — `library_fs.js:618-634`, W16), 감시 창 상한 `LEGACY_WATCH_MS`(`window.__AIT_PLAYERPREFS.legacyWatchMs`로 조정, 만료 시 `legacyImport: 'expired'`), 심은 경로는 `status().legacyAppDir`로 관측. `REQUIRED_IDBFS_FNS`에는 `lookup`을 넣지 않습니다(그 셀프체크 실패는 레이어 전체를 vanilla로 떨구므로, 훅 셀프체크 실패는 `skip-no-watcher`로만 후퇴합니다).
- **참고 실측** — `FS.mkdir`는 `node_ops.mkdir`가 아니라 `FS.mknod` → `parent.node_ops.mknod`만 거치고(`library_fs.js:641-648`, `:618-634`), `MEMFS.ops_table.dir.node`에는 `mkdir` 키가 없어 `IdbFs.js:75`의 `mkdir` 오버라이드는 호출부 0건의 죽은 코드입니다 — 디렉터리 생성 단독으로는 persist도 발생하지 않습니다. 플랫폼 seam(`getPlatformLegacySource()`)은 구현 없는 stub입니다. 3.0.x origin에서 3.1+로 옮기는 데이터 이전은 SDK가 자동으로 하지 않고, 개발사가 `AIT.MigrationGetOriginStorage()`로 직접 합니다.

## 관련 문서

- [빌드 파이프라인](https://developers-apps-in-toss.toss.im/documentation/unity/build/build-process) — 빌드 단계와 에러 코드
- [빌드 프로필](https://developers-apps-in-toss.toss.im/documentation/unity/build/build-profiles) — 프로필별 설정과 환경 변수 오버라이드
- [프로젝트 구조](project-structure.md) — 디렉터리 전체 지도
- [기여 가이드](../Contributing.md) — 개발 환경 설정
