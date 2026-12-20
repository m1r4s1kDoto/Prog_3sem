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
        string _district; //район
        string _address; //адрес
        int _floorsCount; //кол-во этажей
        int _totalRoomsForRent; //кол-во помещений для аренды
        private string _commandantPhone = string.Empty; //телефон коменданта
        private readonly List<Room> _rooms = new(); //

        //Свойства
        public string District
        {
            get => _district;
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                    throw new ArgumentException("Район не может быть пустым.", nameof(District));
                _district = value.Trim();
            }
        }

        public string Address
        {
            get => _address;
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                    throw new ArgumentException("Адрес не может быть пустым.", nameof(Address));
                _address = value.Trim();
            }
        }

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

        //Конструктор
        public Building(string district, string address, int floors, int rooms, string phone)
        {
            District = district;
            Address = address;
            FloorsCount = floors;
            TotalRoomsForRent = rooms;
            CommandantPhone = phone;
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
