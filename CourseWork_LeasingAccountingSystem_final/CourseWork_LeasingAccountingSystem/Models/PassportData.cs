using System;
using System.Linq;
using System.Text.Json.Serialization;

namespace CourseWork_LeasingAccountingSystem.Models
{
    // Паспортные данные физ. лица
    public class PassportData
    {
        // Закрытые поля для хранения информации
        private string _seriesAndNumber = string.Empty;
        private DateTime _issueDate;
        private string _issuedBy = string.Empty;

        // Свойства
        // Серия и номер
        public string SeriesAndNumber
        {
            get => _seriesAndNumber;
            init => _seriesAndNumber = ValidateSeriesAndNumber(value);
        }

        // Дата выдачи
        public DateTime IssueDate
        {
            get => _issueDate;
            init
            {
                if (value.Date > DateTime.Today || value == default)
                    throw new ArgumentOutOfRangeException(nameof(IssueDate), "Укажите корректную дату выдачи паспорта (не в будущем).");
                _issueDate = value;
            }
        }

        // Кем выдан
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

        // Конструктор c пометкой для JSON сериализации
        [JsonConstructor]
        public PassportData(string seriesAndNumber, DateTime issueDate, string issuedBy)
        {
            SeriesAndNumber = seriesAndNumber;
            IssueDate = issueDate;
            IssuedBy = issuedBy;
        }

        // Метод для проверки и форматирования серии и номера
        private static string ValidateSeriesAndNumber(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException("Серия и номер паспорта не могут быть пустыми.", nameof(value));

            if (value.Any(c => (c < '0' || c > '9') && !char.IsWhiteSpace(c)))
                throw new ArgumentException("Допустимы только цифры и пробелы.", nameof(value));
            string digitsOnly = new string(value.Where(c => c >= '0' && c <= '9').ToArray()); // сбор цифр в строке

            if (digitsOnly.Length != 10)
                throw new ArgumentException("Серия и номер паспорта должны содержать 10 цифр (4 серии + 6 номера).", nameof(value));

            string series = digitsOnly[..4]; // серия
            string number = digitsOnly[4..]; // номер

            if (series == "0000" || number == "000000")
                throw new ArgumentException("Серия или номер паспорта не могут состоять только из нулей.", nameof(value));

            return $"{series} {number}";
        }

        // Строковое представление
        public override string ToString()
        {
            return $"паспорт: {SeriesAndNumber}, выдан {IssueDate:dd.MM.yyyy} ({IssuedBy})";
        }
    }
}
