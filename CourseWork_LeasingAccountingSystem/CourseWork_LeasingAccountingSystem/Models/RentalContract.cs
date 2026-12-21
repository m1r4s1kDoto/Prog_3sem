using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;
using CourseWork_LeasingAccountingSystem.Enums;
using CourseWork_LeasingAccountingSystem.Interfaces;

namespace CourseWork_LeasingAccountingSystem.Models
{
    //Догоовор аренды помещений
    public class RentalContract : IRentCalculable
    {
        //Закрытые поля для хранения информации
        private string _contractNumber = string.Empty;
        private string _additionalTerms = string.Empty;
        private decimal _penaltyAmount;
        private Tenant _tenant = null!;
        private readonly List<RentedRoomDetail> _rentedRooms = new();


        //Свойства
        //Номер договора
        public string ContractNumber
        {
            get => _contractNumber;
            init
            {
                if (string.IsNullOrWhiteSpace(value))
                    throw new ArgumentException("Номер договора не может быть пустым.", nameof(ContractNumber));
                _contractNumber = value.Trim();
            }
        }

        public DateTime StartDate { get; set; } //дата начала действия договора
        public DateTime EndDate { get; set; } //дата окончания действия 
        public PaymentPeriod PaymentPeriod { get; set; } //периодичность оплаты
        public string AdditionalTerms { get; set; } = string.Empty; //дополнительные условия договора

        //Размер штрафа
        public decimal PenaltyAmount
        {
            get => _penaltyAmount;
            set
            {
                if (value < 0)
                    throw new ArgumentOutOfRangeException(nameof(PenaltyAmount), "Штраф не может быть отрицательным.");
                _penaltyAmount = value;
            }
        }

        public Tenant Tenant { get; init; } = null!; //арендатор по договору

        //Хранилище позиций договора для JSON-сериализации
        [JsonInclude]
        public List<RentedRoomDetail> RentedRoomsStorage => _rentedRooms;

        //Список арендуемых объектов только для чтения
        [JsonIgnore]
        public IReadOnlyList<RentedRoomDetail> RentedRooms => _rentedRooms;

        //Отображаемое имя арендатора для таблиц WPF
        [JsonIgnore]
        public string TenantName => Tenant.GetDisplayName();

        //Итоговая сумма аренды по договору для таблиц WPF
        [JsonIgnore]
        public decimal TotalAmount => GetTotalRentAmount();

        //Конструктор с пометкой для JSON сериализации
        [JsonConstructor]
        public RentalContract(
            string contractNumber,
            DateTime startDate,
            DateTime endDate,
            PaymentPeriod paymentPeriod,
            string additionalTerms,
            decimal penaltyAmount,
            Tenant tenant)
        {
            ContractNumber = contractNumber;
            StartDate = startDate;
            EndDate = endDate;
            PaymentPeriod = paymentPeriod;
            AdditionalTerms = (additionalTerms ?? string.Empty).Trim();
            PenaltyAmount = penaltyAmount;
            Tenant = tenant ?? throw new ArgumentNullException(nameof(tenant));
        }

        //Добавление арендуемого помещения в договор
        public void AddRentedRoom(RentedRoomDetail detail)
        {
            if (detail == null)
                throw new ArgumentNullException(nameof(detail));
            _rentedRooms.Add(detail);
        }

        //Получение итоговой суммы аренды
        public decimal GetTotalRentAmount()
        {
            return _rentedRooms.Sum(r => r.RentAmount);
        }

        //Проверка действия договора
        public bool IsActiveOn(DateTime date)
        {
            return date.Date >= StartDate.Date && date.Date <= EndDate.Date;
        }

        //Проверка, включено ли помещение в договор
        public bool HasRoom(int roomNumber)
        {
            return _rentedRooms.Any(r => r.Room.RoomNumber == roomNumber);
        }

        //Строковое представление
        public override string ToString()
        {
            return $"Договор №{ContractNumber} ({Tenant.GetDisplayName()}) — {TotalAmount:C2}";
        }
    }
}
