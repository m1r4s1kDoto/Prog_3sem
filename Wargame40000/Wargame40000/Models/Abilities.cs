namespace Wargame40000.Models
{
    /// <summary>
    /// Контракт пассивной способности юнита.
    /// </summary>
    public interface IPassiveAbility
    {
        /// <summary>Название способности.</summary>
        string Name { get; }

        /// <summary>Краткое описание эффекта для интерфейса.</summary>
        string Description { get; }
    }

    /// <summary>
    /// Пассивная способность коня: давка при прыжке и отсутствие стрельбы.
    /// </summary>
    public sealed class CrushPassive : IPassiveAbility
    {
        /// <inheritdoc />
        public string Name => "Давка";

        /// <inheritdoc />
        public string Description => "Не стреляет; прыгает через стены и фигуры, ваншотит любого (и союзника) при посадке.";
    }

    /// <summary>
    /// Пассивная способность ладьи: аура щита для соседних союзников.
    /// </summary>
    public sealed class RookAuraPassive : IPassiveAbility
    {
        /// <summary>Величина щита, выдаваемого каждому союзнику в радиусе 1 клетки.</summary>
        public const int ShieldBonus = 2;

        /// <inheritdoc />
        public string Name => "Бастион союзников";

        /// <inheritdoc />
        public string Description => "Даёт щит +2 HP каждому союзнику в 1 клетке (включая диагонали).";
    }

    /// <summary>
    /// Пассивная способность ферзя: два действия за ход.
    /// </summary>
    public sealed class QueenTempoPassive : IPassiveAbility
    {
        /// <inheritdoc />
        public string Name => "Власть королевы";

        /// <inheritdoc />
        public string Description => "2 действия за ход: 2 выстрела, выстрел + ход или 2 хода.";
    }

    /// <summary>
    /// Универсальное описание базовой пассивной особенности для простых юнитов.
    /// </summary>
    public sealed class StandardPassive : IPassiveAbility
    {
        /// <inheritdoc />
        public string Name { get; }

        /// <inheritdoc />
        public string Description { get; }

        /// <summary>Создаёт пассивную способность с заданными названием и описанием.</summary>
        public StandardPassive(string name, string description)
        {
            Name = name;
            Description = description;
        }
    }
}
