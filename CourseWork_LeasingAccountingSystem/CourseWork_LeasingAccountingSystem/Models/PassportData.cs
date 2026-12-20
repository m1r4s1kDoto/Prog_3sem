using System;
using System.Linq;
using System.Text.Json.Serialization;

namespace CourseWork_LeasingAccountingSystem.Models
{
    //Паспортные данные физ. лица
    public class PassportData
    {
        //Закрытые поля для хранения информации
        private string _seriesAndNumber; //серия и номер
        private DateTime _issueDate; //дата выдочи
        private string _issuedBy = string.Empty; //кем выдан

        //Свойства
        public string SeriesAndNumber
        {
            get => _seriesAndNumber;
            init => _seriesAndNumber = ValidateSeriesAndNumber(value);
        }

        public DateTime IssueDate
        {
            get => _issueDate;
            init
            {
                if (value >  DateTime.Today)
                    throw new ArgumentOutOfRangeException(nameof(IssueDate), "Дата выдачи паспорта не может быть в будущем.");
                _issueDate = value;
            }
        }

        public string IssuedBy
        {
            get => _issuedBy;
            init
            {
                if (string.IsNullOrWhiteSpace(value))
                    throw new ArgumentException("Поле 'Кем выдан' не может быть пустым.", nameof(IssuedBy));
                _issuedBy = value.Trim();
            }
        }

        //Конструктор c пометкой для JSON сериализации
        [JsonConstructor]
        public PassportData(string seriesAndNumber, DateTime issueDate, string issuedBy)
        {
            SeriesAndNumber = seriesAndNumber;
            IssueDate = issueDate;
            IssuedBy = issuedBy;
        }

        //Метод для проверки и форматирования серии и номера
        private static string ValidateSeriesAndNumber(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException("Серия и номер паспорта не могут быть пустыми.", nameof(value));

            string digitsOnly = new string(value.Where(char.IsDigit).ToArray()); //сбор цифр в строке

            if (digitsOnly.Length != 10)
                throw new ArgumentException("Серия и номер паспорта должны содержать 10 цифр (4 серии + 6 номера).", nameof(value));

            string series = digitsOnly[..4]; //серия
            string number = digitsOnly[4..]; //номер

            if (series == "0000" || number == "000000")
                throw new ArgumentException("Серия или номер паспорта не могут состоять только из нулей.", nameof(value));

            return $"{series} {number}";
        }
    }
}
