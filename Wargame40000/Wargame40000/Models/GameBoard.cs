using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace Wargame40000.Models
{
    /// <summary>Этапы игры: расстановка команд и сам бой.</summary>
    public enum GamePhase
    {
        SetupTeam1,
        SetupTeam2,
        Battle
    }

    /// <summary>Инструмент, выбранный игроком во время фазы расстановки.</summary>
    public enum PlacementTool
    {
        Unit,
        Wall
    }

    /// <summary>Режим взаимодействия с полем во время боя.</summary>
    public enum InteractionMode
    {
        Move,
        Attack
    }

    /// <summary>
    /// Основной контроллер поля 8x16: хранит клетки, юнитов, лимиты расстановки и правила боя.
    /// </summary>
    public sealed class GameBoard
    {
        /// <summary>Количество строк поля.</summary>
        public const int Rows = 8;

        /// <summary>Количество столбцов поля.</summary>
        public const int Cols = 16;

        /// <summary>Лимит провизии на набор отряда для каждой стороны.</summary>
        public const int ProvisionLimit = 20;

        /// <summary>Количество стен укреплений, доступных каждой стороне.</summary>
        public const int WallsPerTeam = 5;

        /// <summary>Смещения прыжка коня буквой «Г».</summary>
        private static readonly (int dr, int dc)[] KnightJumps =
        {
            (-2, -1), (-2, 1), (-1, -2), (-1, 2),
            ( 1, -2), ( 1, 2), ( 2, -1), ( 2, 1)
        };

        /// <summary>Двумерный массив клеток поля.</summary>
        public GridCell[,] Cells { get; }

        /// <summary>Список всех размещённых юнитов обеих команд.</summary>
        public List<Unit> Units { get; } = new();

        /// <summary>Наблюдаемый журнал событий для привязки к ListBox в WPF.</summary>
        public ObservableCollection<string> BattleLog { get; } = new();

        /// <summary>Система управления ходами.</summary>
        public TurnSystem TurnSystem { get; } = new();

        /// <summary>Текущая фаза игры.</summary>
        public GamePhase Phase { get; private set; } = GamePhase.SetupTeam1;

        /// <summary>Остаток стен у Команды 1.</summary>
        public int WallsLeftTeam1 { get; private set; } = WallsPerTeam;

        /// <summary>Остаток стен у Команды 2.</summary>
        public int WallsLeftTeam2 { get; private set; } = WallsPerTeam;

        /// <summary>Активная команда в зависимости от текущей фазы.</summary>
        public int CurrentTeam => Phase switch
        {
            GamePhase.SetupTeam1 => 1,
            GamePhase.SetupTeam2 => 2,
            _ => TurnSystem.CurrentTeam
        };

        /// <summary>Создаёт поле 8x16 и переводит игру в фазу расстановки Команды 1.</summary>
        public GameBoard()
        {
            Cells = new GridCell[Rows, Cols];
            ResetToSetup();
        }

        /// <summary>Очищает поле и юнитов, возвращая игру к началу расстановки.</summary>
        public void ResetToSetup()
        {
            for (int r = 0; r < Rows; r++)
                for (int c = 0; c < Cols; c++)
                    Cells[r, c] = new GridCell(r, c, CellType.Normal);

            Units.Clear();
            WallsLeftTeam1 = WallsPerTeam;
            WallsLeftTeam2 = WallsPerTeam;
            Phase = GamePhase.SetupTeam1;

            BattleLog.Clear();
            BattleLog.Add("Фаза расстановки: Команда 1 (фигуры в 8x3 слева, стены в зоне 4..7).");
        }

        /// <summary>Возвращает суммарную стоимость уже выставленных юнитов команды.</summary>
        public int GetSpentProvision(int team) =>
            Units.Where(u => u.Team == team).Sum(u => u.Cost);

        /// <summary>Возвращает остаток доступных стен для указанной команды.</summary>
        public int GetWallsLeft(int team) => team == 1 ? WallsLeftTeam1 : WallsLeftTeam2;

        /// <summary>Проверяет, входит ли клетка в зону расстановки фигур 8x3 команды.</summary>
        public bool IsUnitDeployZone(int team, Position pos) =>
            team == 1 ? pos.Col is >= 0 and <= 2 : pos.Col is >= 13 and <= 15;

        /// <summary>Проверяет, входит ли клетка в разрешённую зону установки стен команды.</summary>
        public bool IsWallDeployZone(int team, Position pos) =>
            team == 1 ? pos.Col is >= 3 and <= 6 : pos.Col is >= 9 and <= 12;

        /// <summary>Пытается поставить фигуру в указанную клетку с проверкой зоны и провизии.</summary>
        public bool TryPlaceUnit(int team, UnitKind kind, Position pos)
        {
            if (Phase is GamePhase.Battle) return false;
            if (team != CurrentTeam || !IsInside(pos) || !IsUnitDeployZone(team, pos)) return false;
            if (GetCell(pos).Type == CellType.Wall || GetUnitAt(pos) != null) return false;

            int cost = Unit.GetCost(kind);
            if (GetSpentProvision(team) + cost > ProvisionLimit) return false;

            Units.Add(Unit.Create(kind, team, pos));
            BattleLog.Add($"Команда {team}: поставлена {Unit.GetDisplayName(kind)} на {pos} ({GetSpentProvision(team)}/{ProvisionLimit}).");
            return true;
        }

        /// <summary>Пытается поставить стену в разрешённой зоне с проверкой лимита стен.</summary>
        public bool TryPlaceWall(int team, Position pos)
        {
            if (Phase is GamePhase.Battle) return false;
            if (team != CurrentTeam || !IsInside(pos) || !IsWallDeployZone(team, pos)) return false;
            if (GetCell(pos).Type == CellType.Wall || GetUnitAt(pos) != null) return false;

            if (GetWallsLeft(team) <= 0) return false;

            GetCell(pos).Type = CellType.Wall;
            if (team == 1) WallsLeftTeam1--;
            else WallsLeftTeam2--;

            BattleLog.Add($"Команда {team}: поставлена стена на {pos} (осталось стен: {GetWallsLeft(team)}).");
            return true;
        }

        /// <summary>Удаляет ранее поставленную фигуру или стену команды при расстановке.</summary>
        public bool TryRemovePlacement(int team, Position pos)
        {
            if (Phase is GamePhase.Battle || !IsInside(pos)) return false;

            var unit = Units.FirstOrDefault(u => u.Team == team && u.Pos.IsSame(pos));
            if (unit != null)
            {
                Units.Remove(unit);
                BattleLog.Add($"Команда {team}: убрана фигура {unit.Name} с {pos}.");
                return true;
            }

            var cell = GetCell(pos);
            if (cell.Type == CellType.Wall && IsWallDeployZone(team, pos))
            {
                cell.Type = CellType.Normal;
                if (team == 1) WallsLeftTeam1++;
                else WallsLeftTeam2++;
                BattleLog.Add($"Команда {team}: убрана стена с {pos}.");
                return true;
            }

            return false;
        }

        /// <summary>Подтверждает расстановку текущей команды и переводит игру к следующему этапу.</summary>
        public bool ConfirmCurrentSetup(out string error)
        {
            error = string.Empty;
            int team = CurrentTeam;

            if (!Units.Any(u => u.Team == team))
            {
                error = $"Команда {team} должна выставить хотя бы одну фигуру.";
                return false;
            }

            if (Phase == GamePhase.SetupTeam1)
            {
                Phase = GamePhase.SetupTeam2;
                BattleLog.Add("Команда 1 готова. Расстановка: Команда 2 (фигуры в 8x3 справа, стены в зоне 10..13).");
                return true;
            }

            if (Phase == GamePhase.SetupTeam2)
            {
                Phase = GamePhase.Battle;
                TurnSystem.Reset(Units);
                RecalculateRookShields();
                BattleLog.Add("=== Расстановка завершена! Начинается бой. Ход 1: Команда 1 ===");
                return true;
            }

            return false;
        }

        /// <summary>Проверяет, находятся ли координаты в пределах поля 8x16.</summary>
        public bool IsInside(Position pos) =>
            pos.Row >= 0 && pos.Row < Rows && pos.Col >= 0 && pos.Col < Cols;

        /// <summary>Возвращает клетку поля по координатам.</summary>
        public GridCell GetCell(Position pos) => Cells[pos.Row, pos.Col];

        /// <summary>Возвращает живого юнита на указанной клетке или null.</summary>
        public Unit? GetUnitAt(Position pos) =>
            Units.FirstOrDefault(u => u.IsAlive && u.Pos.IsSame(pos));

        /// <summary>Проверяет отсутствие стен на линии между двумя клетками.</summary>
        public bool HasLineOfSight(Position from, Position to)
        {
            var line = from.GetLineTo(to);
            for (int i = 1; i < line.Count - 1; i++)
                if (GetCell(line[i]).BlocksLineOfSight) return false;
            return true;
        }

        /// <summary>Проверяет возможность перемещения юнита в целевую клетку по его правилам.</summary>
        public bool CanMoveTo(Unit? unit, Position target)
        {
            if (Phase != GamePhase.Battle) return false;
            if (unit == null || !unit.IsAlive || unit.Team != CurrentTeam || unit.ActionsLeft <= 0) return false;
            if (!IsInside(target) || unit.Pos.IsSame(target)) return false;

            var targetCell = GetCell(target);
            if (!targetCell.IsWalkable) return false;

            var occupant = GetUnitAt(target);
            if (unit.Kind == UnitKind.Knight)
                return KnightJumps.Any(j => unit.Pos.Row + j.dr == target.Row && unit.Pos.Col + j.dc == target.Col);

            if (occupant != null) return false;

            int dist = unit.Pos.ChebyshevDistanceTo(target);
            bool rangeOk = unit.Kind switch
            {
                UnitKind.Pawn => dist == 1,
                UnitKind.Bishop => dist == 1,
                UnitKind.Rook => dist is 1 or 2,
                UnitKind.Queen => true,
                _ => false
            };

            return rangeOk && HasLineOfSight(unit.Pos, target);
        }

        /// <summary>Проверяет возможность обычной атаки выстрелом по вражескому юниту.</summary>
        public bool CanAttack(Unit? attacker, Position target)
        {
            if (Phase != GamePhase.Battle) return false;
            if (attacker == null || !attacker.IsAlive || attacker.Team != CurrentTeam || attacker.ActionsLeft <= 0) return false;
            if (!attacker.CanShoot || !IsInside(target) || attacker.Pos.IsSame(target)) return false;

            var defender = GetUnitAt(target);
            if (defender == null || !defender.IsAlive || defender.Team == attacker.Team) return false;

            int dist = attacker.Pos.ChebyshevDistanceTo(target);
            bool patternOk = attacker.Kind switch
            {
                UnitKind.Pawn => dist <= 2,
                UnitKind.Bishop => attacker.Pos.IsDiagonalTo(target),
                UnitKind.Rook => attacker.Pos.IsOrthogonalTo(target) && dist <= 3,
                UnitKind.Queen => dist == 1,
                _ => false
            };

            return patternOk && HasLineOfSight(attacker.Pos, target);
        }

        /// <summary>Выполняет перемещение юнита, включая давку конём (в том числе союзников).</summary>
        public bool TryMove(Unit unit, Position target)
        {
            if (!CanMoveTo(unit, target)) return false;

            var victim = GetUnitAt(target);
            unit.Pos = target;
            unit.ActionsLeft--;

            if (unit.CanCrushOnMove && victim != null)
            {
                string relation = victim.Team == unit.Team ? "СОЮЗНИКА" : "ВРАГА";
                victim.CrushKill();
                BattleLog.Add($"{unit.Glyph} {unit.Name} задавил {relation} {victim.Name} на {target}!");
            }
            else
            {
                BattleLog.Add($"{unit.Glyph} {unit.Name} -> {target} (действий: {unit.ActionsLeft}).");
            }

            RecalculateRookShields();
            return true;
        }

        /// <summary>Выполняет выстрел атакующего юнита по цели и пересчитывает щиты.</summary>
        public bool TryAttack(Unit attacker, Position target)
        {
            if (!CanAttack(attacker, target)) return false;

            var defender = GetUnitAt(target)!;
            attacker.ActionsLeft--;
            int dealt = defender.ReceiveDamage(attacker.AttackDamage, GetCell(target));
            BattleLog.Add($"{attacker.Glyph} {attacker.Name} -> {defender.Name}: -{dealt} (HP {defender.Hp}/{defender.MaxHp}, щит {defender.ShieldHp}).");

            RecalculateRookShields();
            return true;
        }

        /// <summary>Пересчитывает щиты от пассивной ауры всех живых ладей на поле.</summary>
        public void RecalculateRookShields()
        {
            foreach (var u in Units) u.ShieldHp = 0;

            foreach (var rook in Units.Where(u => u.IsAlive && u.Kind == UnitKind.Rook))
            {
                foreach (var ally in Units.Where(u => u.IsAlive && u.Team == rook.Team && u != rook))
                {
                    if (rook.Pos.ChebyshevDistanceTo(ally.Pos) == 1)
                        ally.ShieldHp += RookAuraPassive.ShieldBonus;
                }
            }
        }

        /// <summary>Завершает текущий ход в фазе боя.</summary>
        public void EndTurn()
        {
            if (Phase == GamePhase.Battle)
                TurnSystem.EndTurn(Units, BattleLog);
        }

        /// <summary>Возвращает номер победившей команды или null, если бой ещё не окончен.</summary>
        public int? GetWinnerTeam()
        {
            if (Phase != GamePhase.Battle) return null;
            bool t1 = Units.Any(u => u.Team == 1 && u.IsAlive);
            bool t2 = Units.Any(u => u.Team == 2 && u.IsAlive);
            if (!t1) return 2;
            if (!t2) return 1;
            return null;
        }
    }
}