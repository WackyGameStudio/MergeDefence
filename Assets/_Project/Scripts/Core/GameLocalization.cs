using System;

namespace MergeDefence.Core
{
    public enum GameLanguage
    {
        Korean = 0,
        English = 1
    }

    /// <summary>
    /// Pure-C# bilingual (Korean / English) localization dictionary and state notifier.
    /// </summary>
    public static class GameLocalization
    {
        public static GameLanguage Current { get; private set; } = GameLanguage.Korean;
        public static bool IsKorean => Current == GameLanguage.Korean;

        public static event Action<GameLanguage> OnLanguageChanged;

        public static void SetLanguage(GameLanguage language)
        {
            if (Current == language) return;
            Current = language;
            OnLanguageChanged?.Invoke(Current);
        }

        public static void ToggleLanguage()
        {
            SetLanguage(Current == GameLanguage.Korean ? GameLanguage.English : GameLanguage.Korean);
        }

        public static string L(string ko, string en)
        {
            return Current == GameLanguage.Korean ? ko : en;
        }

        public static string GetTowerName(TowerType type)
        {
            if (Current == GameLanguage.English)
            {
                switch (type)
                {
                    case TowerType.Dart: return "DART";
                    case TowerType.Bomb: return "BOMB";
                    case TowerType.Ice: return "ICE";
                    case TowerType.Lightning: return "BOLT";
                    case TowerType.Joker: return "JOKER";
                    default: return type.ToString().ToUpper();
                }
            }

            switch (type)
            {
                case TowerType.Dart: return "다트";
                case TowerType.Bomb: return "폭탄";
                case TowerType.Ice: return "얼음";
                case TowerType.Lightning: return "번개";
                case TowerType.Joker: return "조커";
                default: return type.ToString();
            }
        }

        public static string GetTowerTitle(TowerType type)
        {
            return Current == GameLanguage.Korean
                ? $"{GetTowerName(type)} 타워"
                : $"{type.ToString().ToUpper()} TOWER";
        }

        public static string GetTowerRoleTag(TowerType type)
        {
            if (Current == GameLanguage.English)
            {
                return TowerSkillDatabase.GetTowerRoleTag(type);
            }

            switch (type)
            {
                case TowerType.Dart: return "빠른 연사";
                case TowerType.Bomb: return "광역 · 장갑";
                case TowerType.Ice: return "감속 제어";
                case TowerType.Lightning: return "연쇄 전격";
                case TowerType.Joker: return "만능 · 버프";
                default: return "타워";
            }
        }

        public static string GetSkillName(TowerType type, int slotIdx)
        {
            TowerSkillDefinition def = TowerSkillDatabase.GetSkill(type, slotIdx);
            if (Current == GameLanguage.English)
            {
                return def.Name;
            }

            switch (type)
            {
                case TowerType.Dart:
                    return slotIdx == 0 ? "연속 사격" : (slotIdx == 1 ? "관통 저격" : "팬텀 일제사격");
                case TowerType.Bomb:
                    return slotIdx == 0 ? "집속 폭격" : (slotIdx == 1 ? "장갑 파쇄" : "오메가 핵폭발");
                case TowerType.Ice:
                    return slotIdx == 0 ? "서리 파동" : (slotIdx == 1 ? "절대 영도" : "빙하기 종말");
                case TowerType.Lightning:
                    return slotIdx == 0 ? "갈래 전격" : (slotIdx == 1 ? "과충전 쇄도" : "천벌 낙뢰");
                case TowerType.Joker:
                    return slotIdx == 0 ? "행운 코인" : (slotIdx == 1 ? "와일드 룰렛" : "그랜드 잭팟");
                default:
                    return def.Name;
            }
        }

        public static string GetSkillDescription(TowerType type, int slotIdx)
        {
            TowerSkillDefinition def = TowerSkillDatabase.GetSkill(type, slotIdx);
            if (Current == GameLanguage.English)
            {
                return def.ShortDescription;
            }

            switch (type)
            {
                case TowerType.Dart:
                    if (slotIdx == 0) return "빠른 다트 4발 연사 (피해 1.45배)";
                    if (slotIdx == 1) return "방어 무시 6.0배 저격 (체력 35% 이하 적 피해 +40%)";
                    return "방어 무시 다트 12발 (1.95배) + 공속 +30% (3.5초)";
                case TowerType.Bomb:
                    if (slotIdx == 0) return "2.0배 강폭탄 + 작은 폭탄 3발 추가 폭발 (0.85배)";
                    if (slotIdx == 1) return "최강 적 5.6배 폭격 + 받는 피해 +25% (5초)";
                    return "초대형 핵폭발 (5.6배) + 받는 피해 +25% (5초)";
                case TowerType.Ice:
                    if (slotIdx == 0) return "냉기 파동 (1.7배) + 58% 감속 (3.2초)";
                    if (slotIdx == 1) return "92% 동결 폭발 (2.9배) + 받는 피해 +20% (4초)";
                    return "맵 전체 빙하 폭격 (2.6배) + 65% 감속 · 받는 피해 +15% (4초)";
                case TowerType.Lightning:
                    if (slotIdx == 0) return "최대 3명 추가 연쇄 번개 (피해 2.0배)";
                    if (slotIdx == 1) return "자신 +70% · 주변 +25% 가속 (4.5초) + 1.6배 충격파";
                    return "체력 높은 적 6기 5.2배 낙뢰 + 주변 범위 피해";
                case TowerType.Joker:
                    if (slotIdx == 0) return "즉시 +16 SP (레벨당 +5 SP) 획득";
                    if (slotIdx == 1) return "고화력 폭탄(2.6배)·75% 동결·6연쇄 번개 랜덤 발동";
                    return "주변 타워 공속 +55% (5초) + 55 SP(+8/Lv) · 2.6배 범위 피해";
                default:
                    return def.ShortDescription;
            }
        }

        public static string GetBossName(BalloonTier tier)
        {
            if (Current == GameLanguage.English)
            {
                return BalloonLayerLogic.GetBossDisplayName(tier);
            }

            switch (tier)
            {
                case BalloonTier.Moab: return "MOAB 비행선";
                case BalloonTier.Bfb: return "BFB 전함";
                case BalloonTier.Zomg: return "ZOMG 타이탄";
                default: return "보스";
            }
        }

        public static string GetTargetingName(TargetingMode mode)
        {
            if (Current == GameLanguage.English)
            {
                switch (mode)
                {
                    case TargetingMode.First: return "FIRST";
                    case TargetingMode.Strong: return "STRONG";
                    case TargetingMode.Close: return "CLOSE";
                    default: return mode.ToString().ToUpper();
                }
            }

            switch (mode)
            {
                case TargetingMode.First: return "선두";
                case TargetingMode.Strong: return "최강";
                case TargetingMode.Close: return "근접";
                default: return mode.ToString();
            }
        }

        public static string GetModeBadgeLabel(string rawBadge)
        {
            if (Current == GameLanguage.English)
            {
                return string.IsNullOrEmpty(rawBadge) ? "DEFENSE" : rawBadge;
            }

            switch (rawBadge)
            {
                case "APEX MASTER": return "극한 마스터";
                case "APEX": return "극한 도전";
                case "CLEAR": return "클리어";
                case "ENDLESS": return "무한";
                default: return "디펜스";
            }
        }
    }
}
