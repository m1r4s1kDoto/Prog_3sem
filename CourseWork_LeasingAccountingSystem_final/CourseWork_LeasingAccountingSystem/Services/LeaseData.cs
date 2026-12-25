using CourseWork_LeasingAccountingSystem.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;

namespace CourseWork_LeasingAccountingSystem.Services
{
    // Корневой контейнер: бизнес-правила общие для интерфейса и файлов.
    public class LeaseData
    {
        // Справочники зданий, арендаторов и зарегистрированных договоров.
        [JsonRequired]
        public List<Building> Buildings { get; set; } = new();
        [JsonRequired]
        public List<Tenant> Tenants { get; set; } = new();
        [JsonRequired]
        public List<RentalContract> Contracts { get; set; } = new();

        // Добавление здания с проверкой уникальности адреса.
        public void AddBuilding(Building building)
        {
            ArgumentNullException.ThrowIfNull(building);
            if (Buildings.Any(b => SameText(b.Address, building.Address)))
                throw new InvalidOperationException("Здание с таким адресом уже существует.");
            Buildings.Add(building);
        }

        // Добавление арендатора с проверкой ID и реквизитов.
        public void AddTenant(Tenant tenant)
        {
            ArgumentNullException.ThrowIfNull(tenant);
            if (Tenants.Any(t => t.Id == tenant.Id))
                throw new InvalidOperationException("Идентификатор арендатора уже используется.");
            if (Tenants.Any(t => SameTenantDocument(t, tenant)))
                throw new InvalidOperationException("Арендатор с такими паспортными данными или ИНН уже существует.");
            Tenants.Add(tenant);
        }

        // Получение следующего идентификатора арендатора.
        public int NextTenantId() => checked(Tenants.Select(t => t.Id).DefaultIfEmpty(0).Max() + 1);

        // Поиск первого свободного регистрационного номера договора.
        public string NextContractNumber()
        {
            int n = 1;
            while (Contracts.Any(c => SameText(c.ContractNumber, $"Д-{n:000}"))) n++;
            return $"Д-{n:000}";
        }

        // Проверка договора. При редактировании не сравниваем его с исходной записью.
        public void CheckContract(RentalContract contract, RentalContract? original = null)
        {
            ArgumentNullException.ThrowIfNull(contract);
            ValidateContract(contract, Contracts.Where(c => !ReferenceEquals(c, original)));
            if (decimal.Round(contract.PenaltyAmount, 2) != contract.PenaltyAmount ||
                contract.RentedRooms.Any(d => decimal.Round(d.RentAmount, 2) != d.RentAmount))
                throw new InvalidOperationException("Денежные суммы должны содержать не более двух знаков после запятой.");
        }

        // Регистрация договора после проверки.
        public void AddContract(RentalContract contract)
        {
            CheckContract(contract);
            Contracts.Add(contract);
        }

        // Обновление выполняется только после проверки; ID и связи сохраняются.
        public void ReplaceBuilding(Building original, Building replacement)
        {
            int index = Buildings.IndexOf(original);
            if (index < 0) throw new InvalidOperationException("Здание не найдено.");
            if (Buildings.Any(b => !ReferenceEquals(b, original) && SameText(b.Address, replacement.Address)))
                throw new InvalidOperationException("Здание с таким адресом уже существует.");
            if (original.Rooms.Count != replacement.Rooms.Count ||
                !original.Rooms.All(r => replacement.Rooms.Any(n => ReferenceEquals(r, n))))
                throw new InvalidOperationException("При редактировании здания нельзя терять помещения.");
            Buildings[index] = replacement;
        }

        // Замена помещения и обновление ссылок на него в договорах.
        public void ReplaceRoom(Building building, Room original, Room replacement)
        {
            if (!Buildings.Contains(building)) throw new InvalidOperationException("Здание не найдено.");
            if (Buildings.SelectMany(b => b.Rooms).Any(r => ReferenceEquals(r, replacement)))
                throw new InvalidOperationException("Новое помещение уже находится в справочнике.");
            building.ReplaceRoom(original, replacement);
            foreach (var detail in Contracts.SelectMany(c => c.RentedRooms).Where(d => d.Room.RoomId == original.RoomId))
                detail.RebindRoom(replacement);
        }

        // Замена реквизитов арендатора без изменения ID и категории.
        public void ReplaceTenant(Tenant original, Tenant replacement)
        {
            int index = Tenants.IndexOf(original);
            if (index < 0 || replacement.Id != original.Id || replacement.GetType() != original.GetType())
                throw new InvalidOperationException("Нельзя менять ID или категорию арендатора.");
            if (Tenants.Any(t => !ReferenceEquals(t, original) && SameTenantDocument(t, replacement)))
                throw new InvalidOperationException("Такой паспорт или ИНН уже используется.");
            Tenants[index] = replacement;
            foreach (var contract in Contracts.Where(c => c.Tenant.Id == original.Id))
                contract.RebindTenant(replacement);
        }

        // Замена договора только после успешной проверки нового варианта.
        public void ReplaceContract(RentalContract original, RentalContract replacement)
        {
            int index = Contracts.IndexOf(original);
            if (index < 0) throw new InvalidOperationException("Договор не найден.");
            CheckContract(replacement, original);
            Contracts[index] = replacement;
        }

        // Для каждого помещения находим договоры, пересекающие выбранный интервал.
        public IReadOnlyList<RoomOccupancy> GetOccupancy(DateTime start, DateTime end)
        {
            if (start.Date > end.Date) throw new ArgumentException("Начало периода позже окончания.");
            return Buildings.SelectMany(b => b.Rooms.Select(r =>
            {
                var busy = Contracts.Where(c => c.RentedRooms.Any(d =>
                    d.Room.RoomId == r.RoomId && d.Overlaps(start, end))).ToList();
                return new RoomOccupancy(b.Address, r.RoomNumber, r.FloorNumber, r.UsefulArea,
                    busy.Count > 0, string.Join("; ", busy.Select(c => $"{c.ContractNumber} — {c.TenantName}")));
            })).ToList();
        }

        // Поиск арендаторов по реквизитам с учетом категории.
        public IEnumerable<Tenant> FindTenants(string query, int category = 0) =>
            Tenants.Where(t => (category == 0 || category == 1 && t is IndividualTenant ||
                category == 2 && t is LegalEntityTenant) &&
                (Matches(t.GetDisplayName(), query) || Matches(t.Phone, query) ||
                 Matches(t.Id.ToString(), query) || t is LegalEntityTenant legal && Matches(legal.Inn, query)));

        // Поиск договоров по номеру, арендатору и текущему статусу.
        public IEnumerable<RentalContract> FindContracts(string query, int status = 0) =>
            Contracts.Where(c => (Matches(c.ContractNumber, query) || Matches(c.TenantName, query)) &&
                (status == 0 || status == 1 && c.IsActiveOn(DateTime.Today) ||
                 status == 2 && c.EndDate < DateTime.Today || status == 3 && c.StartDate > DateTime.Today));

        // Поиск подстроки без учета регистра.
        public static bool Matches(string value, string query) =>
            value.Contains((query ?? "").Trim(), StringComparison.OrdinalIgnoreCase);

        // Удаление договора из списка.
        public void DeleteContract(RentalContract contract) => Contracts.Remove(contract);

        // Запрет удаления здания, если хотя бы одно его помещение есть в договоре.
        public void DeleteBuilding(Building building)
        {
            if (building.Rooms.Any(r => Contracts.Any(c => c.HasRoom(r.RoomId))))
                throw new InvalidOperationException("Нельзя удалить здание, помещения которого указаны в договорах.");
            Buildings.Remove(building);
        }

        // Запрет удаления помещения, на которое ссылается договор.
        public void DeleteRoom(Building building, Room room)
        {
            if (Contracts.Any(c => c.HasRoom(room.RoomId)))
                throw new InvalidOperationException("Нельзя удалить помещение, указанное в договоре.");
            building.RemoveRoom(room);
        }

        // Запрет удаления арендатора, если у него есть договоры.
        public void DeleteTenant(Tenant tenant)
        {
            if (Contracts.Any(c => c.Tenant.Id == tenant.Id))
                throw new InvalidOperationException("Нельзя удалить арендатора, указанного в договоре.");
            Tenants.Remove(tenant);
        }

        // Сравнение строк без учета регистра и пробелов по краям.
        private static bool SameText(string a, string b) =>
            string.Equals(a.Trim(), b.Trim(), StringComparison.OrdinalIgnoreCase);

        // Идентификация арендатора по паспорту или ИНН.
        private static bool SameTenantDocument(Tenant a, Tenant b) =>
            (a is IndividualTenant ai && b is IndividualTenant bi && ai.Passport.SeriesAndNumber == bi.Passport.SeriesAndNumber) ||
            (a is LegalEntityTenant al && b is LegalEntityTenant bl && al.Inn == bl.Inn);

        // Проверка уникальности договора, принадлежности объектов и сроков аренды.
        private void ValidateContract(RentalContract contract, IEnumerable<RentalContract> previous)
        {
            var others = previous.ToList();
            if (others.Any(c => SameText(c.ContractNumber, contract.ContractNumber)))
                throw new InvalidOperationException($"Договор №{contract.ContractNumber} уже существует.");
            if (!Tenants.Any(t => ReferenceEquals(t, contract.Tenant)))
                throw new InvalidOperationException("Арендатор договора отсутствует в справочнике.");
            if (contract.RentedRooms.Count == 0)
                throw new InvalidOperationException("В договоре должно быть хотя бы одно помещение.");
            // Множество ID позволяет обнаружить повтор помещения внутри договора.
            var ids = new HashSet<Guid>();
            foreach (var detail in contract.RentedRooms)
            {
                if (detail.Room.RoomId == Guid.Empty || !Buildings.SelectMany(b => b.Rooms).Any(r => ReferenceEquals(r, detail.Room)))
                    throw new InvalidOperationException("Помещение договора отсутствует в справочнике.");
                if (!ids.Add(detail.Room.RoomId))
                    throw new InvalidOperationException("Помещение повторяется в договоре.");
                if (detail.RentStartDate < contract.StartDate || detail.RentEndDate > contract.EndDate ||
                    detail.RentStartDate > detail.RentEndDate)
                    throw new InvalidOperationException("Период помещения выходит за срок договора.");
                // Проверяем пересечение индивидуальных сроков только одного и того же помещения.
                if (others.SelectMany(c => c.RentedRooms).Any(d =>
                    d.Room.RoomId == detail.Room.RoomId && d.Overlaps(detail.RentStartDate, detail.RentEndDate)))
                    throw new InvalidOperationException($"Помещение №{detail.Room.RoomNumber} уже сдано на указанный период.");
            }
            _ = contract.TotalAmount;
        }

        // После JSON объекты в договорах были отдельными копиями. Восстанавливаем ссылки
        // по ID. В старом формате без RoomId используем только однозначное совпадение.
        public void RestoreReferencesAndValidate()
        {
            if (Buildings == null || Tenants == null || Contracts == null ||
                Buildings.Any(b => b == null) || Tenants.Any(t => t == null) || Contracts.Any(c => c == null))
                throw new InvalidOperationException("Некорректная структура файла данных.");
            if (Buildings.GroupBy(b => b.Address, StringComparer.OrdinalIgnoreCase).Any(g => g.Count() > 1))
                throw new InvalidOperationException("В файле есть повторяющиеся адреса зданий.");
            if (Tenants.GroupBy(t => t.Id).Any(g => g.Count() > 1))
                throw new InvalidOperationException("В файле есть повторяющиеся ID арендаторов.");
            for (int i = 0; i < Tenants.Count; i++)
                if (Tenants.Take(i).Any(t => SameTenantDocument(t, Tenants[i])))
                    throw new InvalidOperationException("В файле есть повторяющиеся данные арендаторов.");
            // Проверяем уникальность идентификаторов помещений во всех зданиях.
            var rooms = Buildings.SelectMany(b => b.Rooms).ToList();
            foreach (var room in rooms) room.EnsureId();
            if (rooms.GroupBy(r => r.RoomId).Any(g => g.Count() > 1))
                throw new InvalidOperationException("В файле есть повторяющиеся ID помещений.");
            var previous = new List<RentalContract>();
            foreach (var contract in Contracts)
            {
                var tenant = Tenants.SingleOrDefault(t => t.Id == contract.Tenant.Id);
                if (tenant == null || !SameTenantDocument(tenant, contract.Tenant))
                    throw new InvalidOperationException($"Не удалось восстановить арендатора договора №{contract.ContractNumber}.");
                contract.RebindTenant(tenant);
                foreach (var detail in contract.RentedRooms)
                {
                    var embedded = detail.Room;
                    // Ищем исходное помещение по ID, а при его отсутствии — по реквизитам.
                    var matches = embedded.RoomId != Guid.Empty
                        ? rooms.Where(r => r.RoomId == embedded.RoomId).ToList()
                        : rooms.Where(r => r.RoomNumber == embedded.RoomNumber &&
                            r.FloorNumber == embedded.FloorNumber && r.UsefulArea == embedded.UsefulArea &&
                            r.FinishType == embedded.FinishType && r.HasPhone == embedded.HasPhone).ToList();
                    if (matches.Count != 1)
                        throw new InvalidOperationException($"Неоднозначное или отсутствующее помещение в договоре №{contract.ContractNumber}. Проверьте исходный JSON.");
                    detail.RebindRoom(matches[0]);
                }
                // Сверяем восстановленный договор с ранее проверенными договорами.
                ValidateContract(contract, previous);
                previous.Add(contract);
            }
        }
    }
}
