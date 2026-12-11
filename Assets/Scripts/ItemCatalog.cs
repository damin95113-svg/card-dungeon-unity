using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
namespace CardDungeon
{
    public partial class CardDungeon
    {
        static readonly Equipment[] catalog = {
            new Equipment("톱 마술", "카드가 적중하면 작은 카드 3장으로 분열 (장당 피해 40%), 공격력 +15%", "saw", 3, 0, 1),
            new Equipment("삼지 마술봉", "카드 3갈래 발사, 공격력 -30%, 연사 -15%", "wand3", 1, 0, 1),
            new Equipment("고무공 마술", "카드가 벽에 2회 튕김", "ball", 0, 0, 1),
            new Equipment("마술사의 검", "카드가 적 2명을 관통", "sword", 1, 0, 1),
            new Equipment("추적 마킹", "카드가 가까운 적을 따라감", "target", 0, 0, 1),
            new Equipment("부메랑", "카드가 사거리 끝에서 되돌아오며 관통, 연사 -15%", "boomerang", 1, 0, 1),
            new Equipment("유령 손수건", "카드가 장애물을 통과, 사거리 +20%", "ghost", 1, 0, 1),
            new Equipment("납 아령", "카드 크기 1.8배, 공격력 +60%, 넉백, 연사 -30%, 카드 속도 -25%", "weight", 2, 0, 1),
            new Equipment("마술 다트", "카드 크기 0.6배, 연사 +60%, 공격력 -35%", "dart", 0, 0, 1),
            new Equipment("모자 속 비둘기", "4번 던질 때마다 유도 비둘기 1마리 (공격력 150%), 연사 +10%", "hat", 3, 0, 1),
            new Equipment("거울 마술", "뒤쪽으로도 카드를 던짐, 공격력 -10%", "mirror", 0, 0, 1),
            new Equipment("저글링 공", "주위를 도는 카드 2장 (닿으면 공격력 50%)", "orbit", 2, 0, 1),
            new Equipment("번개 손가락", "적중 시 30% 확률로 근처 적에게 연쇄 (피해 60%)", "lightning", 2, 0, 1),
            new Equipment("불꽃 마술", "적중 시 3초 화상 (초당 공격력 30%)", "flame", 2, 0, 1),
            new Equipment("최면 추", "적중 시 12% 확률로 1초 기절 (보스 제외)", "hypno", 1, 0, 1),
            new Equipment("폭죽", "날아가며 불꽃 자국을 남김 (닿으면 피해 25%)", "firework", 0, 0, 1),
            new Equipment("연막탄", "피격 시 10% 확률로 회피", "smoke", 1, 0, .25f),
            new Equipment("천리안", "층 지도 전체 공개", "eye", 1, 0, 1),
            new Equipment("딜러의 눈", "특수방 위치 표시", "monocle", 0, 0, 1),
            new Equipment("피의 계약", "영혼 드랍 확률 2배", "contract", 0, 0, .25f),
            new Equipment("VIP 배지", "피 드랍 +50%, 상점 가격 -20%", "vip", 1, 0, 1),
            new Equipment("수호 부적", "획득 즉시 푸른영혼 +1", "amulet", 2, 0, .25f),
            new Equipment("셔플", "적 탄 제거, 적 2초 기절", "cups", 0, 2, .25f),
            new Equipment("올인", "피 절반을 써서 방 전체 피해 (공격력×3 + 피×3)", "chips", 2, 3, 1),
            new Equipment("투시 렌즈", "이번 층 지도 전부 공개", "crystal", 0, 3, 1),
            new Equipment("토네이도", "4초 동안 연사 3배", "storm", 1, 3, 1),
            new Equipment("마술 상자", "조준 방향으로 최대 170px 순간이동, 0.6초 무적", "box", 1, 2, .25f),
            new Equipment("탈출 마술", "1.5초 동안 무적", "lock", 2, 4, .25f),
            new Equipment("분신술", "6초 동안 분신이 카드를 함께 던짐", "clone", 3, 4, 1),
            new Equipment("비둘기 쇼", "유도 비둘기 8마리 방출 (마리당 공격력 150%)", "dove", 3, 3, 1),
        };
        static readonly string[] handNames = {"하이 카드", "원 페어", "투 페어", "트리플", "스트레이트", "플러시", "풀하우스", "포카드", "스트레이트 플러시", "로열 스트레이트 플러시", "파이브 카드"};
        static readonly float[] multipliers = {1f, 1.5f, 1.8f, 2.2f, 2.6f, 3f, 3.5f, 4.5f, 6f, 8f, 10f};
    }
}
