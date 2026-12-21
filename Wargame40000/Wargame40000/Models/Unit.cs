using System;
using System.Collections.Generic;

namespace Wargame40000.Models
{
    /// <summary>
    /// Виды шахматных фигур, выступающих юнитами в игре.
    /// </summary>
    public enum UnitKind
    {
        Pawn,
        Knight,
        Bishop,
        Rook,
        Queen
    }

    /// <summary>
    /// Базовый абстрактный класс юнита (фигуры) с общими характеристиками и расчётом урона.
    /// </summary>
    public abstract class Unit
    {
        /// <summary>Снижение урона за нахождение цели в клетке типа Cover.</summary>
        public const int CoverDamageReduction = 1;

        /// <summary>Внутреннее поле текущего здоровья.</summary>
        private int _hp;

        /// <summary>Отображаемое имя юнита.</summary>
        public string Name { get; init; } = string.Empty;

        /// <summary>Тип шахматной фигуры.</summary>
        public UnitKind Kind { get; init; }

        /// <summary>Символ-иконка фигуры для UI.</summary>
        public string Glyph { get; init; } = "♟";

        /// <summary>Стоимость юнита в очках провизии.</summary>
        public int Cost { get; init; }

        /// <summary>Принадлежность к команде (1 — левая, 2 — правая).</summary>
        public int Team { get; init; }

        /// <summary>Текущая позиция юнита на доске.</summary>
        public Position Pos { get; set; }

        /// <summary>Максимальный запас здоровья.</summary>
        public int MaxHp { get; init; }

        /// <summary>Текущее здоровье (автоматически ограничивается диапазоном [0, MaxHp]).</summary>
        public int Hp
        {
            get => _hp;
            private set => _hp = Math.Clamp(value, 0, MaxHp);
        }

        /// <summary>Текущий запас щита (например, от ауры ладьи).</summary>
        public int ShieldHp { get; set; }

        /// <summary>Базовый урон при выстреле.</summary>
        public int AttackDamage { get; init; }

        /// <summary>Может ли юнит выполнять обычную атаку выстрелом.</summary>
        public bool CanShoot { get; init; }

        /// <summary>Уничтожает ли юнит цель при приземлении на неё (механика давки коня).</summary>
        public bool CanCrushOnMove { get; init; }

        /// <summary>Количество действий, доступных юниту за свой ход.</summary>
        public int ActionsPerTurn { get; init; } = 1;

        /// <summary>Оставшееся число действий в текущем ходу.</summary>
        public int ActionsLeft { get; set; }

        /// <summary>Признак того, что юнит ещё жив.</summary>
        public bool IsAlive => Hp > 0;

        /// <summary>Список пассивных способностей юнита.</summary>
        public List<IPassiveAbility> Passives { get; } = new();

        /// <summary>Защищённый конструктор для инициализации базовых свойств наследников.</summary>
        protected Unit(
            string name,
            UnitKind kind,
            string glyph,
            int cost,
            int team,
            Position pos,
            int maxHp,
            int attackDamage,
            bool canShoot,
            bool canCrushOnMove,
            int actionsPerTurn)
        {
            Name = name;
            Kind = kind;
            Glyph = glyph;
            Cost = cost;
            Team = team;
            Pos = pos;
            MaxHp = maxHp;
            _hp = maxHp;
            AttackDamage = attackDamage;
            CanShoot = canShoot;
            CanCrushOnMove = canCrushOnMove;
            ActionsPerTurn = actionsPerTurn;
            ActionsLeft = actionsPerTurn;
        }

        /// <summary>
        /// Применяет входящий урон с учётом укрытия и щита. Возвращает суммарно поглощённый/снятый объём.
        /// </summary>
        public int ReceiveDamage(int rawDamage, GridCell cell)
        {
            int dmg = Math.Max(0, rawDamage);
            if (dmg == 0) return 0;

            if (cell.Type == CellType.Cover)
                dmg = Math.Max(1, dmg - CoverDamageReduction);

            // Сначала урон гасится щитом, остаток идёт в здоровье.
            int absorbed = Math.Min(ShieldHp, dmg);
            ShieldHp -= absorbed;
            dmg -= absorbed;

            int before = Hp;
            Hp = before - dmg;
            return absorbed + (before - Hp);
        }

        /// <summary>Мгновенно уничтожает юнита при давке.</summary>
        public void CrushKill()
        {
            ShieldHp = 0;
            Hp = 0;
        }

        /// <summary>Фабричный метод создания экземпляра конкретной фигуры.</summary>
        public static Unit Create(UnitKind kind, int team, Position pos)
        {
            string side = team == 1 ? "Л" : "П";
            return kind switch
            {
                UnitKind.Pawn => new PawnUnit($"Пешка {side}", team, pos),
                UnitKind.Knight => new KnightUnit($"Конь {side}", team, pos),
                UnitKind.Bishop => new BishopUnit($"Слон {side}", team, pos),
                UnitKind.Rook => new RookUnit($"Ладья {side}", team, pos),
                UnitKind.Queen => new QueenUnit($"Ферзь {side}", team, pos),
                _ => throw new ArgumentOutOfRangeException(nameof(kind))
            };
        }

        /// <summary>Возвращает стоимость фигуры в очках провизии.</summary>
        public static int GetCost(UnitKind kind) => kind switch
        {
            UnitKind.Pawn => 1,
            UnitKind.Knight => 3,
            UnitKind.Bishop => 3,
            UnitKind.Rook => 4,
            UnitKind.Queen => 6,
            _ => 0
        };

        /// <summary>Возвращает русское название вида фигуры.</summary>
        public static string GetDisplayName(UnitKind kind) => kind switch
        {
            UnitKind.Pawn => "Пешка",
            UnitKind.Knight => "Конь",
            UnitKind.Bishop => "Слон",
            UnitKind.Rook => "Ладья",
            UnitKind.Queen => "Ферзь",
            _ => kind.ToString()
        };
    }

    /// <summary>Пешка: 2 HP, урон 1, ход на 1, выстрел до 2, стоимость 1.</summary>
    public sealed class PawnUnit : Unit
    {
        public PawnUnit(string name, int team, Position pos)
            : base(name, UnitKind.Pawn, "♟", 1, team, pos, 2, 1, true, false, 1)
        {
            Passives.Add(new StandardPassive("Пехотинец", "Ход на 1, выстрел до 2 в любую сторону."));
        }
    }

    /// <summary>Конь: 3 HP, не стреляет, прыгает буквой Г через стены и давит любого юнита, стоимость 3.</summary>
    public sealed class KnightUnit : Unit
    {
        public KnightUnit(string name, int team, Position pos)
            : base(name, UnitKind.Knight, "♞", 3, team, pos, 3, 999, false, true, 1)
        {
            Passives.Add(new CrushPassive());
        }
    }

    /// <summary>Слон: 3 HP, урон 2, ход на 1, диагональный выстрел без ограничения дальности, стоимость 3.</summary>
    public sealed class BishopUnit : Unit
    {
        public BishopUnit(string name, int team, Position pos)
            : base(name, UnitKind.Bishop, "♝", 3, team, pos, 3, 2, true, false, 1)
        {
            Passives.Add(new StandardPassive("Снайпер", "Ход на 1, диагональный выстрел без лимита."));
        }
    }

    /// <summary>Ладья: 5 HP, урон 1, ход 1-2, выстрел до 3 по прямой, аура щита союзникам, стоимость 4.</summary>
    public sealed class RookUnit : Unit
    {
        public RookUnit(string name, int team, Position pos)
            : base(name, UnitKind.Rook, "♜", 4, team, pos, 5, 1, true, false, 1)
        {
            Passives.Add(new RookAuraPassive());
        }
    }

    /// <summary>Ферзь: 5 HP, урон 2, свободный ход, выстрел на 1, 2 действия за ход, стоимость 6.</summary>
    public sealed class QueenUnit : Unit
    {
        public QueenUnit(string name, int team, Position pos)
            : base(name, UnitKind.Queen, "♛", 6, team, pos, 5, 2, true, false, 2)
        {
            Passives.Add(new QueenTempoPassive());
        }
    }
}