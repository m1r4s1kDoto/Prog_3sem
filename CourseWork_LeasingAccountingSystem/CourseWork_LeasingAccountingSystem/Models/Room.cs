using System;
using System.Text.Json.Serialization;
using CourseWork_LeasingAccountingSystem.Enums;

namespace CourseWork_LeasingAccountingSystem.Models
{
    //Помещениие
    public class Room
    {
        //Закрытые поля для хранения информации
        private int _roomNumber;
        private double _usefulArea;
        private int _floorNumber;

        //Свойства
        //Номер комнаты
        public int RoomNumber
        {
            get => _roomNumber;
            init
            {
                if (value <= 0)
                    throw new ArgumentOutOfRangeException(nameof(RoomNumber), "Номер помещения должен быть положительным.");
                _roomNumber = value;
            }
        }

        //Полезная площадь
        public double UsefulArea
        {
            get => _usefulArea;
            init
            {
                if (value <= 0)
                    throw new ArgumentOutOfRangeException(nameof(UsefulArea), "Площадь должна быть больше 0.");
                _usefulArea = value;
            }
        }

        //Номер этажа
        public int FloorNumber
        {
            get => _floorNumber;
            init
            {
                if (value <= 0)
                    throw new ArgumentOutOfRangeException(nameof(FloorNumber), "Этаж должен быть положительным.");
                _floorNumber = value;
            }
        }

        public FinishType FinishType { get; init; } //тип отделки
        public bool HasPhone { get; init; } //наличие телефонной линии


        //Конструктор c пометкой для JSON сериализации
        [JsonConstructor]
        public Room(int roomNumber, double usefulArea, int floorNumber, FinishType finishType, bool hasPhone)
        {
            RoomNumber = roomNumber;
            UsefulArea = usefulArea;
            FloorNumber = floorNumber;
            FinishType = finishType;
            HasPhone = hasPhone;
        }

        //Строковое представление
        public override string ToString()
        {
            return $"Помещение №{RoomNumber} (эт. {FloorNumber}, {UsefulArea} м², {FinishType}, тел.: {(HasPhone ? "да" : "нет")})";
        }
    }
}
