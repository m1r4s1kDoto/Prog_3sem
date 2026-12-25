using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;
using CourseWork_LeasingAccountingSystem.Enums;
using CourseWork_LeasingAccountingSystem.Interfaces;

namespace CourseWork_LeasingAccountingSystem.Models
{
    // Договор аренды помещений. Даты считаются включительно.
    public class RentalContract : IRentCalculable
    {
        // Позиции договора и закрытые поля для его реквизитов.
        private readonly List<RentedRoomDetail> _rentedRooms = new();
        private decimal _penaltyAmount;
        private Tenant _tenant;

        // Основные реквизиты договора.
        public string ContractNumber { get; }
        public DateTime StartDate { get; }
        public DateTime EndDate { get; }
        public PaymentPeriod PaymentPeriod { get; }
        public string AdditionalTerms { get; set; }
        // Штраф за нарушение условий; отрицательное значение недопустимо.
        public decimal PenaltyAmount
        {
            get => _penaltyAmount;
            set
            {
                if (value < 0) throw new ArgumentOutOfRangeException(nameof(PenaltyAmount), "Штраф не может быть отрицательным.");
                _penaltyAmount = value;
            }
        }

        // Арендатор, с которым заключен договор.
        public Tenant Tenant => _tenant;

        // Списки восстанавливаются конструктором, а не Populate.
        public IReadOnlyList<RentedRoomDetail> RentedRoomsStorage => _rentedRooms.AsReadOnly();
        [JsonIgnore]
        public IReadOnlyList<RentedRoomDetail> RentedRooms => _rentedRooms.AsReadOnly();
        [JsonIgnore]
        public string TenantName => Tenant.GetDisplayName();
        [JsonIgnore]
        public string PaymentPeriodLabel => GetPaymentPeriodLabel(PaymentPeriod);

        // Преобразование периода оплаты в русскоязычную подпись.
        public static string GetPaymentPeriodLabel(PaymentPeriod value) => value switch
        {
            PaymentPeriod.Monthly => "Ежемесячно",
            PaymentPeriod.Quarterly => "Ежеквартально",
            PaymentPeriod.SemiAnnual => "Раз в полгода",
            PaymentPeriod.Annual => "Ежегодно",
            _ => value.ToString()
        };

        [JsonIgnore]
        public decimal TotalAmount => GetTotalRentAmount();

        // Конструктор с проверкой реквизитов и восстановлением позиций из JSON.
        [JsonConstructor]
        public RentalContract(string contractNumber, DateTime startDate, DateTime endDate,
            PaymentPeriod paymentPeriod, string additionalTerms, decimal penaltyAmount, Tenant tenant,
            IReadOnlyList<RentedRoomDetail>? rentedRoomsStorage = null)
        {
            if (string.IsNullOrWhiteSpace(contractNumber))
                throw new ArgumentException("Номер договора не может быть пустым.", nameof(contractNumber));
            if (startDate == default || endDate.Date < startDate.Date)
                throw new ArgumentException("Дата окончания должна быть не раньше даты начала.");
            if (!Enum.IsDefined(paymentPeriod))
                throw new ArgumentOutOfRangeException(nameof(paymentPeriod));
            ContractNumber = contractNumber.Trim();
            StartDate = startDate.Date;
            EndDate = endDate.Date;
            PaymentPeriod = paymentPeriod;
            AdditionalTerms = (additionalTerms ?? string.Empty).Trim();
            PenaltyAmount = penaltyAmount;
            _tenant = tenant ?? throw new ArgumentNullException(nameof(tenant));
            if (rentedRoomsStorage != null)
                foreach (var detail in rentedRoomsStorage) AddRentedRoom(detail);
        }

        // Для неполного месяца срок округляется вверх; конец договора включён.
        public static int CalculateLeaseMonths(DateTime startDate, DateTime endDate)
        {
            if (startDate == default || endDate.Date < startDate.Date)
                throw new ArgumentException("Некорректный период аренды.");
            var start = startDate.Date;
            var end = endDate.Date;
            int months = (end.Year - start.Year) * 12 + end.Month - start.Month;
            if (start.AddMonths(months) <= end)
                months++;
            return Math.Max(1, months);
        }

        // Срок помещения вводится в месяцах. Если последний месяц неполный,
        // он ограничен окончанием договора, а не выходит за его рамки.
        public static DateTime CalculateRoomEndDate(DateTime start, DateTime contractEnd, int months)
        {
            int maxMonths = CalculateLeaseMonths(start, contractEnd);
            if (months <= 0 || months > maxMonths)
                throw new ArgumentException($"Срок помещения должен быть от 1 до {maxMonths} мес.");
            return months == maxMonths ? contractEnd.Date : start.Date.AddMonths(months).AddDays(-1);
        }

        // Добавление позиции и проверка ее срока и уникальности помещения.
        public void AddRentedRoom(RentedRoomDetail detail)
        {
            ArgumentNullException.ThrowIfNull(detail);
            detail.BindPeriod(StartDate, EndDate);
            if (detail.RentStartDate < StartDate || detail.RentEndDate > EndDate ||
                detail.RentEndDate < detail.RentStartDate)
                throw new ArgumentException("Период аренды помещения должен находиться внутри срока договора.");
            if (_rentedRooms.Any(r => ReferenceEquals(r.Room, detail.Room) ||
                (detail.Room.RoomId != Guid.Empty && r.Room.RoomId == detail.Room.RoomId)))
                throw new ArgumentException("Это помещение уже включено в договор.");
            // Проверяем переполнение до добавления.
            _ = GetTotalRentAmount() + detail.RentAmount;
            _rentedRooms.Add(detail);
        }

        // Восстановление ссылки на арендатора из справочника.
        internal void RebindTenant(Tenant tenant) => _tenant = tenant;

        // RentAmount — сумма за весь срок аренды помещения, не месячная ставка.
        public decimal GetTotalRentAmount() => _rentedRooms.Sum(r => r.RentAmount);

        // Проверка действия договора на указанную дату.
        public bool IsActiveOn(DateTime date) => date.Date >= StartDate && date.Date <= EndDate;

        // Поиск помещения в составе договора по его идентификатору.
        public bool HasRoom(Guid roomId) =>
            roomId != Guid.Empty && _rentedRooms.Any(r => r.Room.RoomId == roomId);

        [JsonIgnore]
        public string Status => GetStatus(DateTime.Today);

        // Определение статуса по дате начала и окончания договора.
        public string GetStatus(DateTime date) =>
            date.Date < StartDate ? "Будущий" : date.Date > EndDate ? "Завершён" : "Действует";

        // Строковое представление договора.
        public override string ToString() => $"Договор №{ContractNumber} ({TenantName}) — {TotalAmount:C2}";
    }
}
