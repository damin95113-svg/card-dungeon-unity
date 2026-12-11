# 블랙잭 테이블 (BlackjackTable)

`bj` 장애물(5x2칸, 2층 블랙잭 라운지·5층)을 2D 바닥 그림 대신 3D 반달 테이블로. 삼각형 1.7k.
생성 스크립트: `Documents\다민\props\blackjack-table\build_blackjack_table.py` (다시 뽑고 이 폴더와 `Resources/Props/BlackjackTable`에 obj/mtl/png 복사).

- 원점 = 5x2 사각형 가운데 바닥. 딜러(평평한) 쪽이 북(+Z), 둥근 플레이어 쪽이 남(카메라 쪽). 회전 필요 없음. 높이 1.25 (슬롯머신 2.15, 칩 1.1).
- 재질: Felt(텍스처 bj_felt.png: 베팅 박스·인슈어런스 금색 호·카드), Mahogany, Leather(검은 팔걸이·받침), Brass(컵홀더), Chrome(칩 트레이), Chip*, ShoeRed.
- 유니티 OBJ 가져오기는 map_Kd가 있으면 모든 재질 색을 지우고 그 텍스처를 다 붙임. 그래서 .mtl엔 map_Kd가 없고 `Editor/BlackjackTableImport.cs`가 Felt에만 텍스처를 붙임 (`GetVersion` 올리면 다시 가져옴).

## 게임에 넣는 방법 (3D 맵 스레드)
1. `CardDungeon.cs` DrawObs: `if (o.k is "slot" or "chips" or "roul" or "bigwheel" or "bj") return;`
2. `Billboards.cs` BuildProps의 `case "chips"` 아래:
```csharp
case "bj": { var g = Object.Instantiate(Resources.Load<GameObject>("Props/BlackjackTable/blackjack_table")); g.transform.position = new Vector3((o.x + o.w / 2) / 40f, 0, -(o.y + o.h / 2) / 40f); g.transform.localScale = Vector3.one * Mathf.Min(o.w / 200f, o.h / 80f); Prop(g); Props3D.Glow(g.transform, new Vector3(0, 2.2f, 0), 4.5f, .6f); break; } // half-moon table, dealer side north
```
충돌은 그대로(사각형). `dealer`(3x2 딜러 테이블)는 아직 2D.
