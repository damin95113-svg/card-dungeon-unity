# Toon shading (툰 셰이딩)

프로젝트는 **Built-in RP** (GraphicsSettings에 커스텀 파이프라인 없음). 셰이더는 전부 Built-in 서피스 셰이더입니다.

| 셰이더 | 용도 |
|---|---|
| `CardDungeon/Toon` | 방 벽·문·몰딩 등 (외곽선 없음) |
| `CardDungeon/ToonOutline` | 프롭: 슬롯머신, 칩 더미, 룰렛 테이블, 휠 스탠드 (외곽선 있음) |
| `CardDungeon/ToonFloorTile` | `CardDungeon/FloorTile`의 툰 버전 (속성 동일) |

조명: 빛을 `_Steps`단계(기본 2단)로 끊고, 그림자 쪽은 `_ShadowColor`로 물들이고, 딱 떨어지는 하이라이트(`_Glossiness`가 크기 조절)와 얕은 림 라이트를 넣었습니다. 포인트 라이트·그림자 모두 받습니다.
`_Color` / `_MainTex` / `_Glossiness` / `_Metallic` 이름이 Standard와 같아서 **셰이더만 바꿔도 기존 색·값이 유지**되고, `WheelStandTint`의 `_Color` MaterialPropertyBlock도 그대로 먹힙니다 (`_Metallic`은 무시).

## 연결 (가장 간단한 방법)
스폰한 루트에 한 줄:

```csharp
Toonify.Apply(roomGo, outline: false);   // Room3D.Build 결과: Standard -> Toon, FloorTile -> ToonFloorTile
Toonify.Apply(propGo);                   // Props3D 프롭·WheelStand: Standard -> ToonOutline
```

- 원본 머티리얼은 건드리지 않고 원본마다 클론을 한 번 만들어 공유합니다 (배칭 유지, 이름 유지라 `WheelAccent*` 매칭 그대로).
- 외곽선용으로 메시의 부드러운 노멀을 UV3에 한 번 구워 넣습니다 (`ToonOutlineNormals.Bake`). 그래서 각진 모서리에서 외곽선이 갈라지지 않습니다. 읽기 불가능한 메시(Read/Write 꺼진 임포트 모델)는 건너뛰고 그냥 노멀을 씁니다.
- 직접 바꾸고 싶으면 `Shader.Find("Standard")` 자리에 `Shader.Find("CardDungeon/Toon")` 등을 넣어도 됩니다.

## 빌드
`Shader.Find`로 찾으려면 빌드에 포함돼야 합니다. `Editor/BuildTools.cs`의 Always Included 목록에
`"CardDungeon/Toon", "CardDungeon/ToonOutline", "CardDungeon/ToonFloorTile"`를 추가하세요.

## 조절 팁
- 외곽선 두께: `_OutlineWidth` (월드 단위, 기본 0.035). 색: `_OutlineColor`.
- 더 만화 같게: `_Steps` 2, `_StepSoft` 0.02. 부드럽게: `_Steps` 3, `_StepSoft` 0.2.
- 그림자가 너무 어두우면 `_ShadowColor`를 밝게 (기본은 살짝 보랏빛 그림자).

---

# UTS3 (Unity Toon Shader) — 권장 (2026-12-10)

`Packages/manifest.json`에 `com.unity.toonshader` 0.16.1-preview 추가됨. 셰이더 이름 `Toon/Toon`.
위의 자작 툰(`CardDungeon/Toon*`)은 그대로 두었고, UTS3가 그림자 단계·경계·외곽선 품질이 더 좋아서 이걸 권장합니다.

```csharp
UtsToonify.Apply(propGo);               // 프롭: Standard -> Toon/Toon, 외곽선 켬
UtsToonify.Apply(roomGo, false);        // 벽: 외곽선 끔 (바닥 FloorTile은 건드리지 않음)
```
- 각 머티리얼 자기 색에서 1차/2차 그림자 색(보랏빛 그림자)과 외곽선 색(본색 x0.22)을 만듭니다. 방별 색이 그대로 따라갑니다.
- **빌드 마젠타 방지:** UTS Built-in 패스는 `UTS_RP_BUILTIN` 등 shader_feature 키워드가 필요하고, 빌드는 *머티리얼 에셋이 쓰는* 변형만 남깁니다. 그래서 `UtsToonify`는 `Resources/UtsToonTemplate(_NoOutline).mat`(키워드 켠 에셋)을 복제해서 씁니다. 이 두 파일을 지우면 빌드에서 다시 보라색이 됩니다. 스크래치 빌드에서 확인 (마젠타 0%, 2026-12-10).
- UTS 외곽선은 오브젝트 공간이라 스케일 따라 굵기가 변합니다. `UtsToonify`가 렌더러 스케일로 보정 (`OutlineWorld` = 0.026 월드 단위).
- WheelStandTint의 `_Color` 블록은 Apply 시점에 `_BaseColor` 등으로 복사됩니다. **Apply는 WheelStandTint.Apply 뒤에** 호출하세요. 나중에 종류를 바꾸면 다시 Apply.
- 메시 노멀이 면마다 갈라져 있어서 휠 스탠드 금테 같은 곳은 외곽선이 살짝 끊겨 보입니다.
- 빌드: `Toon/Toon`은 템플릿 머티리얼이 끌고 들어가므로 Always Included 불필요 (넣으면 변형 수천 개로 빌드가 느려짐). `CardDungeon/HaloAdditive`만 Always Included에 추가. 빌드용 복사본에는 `Packages/manifest.json`도 같이 복사해야 합니다 (없으면 경고만 찍고 Standard로 남음, 컴파일 의존성 없음).

# 룰렛방 무드 (`RouletteMood.cs`, `HaloAdditive.shader`)
```csharp
RouletteMood.Apply(room.g3, wheelStandGo); // 휠마다: 방 CellLight x0.5 + 휠 뒤 휠색 후광(가산 쿼드) + 휠색 백라이트
RouletteMood.Enter(); / RouletteMood.Exit(); // 룰렛방 들어갈 때/나갈 때: 키 라이트와 앰비언트 x0.55, 나가면 복구
```
후광 세기 `HaloIntensity`(0.45), 크기 `HaloSize`(5.5), 어둡기 `Dim`(0.55)로 조절. 조명 연결은 3D 맵 스레드 담당.

# 시스루 (캐릭터가 프롭/벽 뒤에 가면 원형 반투명)
`Assets/Shaders/SeeThrough.cginc` + `SeeThrough.cs`. 캐릭터보다 **카메라 쪽에 있는** 픽셀 중 캐릭터 원 안에 든 것만 디더로 비웁니다 (불투명 큐 그대로, 그림자 유지, 최대 8명).
적용된 셰이더: `CardDungeon/Toon`, `CardDungeon/ToonOutline`, UTS3 `Toon/Toon` (본체 + 외곽선). 바닥·Standard는 영향 없음.

```csharp
// 매 프레임 (LateUpdate 등)
SeeThrough.Begin();
SeeThrough.Add(playerBodyCentre, playerHeight * 0.7f);
foreach (var m in mobs) SeeThrough.Add(m.bodyCentre, m.height * 0.7f);   // 몹 크기에 비례
SeeThrough.End();
```
- `SeeThrough.Cut` (기본 0.65) = 원 중심에서 지워지는 픽셀 비율. 0이면 꺼짐. 한 번도 호출 안 하면 효과 없음.
- UTS3는 이 패치 때문에 `Packages/com.unity.toonshader`에 **임베드**되어 있습니다 (PackageCache 대신 이 폴더가 쓰임). 빌드 복사본에는 `Packages/` 폴더 전체를 복사하세요. 패치 위치: `Runtime/Shaders/BuiltIn/UCTS_DoubleShadeWithFeather.cginc`, `UCTS_Outline.cginc` (`SeeThroughClip` 검색).
