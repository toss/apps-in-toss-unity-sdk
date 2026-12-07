# AI 에이전트·CI용 빌드 안내

Unity 에디터 GUI 없이 batchmode로 `.ait`를 만드는 방법입니다. 사람이 읽는 시작 가이드는 [포털](https://developers-apps-in-toss.toss.im/documentation/unity)이 정본입니다.

## 빌드 실행

진입점은 `AppsInToss.Editor.AITBatchBuild.Build`입니다.

```bash
Unity -batchmode -nographics \
  -projectPath <프로젝트> \
  -buildTarget WebGL \
  -executeMethod AppsInToss.Editor.AITBatchBuild.Build \
  -logFile <로그 파일>
```

- `-buildTarget WebGL`은 필수입니다. batchmode에서 활성 타깃이 WebGL이 아니면 `BUILD_TARGET_NOT_WEBGL`로 바로 실패합니다.
- 진입점이 직접 종료하므로 `-quit`는 필요 없습니다. 이 저장소의 CI 스크립트는 `-quit`를 함께 줍니다.
- `-aitCleanBuild`를 주면 클린 빌드, 생략하면 증분 빌드입니다.
- `-aitResultPath <경로>`로 결과 파일 위치를 바꿉니다. 상대 경로는 프로젝트 루트 기준입니다.
- 빌드 프로필은 AIT 설정의 Production 프로필이고, `AIT_COMPRESSION_FORMAT` 같은 환경 변수 오버라이드는 기존 빌드와 같이 적용됩니다.

## 결과 JSON

기본 위치는 `<프로젝트>/ait-build/ait-build-result.json`입니다. 시작할 때 이전 결과 파일을 지우므로, 종료 후 파일이 없으면 Unity가 진입점 도중에 죽은 것입니다. 소비자는 종료 코드보다 이 JSON을 기준으로 판정하세요.

| 필드 | 설명 |
|------|------|
| `schemaVersion` | 스키마 버전(현재 1) |
| `success` | 성공 여부 |
| `aitPath` | 만들어진 `.ait`의 프로젝트 루트 기준 상대 경로(`/` 구분). 실패하면 빈 문자열 |
| `sizeBytes` | `.ait` 크기(바이트). 실패하면 0 |
| `errorCode` | `AITConvertCore.AITExportError` 이름(예: `BUILD_WEBGL_FAILED`, `AIT_FILE_MISSING`)이나 `BUILD_TARGET_NOT_WEBGL`, `RESULT_WRITE_FAILED`. 성공하면 빈 문자열 |
| `error` | 실패 원인 설명. 성공하면 빈 문자열 |
| `durationMs` | 진입점 시작부터 종료 직전까지 걸린 시간(밀리초) |
| `sdkVersion` | 빌드에 쓴 SDK 패키지 버전 |

종료 코드는 성공 0, 실패 1입니다. 결과 JSON을 쓰지 못하면 빌드가 끝났어도 실패로 처리합니다. Editor GUI에서 부르면 종료하지 않고 로그와 JSON만 남깁니다.

## .ait 위치

`<프로젝트>/ait-build/` 최상위의 `.ait`를 먼저 찾고, 없으면 `<프로젝트>/ait-build/dist/` 최상위에서 찾습니다. 여러 개면 가장 최근에 쓴 파일을 고릅니다. 결과 JSON의 `aitPath`가 그 경로입니다.

## 알아 둘 점

- 같은 프로젝트에 Unity 인스턴스를 동시에 띄우지 마세요. 프로젝트는 한 번에 하나의 Unity만 열 수 있습니다. 병렬로 돌리려면 프로젝트 사본을 따로 두세요.
- Unity 로그에는 정상 기동 중에도 라이선스 관련 문구(예: `Access token is unavailable`)가 섞입니다. 이 문구만으로 라이선스 실패로 판단하지 말고 `error CS` 컴파일 오류와 결과 JSON을 먼저 확인하세요.

## 배포

`AITBatchBuild`는 자격증명과 배포를 다루지 않습니다. 배포는 `ait` CLI(`@apps-in-toss/cli`)로 따로 합니다. Deploy Key는 한 번만 저장해 두면 명령줄 인자로 넘기지 않아도 됩니다.

```bash
ait token add [프로필]   # Deploy Key를 프롬프트로 입력받아 저장. 프로필을 생략하면 default
ait deploy [--profile <프로필>] [--location <.ait 경로>]
```

- `ait deploy`는 Deploy Key를 이 순서로 찾습니다: 저장된 프로필 토큰, `--api-key`, `AIT_API_KEY` 환경변수(CLI 3.12.1 이상), 대화형 프롬프트. 프로필은 `--profile`이고 생략하면 `default`입니다.
- `--location`을 생략하면 현재 디렉터리 기준 패키지 루트의 `.ait`를 씁니다. 에디터의 배포 메뉴는 `ait-build/`에서 `pnpm exec ait deploy`를 실행합니다.
- `--api-key <키>`로 넘기면 키가 셸 기록과 프로세스 목록에 남습니다. 저장하지 않고 넘겨야 하면(CI 등) `AIT_API_KEY` 환경변수를 쓰세요. 에디터는 `AIT > Set Deploy Key (배포 키 설정)`로 입력한 키를 `ait token add <프로필>`에 표준 입력으로 넘겨 저장하고, 배포 메뉴는 `ait deploy --profile <프로필>`로 그 토큰을 읽습니다.

## 범위 밖

`AIT.*` API 목록은 이 문서에 없습니다. 생성기가 만든 색인을 쓰세요.
