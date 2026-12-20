using System;
using System.IO;
using System.Text.Json.Serialization;

namespace CourseWork_LeasingAccountingSystem.Models
{
    [JsonPolymorphic(TypeDiscriminatorPropertyName = "$type")]
    [JsonDerivedType(typeof(IndividualTenant), "individual")]
    [JsonDerivedType(typeof(LegalEntityTenant), "legal")]

    //Арендатор
    public abstract class Tenant
    {
        //Закрытые поля для хранения информации
        protected int _id; //идентификатор
        protected string _phone = string.Empty; //телефон


        //Свойства
        public int Id
        {
            get => _id;
            init
            {
                if (value < 0)
                    throw new ArgumentOutOfRangeException(nameof(Id), "ID арендатора должен быть положительным.");
                _id = value;
            }
        }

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

        //Конструктор
        protected Tenant(int id, string phone)
        {
            Id = id;
            Phone = phone;
        }

        public abstract string GetDisplayName(); //полиморфный метод для наследников

        //Краткая информация
        public virtual string Summary()
        {
            return $"{GetDisplayName()} (ID: {Id}, тел.: {Phone})";
        }

        //Строковое представление
        public override string ToString()
        {
            return $"[Арендатор #{Id}] {GetDisplayName()}";
        }
    }
}
