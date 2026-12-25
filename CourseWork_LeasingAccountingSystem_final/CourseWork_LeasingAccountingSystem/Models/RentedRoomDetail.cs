using System;
using System.Text.Json.Serialization;

namespace CourseWork_LeasingAccountingSystem.Models
{
    // Позиция договора: помещение, назначение, индивидуальный срок и плата.
    public class RentedRoomDetail
    {
        // Реквизиты отдельного арендуемого объекта.
        public Room Room { get; private set; }
        public string RentPurpose { get; }
        public int LeaseTermMonths { get; }
        public decimal RentAmount { get; }

        // Для проверки занятости даты рассчитываются из срока и начала договора.
        // В JSON хранится срок, поэтому даты не дублируются.
        [JsonIgnore]
        public DateTime RentStartDate { get; private set; }
        [JsonIgnore]
        public DateTime RentEndDate { get; private set; }

        // Конструктор с проверкой срока, цели и суммы аренды.
        [JsonConstructor]
        public RentedRoomDetail(Room room, string rentPurpose, int leaseTermMonths, decimal rentAmount)
        {
            Room = room ?? throw new ArgumentNullException(nameof(room));
            if (string.IsNullOrWhiteSpace(rentPurpose))
                throw new ArgumentException("Укажите цель аренды.");
            if (leaseTermMonths <= 0)
                throw new ArgumentOutOfRangeException(nameof(leaseTermMonths), "Срок должен быть больше нуля.");
            if (rentAmount < 0 || decimal.Round(rentAmount, 2) != rentAmount)
                throw new ArgumentException("Сумма должна быть неотрицательной, с точностью до копейки.");
            RentPurpose = rentPurpose.Trim();
            LeaseTermMonths = leaseTermMonths;
            RentAmount = rentAmount;
        }

        // Аренда начинается вместе с договором. Последний неполный месяц
        // ограничивается датой окончания договора.
        internal void BindPeriod(DateTime start, DateTime contractEnd)
        {
            DateTime end = RentalContract.CalculateRoomEndDate(start, contractEnd, LeaseTermMonths);
            start = start.Date;
            if (RentStartDate != default && (RentStartDate != start || RentEndDate != end))
                throw new InvalidOperationException("Позиция уже относится к другому периоду аренды.");
            RentStartDate = start;
            RentEndDate = end;
        }

        // Включительные интервалы пересекаются, если начало каждого не позже конца другого.
        public bool Overlaps(DateTime start, DateTime end) =>
            RentStartDate <= end.Date && start.Date <= RentEndDate;

        // Восстановление ссылки на помещение из справочника.
        internal void RebindRoom(Room room) => Room = room;

        // Строковое представление позиции договора.
        public override string ToString() =>
            $"№{Room.RoomNumber} — {RentPurpose}, {LeaseTermMonths} мес., {RentAmount:N2} ₽";
    }
}
