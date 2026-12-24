using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace CourseWork_LeasingAccountingSystem.Services
{
    //Сервис сериализации и десериализации данных системы в JSON-файл
    public class JsonDataService
    {
        private readonly string _filePath;
        private readonly JsonSerializerOptions _options;

        //Инициализация сервиса работы с JSON-файлом данных
        public JsonDataService(string? filePath = null)
        {
            _filePath = filePath ?? Path.Combine(AppContext.BaseDirectory, "lease_data.json");
            _options = new JsonSerializerOptions
            {
                WriteIndented = true,
                PropertyNameCaseInsensitive = true,
                PreferredObjectCreationHandling = JsonObjectCreationHandling.Populate,
                Converters = { new JsonStringEnumConverter() }
            };
        }

        //Путь к файлу хранения данных
        public string FilePath => _filePath;

        //Сохранение состояния системы в JSON-файл
        public void Save(LeaseData data)
        {
            string? dir = Path.GetDirectoryName(_filePath);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);

            File.WriteAllText(_filePath, JsonSerializer.Serialize(data, _options));
        }

        // Загрузка данных из JSON-файла или возвращение пустой модели, если файл отсутствует
        public LeaseData Load()
        {
            if (!File.Exists(_filePath))
                return new LeaseData();

            string json = File.ReadAllText(_filePath);
            return JsonSerializer.Deserialize<LeaseData>(json, _options) ?? new LeaseData();
        }
    }
}
