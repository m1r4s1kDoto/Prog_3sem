using System.Collections.Generic;
using System.Linq;

namespace Wargame40000.Models
{
    /// <summary>
    /// Управляет номером хода, активной командой и восстановлением действий юнитов.
    /// </summary>
    public sealed class TurnSystem
    {
        /// <summary>Номер команды, чей ход сейчас активен (1 или 2).</summary>
        public int CurrentTeam { get; private set; } = 1;

        /// <summary>Текущий номер раунда/хода.</summary>
        public int TurnNumber { get; private set; } = 1;

        /// <summary>Сбрасывает счётчики ходов и выдаёт всем юнитам стартовые действия.</summary>
        public void Reset(IEnumerable<Unit> units)
        {
            CurrentTeam = 1;
            TurnNumber = 1;
            foreach (var u in units)
                u.ActionsLeft = u.ActionsPerTurn;
        }

        /// <summary>Передаёт ход другой команде, обновляет действия её юнитов и пишет запись в лог.</summary>
        public void EndTurn(IEnumerable<Unit> units, IList<string> log)
        {
            CurrentTeam = CurrentTeam == 1 ? 2 : 1;
            if (CurrentTeam == 1) TurnNumber++;

            foreach (var u in units.Where(x => x.IsAlive && x.Team == CurrentTeam))
                u.ActionsLeft = u.ActionsPerTurn;

            log.Add($"--- Ход {TurnNumber}: Команда {CurrentTeam} ---");
        }
    }
}