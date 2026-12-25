using System;
using System.Text.Json.Serialization;

namespace CourseWork_LeasingAccountingSystem.Models
{
    // Юр. лицо
    public class LegalEntityTenant : Tenant
    {
        // Закрытые поля для хранения информации
        private string _companyName = string.Empty;
        private string _directorFullName = string.Empty;
        private string _legalAddress = string.Empty;
        private string _bankName = string.Empty;
        private string _checkingAccount = string.Empty;
        private string _inn = string.Empty;

        // Свойства
        // Название компании
        public string CompanyName
        {
            get => _companyName;
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                    throw new ArgumentException("Название организации не может быть пустым.", nameof(CompanyName));
                _companyName = value.Trim();
            }
        }

        // ФИО директора
        public string DirectorFullName
        {
            get => _directorFullName;
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                    throw new ArgumentException("ФИО руководителя не может быть пустым.", nameof(DirectorFullName));
                _directorFullName = value.Trim();
            }
        }

        // Юр. адрес
        public string LegalAddress
        {
            get => _legalAddress;
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                    throw new ArgumentException("Юридический адрес не может быть пустым.", nameof(LegalAddress));
                _legalAddress = value.Trim();
            }
        }

        // Наименование банка
        public string BankName
        {
            get => _bankName;
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                    throw new ArgumentException("Банк не может быть пустым.", nameof(BankName));
                _bankName = value.Trim();
            }
        }

        // Расчетный счет организации
        public string CheckingAccount
        {
            get => _checkingAccount;
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                    throw new ArgumentException("Расчётный счёт не может быть пустым.", nameof(CheckingAccount));
                _checkingAccount = value.Trim();
            }
        }

        // ИНН организации (10 или 12 символов)
        public string Inn
        {
            get => _inn;
            init
            {
                string cleaned = (value ?? string.Empty).Trim();
                if (cleaned.Length is not (10 or 12) || cleaned.Any(c => c < '0' || c > '9'))
                    throw new ArgumentException("ИНН должен содержать 10 или 12 цифр.", nameof(Inn));
                _inn = cleaned;
            }
        }

        // Конструктор c пометкой для JSON сериализации
        [JsonConstructor]
        public LegalEntityTenant(
            int id,
            string phone,
            string companyName,
            string directorFullName,
            string legalAddress,
            string bankName,
            string checkingAccount,
            string inn)
            : base(id, phone)
        {
            CompanyName = companyName;
            DirectorFullName = directorFullName;
            LegalAddress = legalAddress;
            BankName = bankName;
            CheckingAccount = checkingAccount;
            Inn = inn;
        }

        // Отображаемое имя
        public override string GetDisplayName()
        {
            return CompanyName;
        }

        // Краткая информация
        [JsonIgnore]
        public override string Summary =>
                    $"Юр. лицо: {CompanyName} (ИНН {Inn}) | Директор: {DirectorFullName} | Тел.: {Phone}";

        // Строковое представление
        public override string ToString()
        {
            return $"{base.ToString()}, ИНН {Inn}, дир. {DirectorFullName}, счёт {CheckingAccount} ({BankName})";
        }
    }
}
