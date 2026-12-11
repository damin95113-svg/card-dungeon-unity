# 닫힌 문 (DoorClosed)

방 모델(emerald-four-door-room.glb)에 이미 있는 문짝 두 개를 **닫힌 각도(회전 0)** 로 꺼낸 모델이야. 문틀·크기·색이 방과 완전히 같아. 삼각형 120개.

- `door_closed.obj / .mtl`: 원점 = 문 가운데 바닥, 문 정면이 +Z(방 안쪽). North 벽 기준 방향.
- 재질 이름은 방 모델과 같아: `Dark_walnut`(문틀), `Green_door_panel`(문판, 방 felt 색으로 틴트), `Satin_brass`(손잡이).
- `build_door_closed.py`: 다시 뽑는 스크립트.

## 게임에 넣는 방법 (권장: 새 메시 없이 회전만)
`Room3D.Build`의 `Side()`는 문짝 노드를 `Q(nn)`(90도 열린 회전)으로 붙여. 닫힌 문은 그 자리에 `Quaternion.identity`를 쓰면 이 모델과 똑같이 닫혀.
이 방식이면 방 재질 틴트(문판이 방 색을 따라감)가 그대로 적용되고 추가 메시도 없어서 이게 제일 가벼워.

- 문 닫힘 조건: 전투 중(`lockRoom`) 또는 연결된 방이 잠김(`o.to.locked`).
- 상태가 바뀔 때(방 클리어, 열쇠 사용) 방을 다시 만들거나, 문짝만 별도 GameObject로 만들어 회전을 바꿔.
- 그다음 `CardDungeon.cs`의 창살 그리기 두 줄(빨간 줄 `lockRoom`, 금색 줄 `n.locked`)을 지워. 열쇠 잠금 표시(`DrawLock`)는 남길지 따로 정해.

이 OBJ는 방 조립 밖에서 단독으로 쓸 때(프리팹, 다른 씬)용이야. 이때는 문판 색을 방 색으로 직접 맞춰야 해.
