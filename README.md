# 크로노 서바이벌 (Chrono Survivors)

15분 동안 몰려오는 적을 버티는 2D 탑다운 서바이버 게임입니다. 적은 Unity DOTS(ECS, Burst, Job System)로, 플레이어와 UI는 MonoBehaviour로 처리하며, 캐릭터마다 시간 정지, 감속, 되감기 능력이 다릅니다.

- 엔진: Unity 6000.3.1f1, URP 2D
- 언어: C#
- 플랫폼: Windows PC
- 1인 개발 (2025.06 ~ 2026.01)

## 주요 구현

- ECS 적 처리: 이동, 적끼리 밀어내기, 충돌과 피해, 자동 조준, 포탑과 적 탄환, 보스를 Burst Job으로 처리
- 공간 해시 격자: 충돌 판정(2유닛)과 밀어내기(1.3유닛)를 같은 칸끼리만 비교
- 렌더 컬링: 카메라 범위 안의 적만 SpriteRenderer 풀에 배정
- 시간 시스템: TimeCoreSystem과 ITimeControllable(옵저버)로 시간 정지와 배율 전달, 되감기용 링 버퍼
- 성능 측정: 실행 파일에 `-benchmark`를 주면 적 수를 늘려 가며 프레임 시간을 CSV로 기록

적 20,000마리에서 평균 프레임 시간 0.37ms (렌더 컬링 전 3.78ms, Windows 빌드 기준)

## 폴더 구조

```
Assets/
  Scripts/
    Core/         게임 흐름, 강화, 영구 성장, 저장, 문자열
    DOTS/         ECS 시스템 (적, 전투, 포탑, 보스, 경험치, 렌더 수집)
    Player/       플레이어, 무기, 탄환 풀
    Abilities/    시간 능력 (정지, 데드아이, 되감기)
    UI/           uGUI 화면 스크립트
    Presentation/ 이펙트, 사운드, 카메라
    Diagnostics/  벤치마크, 스모크 테스트, PerfProbe
    Data/         ScriptableObject 데이터 정의
    Interfaces/   ITimeControllable (시간 정지 통지 인터페이스)
    World/        바닥과 장식 배치
  Editor/         빌드 스크립트, UI 프리팹 생성기
  Prefabs/        적, 경험치 보석, 탄환, 이펙트, UI 화면 프리팹
  Resources/      캐릭터, 강화, 무기, 시간 능력 데이터와 UI 루트, 문자열
Tools/
  ArtGen/         PixelLab 스프라이트 생성과 가공 스크립트 (Python)
  Benchmark/      벤치마크 CSV 그래프 스크립트
```

## 열기 전에: Cainos 에셋 설치

바닥 타일과 장식은 Unity 에셋 스토어의 **Pixel Art Top Down - Basic** (Cainos) 를 사용합니다. 에셋 스토어 라이선스상 저장소에 포함하지 않았으므로, 직접 받아야 바닥이 보입니다.

1. 에셋 스토어에서 Pixel Art Top Down - Basic 을 받아 `Assets/Cainos/` 에 가져오기
2. 바닥 조각 이미지 생성: `python Tools/ArtGen/build_ground.py` (`Assets/Art/Tiles/CainosGroundChunk.png` 생성)

이 에셋이 없어도 컴파일과 실행은 되지만 바닥과 장식이 비어 보입니다.

## 실행과 테스트

- 에디터: `Assets/Scenes/MainScene.unity` 열고 재생
- 빌드: 메뉴 또는 배치 모드에서 `BuildScript.BuildWindowsRelease` (`Builds/Windows/` 에 생성)
- 스모크 테스트: `"Chrono Survivors.exe" -batchmode -nographics -smoketest -savefile <임시 경로>`
- 벤치마크: `"Chrono Survivors.exe" -benchmark [-collision brute] [-culling off] [-separation off] [-extrahitboxes N] [-benchout 파일.csv]`

조작: WASD 이동, 공격은 자동, Q 시간 능력, Esc 일시정지

## 사용 에셋과 라이선스

| 에셋 | 용도 | 라이선스 |
|---|---|---|
| Cainos Pixel Art Top Down - Basic | 바닥 타일, 장식 | Unity 에셋 스토어 (저장소 미포함) |
| Kenney Desert Shooter, Particle, Crosshair Pack | 효과음, 파티클, 조준선 | CC0 (`Assets/ThirdParty/Kenney/LICENSE-Kenney.txt`) |
| Galmuri | 글꼴 | SIL OFL 1.1 (`Assets/Fonts/Galmuri-OFL.txt`) |
| PixelLab | 캐릭터, 적, 아이콘, UI 테두리 생성 후 가공 | 생성물 |

`Tools/ArtGen` 의 생성 스크립트는 PixelLab API 키를 환경 변수 `PIXELLAB_API_KEY` 에서 읽습니다. 키는 저장소에 넣지 않습니다.
