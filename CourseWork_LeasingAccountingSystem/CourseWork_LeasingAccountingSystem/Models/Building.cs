using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;

namespace CourseWork_LeasingAccountingSystem.Models
{
    //Здание
    public class Building
    {
        //Закрытые поля для хранения информации
        string _district = string.Empty;
        string _address = string.Empty;
        int _floorsCount;
        int _totalRoomsForRent;
        private string _commandantPhone = string.Empty;
        private readonly List<Room> _rooms = new();

        //Свойства
        //Район
        public string District
        {
            get => _district;
            init
            {
                if (string.IsNullOrWhiteSpace(value))
                    throw new ArgumentException("Район не может быть пустым.", nameof(District));
                _district = value.Trim();
            }
        }

        //Адрес
        public string Address
        {
            get => _address;
            init
            {
                if (string.IsNullOrWhiteSpace(value))
                    throw new ArgumentException("Адрес не может быть пустым.", nameof(Address));
                _address = value.Trim();
            }
        }

        //Кол-во этажей
        public int FloorsCount
        {
            get => _floorsCount;
            set
            {
                if (value <= 0)
                    throw new ArgumentOutOfRangeException(nameof(FloorsCount), "Этажность должна быть больше 0.");
                _floorsCount = value;
            }
        }

        //Кол-во помещений для аренды
        public int TotalRoomsForRent
        {
            get => _totalRoomsForRent;
            set
            {
                if (value < 0)
                    throw new ArgumentOutOfRangeException(nameof(TotalRoomsForRent), "Количество помещений не может быть отрицательным.");
                _totalRoomsForRent = value;
            }
        }

        //Телефон коменданта
        public string CommandantPhone
        {
            get => _commandantPhone;
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                    throw new ArgumentException("Телефон коменданта не может быть пустым.", nameof(CommandantPhone));
                _commandantPhone = value.Trim();
            }
        }

        //Внутреннее хранилище помещений для сериализации
        [JsonInclude]
        public List<Room> RoomsStorage => _rooms;

        //Список помещений здания только для чтения
        [JsonIgnore]
        public IReadOnlyList<Room> Rooms => _rooms;

        //Конструктор с пометкой для JSON сериализации
        [JsonConstructor]
        public Building(string district, string address, int floorsCount, int totalRoomsForRent, string commandantPhone)
        {
            District = district;
            Address = address;
            FloorsCount = floorsCount;
            TotalRoomsForRent = totalRoomsForRent;
            CommandantPhone = commandantPhone;
        }

        //Добавление помещения
        public void AddRoom(Room room)
        {
            if (room == null)
                throw new ArgumentNullException(nameof(room));
            if (room.FloorNumber > FloorsCount)
                throw new ArgumentException($"Этаж помещения ({room.FloorNumber}) превышает этажность здания ({FloorsCount}).");
            if (_rooms.Any(r => r.RoomNumber == room.RoomNumber))
                throw new ArgumentException($"Помещение №{room.RoomNumber} уже есть в этом здании.");

            _rooms.Add(room);
        }

        //Строковое представление
        public override string ToString()
        {
            return $"{Address} ({District}), эт.: {FloorsCount}, комнат: {_rooms.Count}/{TotalRoomsForRent}";
        }

    }
}
