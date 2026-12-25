using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;

namespace CourseWork_LeasingAccountingSystem.Models
{
    // Здание
    public class Building
    {
        // Закрытые поля для хранения информации
        private string _district = string.Empty;
        private string _address = string.Empty;
        private int _floorsCount;
        private int _totalRoomsForRent;
        private string _commandantPhone = string.Empty;
        private readonly List<Room> _rooms = new();

        // Свойства
        // Район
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

        // Адрес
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

        // Кол-во этажей
        public int FloorsCount
        {
            get => _floorsCount;
            set
            {
                if (value <= 0 || _rooms.Any(r => r.FloorNumber > value))
                    throw new ArgumentOutOfRangeException(nameof(FloorsCount), "Этажность должна быть положительной и не меньше этажей существующих помещений.");
                _floorsCount = value;
            }
        }

        // Кол-во помещений для аренды
        public int TotalRoomsForRent
        {
            get => _totalRoomsForRent;
            set
            {
                if (value < _rooms.Count)
                    throw new ArgumentOutOfRangeException(nameof(TotalRoomsForRent), "Количество помещений не может быть меньше уже добавленных.");
                _totalRoomsForRent = value;
            }
        }

        // Телефон коменданта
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

        // Внутреннее хранилище помещений для сериализации
        public IReadOnlyList<Room> RoomsStorage => _rooms.AsReadOnly();

        // Список помещений здания только для чтения
        [JsonIgnore]
        public IReadOnlyList<Room> Rooms => _rooms.AsReadOnly();

        // Конструктор с пометкой для JSON сериализации
        [JsonConstructor]
        public Building(string district, string address, int floorsCount, int totalRoomsForRent, string commandantPhone, IReadOnlyList<Room>? roomsStorage = null)
        {
            District = district;
            Address = address;
            FloorsCount = floorsCount;
            TotalRoomsForRent = totalRoomsForRent;
            CommandantPhone = commandantPhone;
            if (roomsStorage != null)
                foreach (var room in roomsStorage) AddRoom(room);
        }

        // Добавление помещения
        public void AddRoom(Room room)
        {
            if (room == null)
                throw new ArgumentNullException(nameof(room));
            if (room.FloorNumber > FloorsCount)
                throw new ArgumentException($"Этаж помещения ({room.FloorNumber}) превышает этажность здания ({FloorsCount}).");

            if (_rooms.Count >= TotalRoomsForRent)
                throw new InvalidOperationException("Достигнуто указанное количество помещений здания.");
            if (_rooms.Any(r => r.RoomNumber == room.RoomNumber || (room.RoomId != Guid.Empty && r.RoomId == room.RoomId)))
                throw new ArgumentException("Помещение уже есть в здании.");
            room.EnsureId();
            _rooms.Add(room);
        }

        // Замена помещения с проверкой этажа и номера; ID сохраняется.
        internal void ReplaceRoom(Room oldRoom, Room newRoom)
        {
            int index = _rooms.IndexOf(oldRoom);
            if (index < 0) throw new InvalidOperationException("Помещение не найдено.");
            if (newRoom.FloorNumber > FloorsCount)
                throw new ArgumentException("Этаж превышает этажность здания.");
            if (_rooms.Any(r => !ReferenceEquals(r, oldRoom) && r.RoomNumber == newRoom.RoomNumber))
                throw new ArgumentException("Помещение с таким номером уже есть в здании.");
            newRoom.KeepId(oldRoom.RoomId);
            _rooms[index] = newRoom;
        }

        // Удаление помещения из коллекции здания.
        internal bool RemoveRoom(Room room) => _rooms.Remove(room);

        // Строковое представление
        public override string ToString()
        {
            return $"{Address} ({District}), эт.: {FloorsCount}, комнат: {_rooms.Count}/{TotalRoomsForRent}";
        }
    }
}
