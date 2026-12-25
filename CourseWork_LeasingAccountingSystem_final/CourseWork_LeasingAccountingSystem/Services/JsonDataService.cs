using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace CourseWork_LeasingAccountingSystem.Services
{
    // Сервис сохранения и загрузки данных в JSON.
    public class JsonDataService
    {
        private readonly string _filePath;
        // Настройки JSON: отступы, регистр свойств и строковые значения перечислений.
        private readonly JsonSerializerOptions _options = new()
        {
            WriteIndented = true,
            PropertyNameCaseInsensitive = true,
            Converters = { new JsonStringEnumConverter(allowIntegerValues: false) }
        };

        // Формирование пути к файлу данных.
        public JsonDataService(string? filePath = null)
        {
            _filePath = Path.GetFullPath(filePath ?? Path.Combine(AppContext.BaseDirectory, "lease_data.json"));
        }

        public string FilePath => _filePath;

        // Записываем во временный файл рядом с исходным, затем заменяем.
        // Предыдущая успешная версия сохраняется как .bak.
        public void Save(LeaseData data)
        {
            ArgumentNullException.ThrowIfNull(data);
            data.RestoreReferencesAndValidate();
            Directory.CreateDirectory(Path.GetDirectoryName(_filePath)!);
            var temp = _filePath + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                File.WriteAllText(temp, JsonSerializer.Serialize(data, _options));
                if (File.Exists(_filePath))
                    File.Replace(temp, _filePath, _filePath + ".bak");
                else
                    File.Move(temp, _filePath);
            }
            // Удаляем временный файл, если сохранение завершилось не полностью.
            finally
            {
                if (File.Exists(temp)) File.Delete(temp);
            }
        }

        // Чтение файла и восстановление связей; при первом запуске создается пустой набор.
        public LeaseData Load()
        {
            if (!File.Exists(_filePath)) return new LeaseData();
            var data = JsonSerializer.Deserialize<LeaseData>(File.ReadAllText(_filePath), _options)
                ?? throw new JsonException("Файл данных не содержит объект.");
            data.RestoreReferencesAndValidate();
            return data;
        }
    }
}
