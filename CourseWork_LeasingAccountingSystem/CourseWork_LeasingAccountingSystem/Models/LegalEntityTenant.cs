using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json.Serialization;

namespace CourseWork_LeasingAccountingSystem.Models
{
    //Юр. лицо
    public class LegalEntityTenant : Tenant
    {
        //Закрытые поля для хранения информации
        private string _companyName = string.Empty; //название компании
        private string _directorFullName = string.Empty; //ФИО директора
        private string _legalAddress = string.Empty; //юр. адрес
        private string _bankName = string.Empty; //наименование банка
        private string _checkingAccount = string.Empty; //расчетный счет организации
        private string _inn = string.Empty; //ИНН организации (10 или 12 символов

        //Свойства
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

        public string Inn
        {
            get => _inn;
            init
            {
                string cleaned = (value ?? string.Empty).Trim();
                if (cleaned.Length is not (10 or 12))
                    throw new ArgumentException("ИНН должен содержать 10 или 12 символов.", nameof(Inn));
                _inn = cleaned;
            }
        }

        //Конструктор c пометкой для JSON сериализации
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

        //Отображаемое имя
        public override string GetDisplayName()
        {
            return CompanyName;
        }

        //Краткая информация
        public override string Summary()
        {
            return $"Юр. лицо: {CompanyName} (ИНН {Inn}) | Директор: {DirectorFullName} | Тел.: {Phone}";
        }

        //Строковое представление
        public override string ToString()
        {
            return $"{base.ToString()}, ИНН {Inn}, дир. {DirectorFullName}, счёт {CheckingAccount} ({BankName})";
        }
    }
}
