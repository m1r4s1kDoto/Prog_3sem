using System;
using System.Text.Json.Serialization;

namespace CourseWork_LeasingAccountingSystem.Models
{
    // Атрибуты для восстановления нужного типа арендатора из JSON.
    [JsonPolymorphic(TypeDiscriminatorPropertyName = "$type")]
    [JsonDerivedType(typeof(IndividualTenant), "individual")]
    [JsonDerivedType(typeof(LegalEntityTenant), "legal")]

    // Арендатор
    public abstract class Tenant
    {
        // Закрытые поля для хранения информации
        protected int _id;
        protected string _phone = string.Empty;

        // Свойства
        // Идентификатор
        public int Id
        {
            get => _id;
            init
            {
                if (value <= 0)
                    throw new ArgumentOutOfRangeException(nameof(Id), "ID арендатора должен быть положительным.");
                _id = value;
            }
        }

        // Телефон
        public string Phone
        {
            get => _phone;
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                    throw new ArgumentException("Телефон не может быть пустым.", nameof(Phone));
                _phone = value.Trim();
            }
        }

        [JsonIgnore]
        public string DisplayName => GetDisplayName();

        // Конструктор
        protected Tenant(int id, string phone)
        {
            Id = id;
            Phone = phone;
        }

        public abstract string GetDisplayName(); // полиморфный метод для наследников

        // Краткая информация
        [JsonIgnore]
        public virtual string Summary => $"{GetDisplayName()} (ID: {Id}, тел.: {Phone})";

        // Строковое представление
        public override string ToString()
        {
            return $"[Арендатор #{Id}] {GetDisplayName()}";
        }
    }
}
