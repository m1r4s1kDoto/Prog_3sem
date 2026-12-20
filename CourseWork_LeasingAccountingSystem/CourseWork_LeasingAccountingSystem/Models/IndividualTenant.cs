using System;
using System.Text.Json.Serialization;

namespace CourseWork_LeasingAccountingSystem.Models
{
    //Физ. лицо
    public class IndividualTenant : Tenant
    {
        //Закрытые поля для хранения информации
        private string _fullName = string.Empty; //ФИО
        private PassportData _passport = null!; //паспортные данные

        //Свойства
        public string FullName
        {
            get => _fullName;
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                    throw new ArgumentException("ФИО не может быть пустым.", nameof(FullName));
                _fullName = value.Trim();
            }
        }

        public PassportData Passport
        {
            get => _passport;
            init => _passport = value ?? throw new ArgumentNullException(nameof(Passport));
        }

        //Конструктор с пометкой для JSON сериализации
        [JsonConstructor]
        public IndividualTenant(int id, string phone, string fullName, PassportData passport)
            : base(id, phone)
        {
            FullName = fullName;
            Passport = passport;
        }

        //Отображаемое имя
        public override string GetDisplayName()
        {
            return FullName;
        }

        //Краткая информация
        public override string Summary()
        {
            return $"Физ. лицо: {FullName} | ID: {Id} | Тел.: {Phone} | {Passport}";
        }

        //Строковое представление
        public override string ToString()
        {
            return $"{base.ToString()}, {Passport}";
        }
    }
}
