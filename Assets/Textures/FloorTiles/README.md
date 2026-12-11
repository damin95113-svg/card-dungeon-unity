# Floor tiles (바닥 타일)

패턴 4종 × 방 15종을 **마스크 4장 + 셰이더 1개**로 처리합니다. 방 색은 원본 그대로 `felt` / `line` 값을 넣습니다.

| 파일 | 내용 |
|---|---|
| `FloorTile_harlequin_mask.png` | 마름모 2톤 (참고 1·2·4번) |
| `FloorTile_argyle_mask.png` | 마름모 + 금선 + 점선 + 카드 문양 ♠♣♥♦ (참고 3번) |
| `FloorTile_checker_mask.png` | 정사각 체커 (참고 5번) |
| `FloorTile_inset_mask.png` | 마름모 + 안쪽 테두리/계단 링 + 금선 (참고 6번) |
| `FloorTile.shader` | `CardDungeon/FloorTile` (Built-in RP, Standard 조명) |
| `../../Editor/FloorTileImport.cs` | 마스크를 linear(sRGB 끔)·Repeat·mipmap으로 자동 임포트 |
| `FloorTiles_preview_*.png` | 미리보기 (게임에 안 씀, 지워도 됨) |
| `gen_tiles.py~` | 생성 스크립트 (Unity는 `~` 파일 무시). `python gen_tiles.py~ <outdir>` |

## 마스크 채널
- R: 1 = felt, 0 = felt × `_Dark` (두 번째 톤)
- G: 선 (line 색)
- B: 카드 문양 (반대 톤으로 그림)

512px, 512KB 미만 ×4. 방마다 텍스처를 따로 굽지 않으므로 메모리·빌드 용량이 방 수와 상관없고, 색 바꾸기는 머티리얼 값만 바꾸면 됩니다.

## 연결 방법 (Room3D.Materials)
Room3D 메시에 UV가 없어서 셰이더가 **월드 XZ 좌표**로 텍스처를 붙입니다. 그래서 2×1, 2×2 방도 이음매 없이 이어집니다.
`"Forest carpet"` 케이스에서 Standard 대신:

```csharp
var m = new Material(Shader.Find("CardDungeon/FloorTile"));
m.SetTexture("_Mask", Resources.Load<Texture2D>(...)); // 또는 인스펙터 참조로 넘기기
m.SetColor("_Felt", Lin(felt).gamma);          // 원본 felt
m.SetColor("_LineColor", Lin(line).gamma);     // 원본 line (알파는 무시, 세기는 _LineStrength)
m.SetFloat("_TileSize", 2f);                   // 마름모 한 칸 = 1 unit
```

- `Assets/Textures`는 Resources 폴더가 아니라서, `Resources.Load`를 쓰려면 마스크를 `Assets/Resources/FloorTiles/`로 옮기거나 직렬화 필드로 참조하세요. 셰이더는 `Shader.Find`로 찾으려면 빌드에 포함돼야 합니다 (머티리얼 에셋 하나 만들어 두거나 Always Included Shaders에 추가).
- 방 종류별 패턴 배정은 자유. 원본 `FloorDef.pat`(dia/suit/plate/gold)에 맞추면: dia→harlequin, suit→argyle, plate→checker, gold→inset.
- 펜트하우스(#1a1a1e)처럼 아주 어두운 방은 `_Dark`를 0.6~0.7로 올리면 무늬가 더 보입니다.
