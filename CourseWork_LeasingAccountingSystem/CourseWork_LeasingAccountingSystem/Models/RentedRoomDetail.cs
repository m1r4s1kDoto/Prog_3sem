using System;
using System.Text.Json.Serialization;

namespace CourseWork_LeasingAccountingSystem.Models
{
    //Детали аренды конкретного помещения в рамках договора
    public class RentedRoomDetail
    {
        //Закрытые поля для хранения информации
        private Room _room = null!;
        private string _rentPurpose = string.Empty;
        private int _leaseTermMonths;
        private decimal _rentAmount;

        //Свойства
        //Арендуемое помещение
        public Room Room
        {
            get => _room;
            init => _room = value ?? throw new ArgumentNullException(nameof(Room));
        }

        //Цель аренды
        public string RentPurpose
        {
            get => _rentPurpose;
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                    throw new ArgumentException("Цель аренды не может быть пустой.", nameof(RentPurpose));
                _rentPurpose = value.Trim();
            }
        }

        //Срок аренды в месяцах
        public int LeaseTermMonths
        {
            get => _leaseTermMonths;
            set
            {
                if (value <= 0)
                    throw new ArgumentOutOfRangeException(nameof(LeaseTermMonths), "Срок аренды должен быть больше 0.");
                _leaseTermMonths = value;
            }
        }

        //Стоимость аренды помещения
        public decimal RentAmount
        {
            get => _rentAmount;
            set
            {
                if (value < 0)
                    throw new ArgumentOutOfRangeException(nameof(RentAmount), "Сумма аренды не может быть отрицательной.");
                _rentAmount = value;
            }
        }

        //Конструктор с пометкой для JSON сериализации
        [JsonConstructor]
        public RentedRoomDetail(Room room, string rentPurpose, int leaseTermMonths, decimal rentAmount)
        {
            Room = room;
            RentPurpose = rentPurpose;
            LeaseTermMonths = leaseTermMonths;
            RentAmount = rentAmount;
        }

        //Строковое представление
        public override string ToString()
        {
            return $"№{Room.RoomNumber} — {RentPurpose}, {LeaseTermMonths} мес., {RentAmount:C2}";
        }

    }
}
