using CourseWork_LeasingAccountingSystem.Enums;
using CourseWork_LeasingAccountingSystem.Models;
using CourseWork_LeasingAccountingSystem.Services;
using System.Text.Json.Nodes;

// Счетчики успешных и неуспешных проверок.
int passed = 0, failed = 0;
// Проверка ожидаемого условия.
void Assert(bool ok, string detail = "Условие не выполнено")
{
    if (!ok) throw new Exception(detail);
}
// Проверка ожидаемого исключения.
void Reject<T>(Action action) where T : Exception
{
    try { action(); }
    catch (T) { return; }
    throw new Exception($"Ожидалось исключение {typeof(T).Name}");
}
// Запуск отдельного сценария с выводом результата.
void Test(string name, Action action)
{
    try { action(); passed++; Console.WriteLine($"PASS: {name}"); }
    catch (Exception ex) { failed++; Console.WriteLine($"FAIL: {name}: {ex}"); }
}

// Подготовка исходных тестовых данных.
var start = new DateTime(2026, 1, 1);
var end = new DateTime(2026, 12, 31);
var data = new LeaseData();
var a = new Building("Центральный", "Тестовая, 1", 2, 2, "111");
var b = new Building("Центральный", "Тестовая, 2", 3, 1, "222");
var room1 = new Room(101, 12.5, 1, FinishType.Standard, false);
var room2 = new Room(101, 20, 2, FinishType.Improved, true);
var room3 = new Room(102, 10, 2, FinishType.Euro, false);
var person = new IndividualTenant(1, "111", "Тестовый Арендатор", new PassportData("1234 567890", new DateTime(2020, 1, 1), "Тест"));
var legal = new LegalEntityTenant(2, "222", "Тестовая фирма", "Тестовый Директор", "Тестовый адрес", "Тестовый банк", "00000000000000000001", "1234567890");
data.AddBuilding(a);
data.AddBuilding(b);
a.AddRoom(room1);
a.AddRoom(room3);
b.AddRoom(room2);
data.AddTenant(person);
data.AddTenant(legal);

// Вспомогательный метод создания договора на одно помещение.
RentalContract Contract(string n, Tenant tenant, Room room, DateTime from, DateTime to, decimal amount = 100m)
{
    var c = new RentalContract(n, from, to, PaymentPeriod.Monthly, "", 0m, tenant);
    c.AddRentedRoom(new RentedRoomDetail(room, "Офис", RentalContract.CalculateLeaseMonths(from, to), amount));
    return c;
}

// Проверки корректности реквизитов и ограничений справочников.
Test("положительные ID арендаторов", () => Reject<ArgumentOutOfRangeException>(() => new IndividualTenant(0, "111", "Тест", person.Passport)));
Test("нечисловая и бесконечная площадь", () =>
{
    Reject<ArgumentOutOfRangeException>(() => new Room(5, double.NaN, 1, FinishType.Standard, false));
    Reject<ArgumentOutOfRangeException>(() => new Room(5, double.PositiveInfinity, 1, FinishType.Standard, false));
});
Test("ограничение этажности", () => Reject<ArgumentException>(() => b.AddRoom(new Room(5, 20, 4, FinishType.Standard, false))));
Test("лимит помещений", () => Reject<InvalidOperationException>(() => a.AddRoom(new Room(103, 10, 1, FinishType.Standard, false))));
Test("разные здания с одинаковым номером комнаты", () => Assert(room1.RoomId != Guid.Empty && room1.RoomId != room2.RoomId));
Test("повторный адрес здания", () => Reject<InvalidOperationException>(() => data.AddBuilding(new Building("Центр", "тестовая, 1", 1, 0, "111"))));
Test("паспорт с буквами и ИНН с буквами", () =>
{
    Reject<ArgumentException>(() => new PassportData("a1234567890", new DateTime(2020, 1, 1), "Тест"));
    Reject<ArgumentException>(() => new LegalEntityTenant(3, "1", "Тест", "Тест", "Тест", "Тест", "1", "abcdefghij"));
});
Test("дубли арендаторов", () => Reject<InvalidOperationException>(() => data.AddTenant(new IndividualTenant(4, "333", "Другой", person.Passport))));
Test("обратные даты", () => Reject<ArgumentException>(() => new RentalContract("Д", end, start, PaymentPeriod.Monthly, "", 0, person)));
Test("корректный календарный срок", () =>
{
    Assert(RentalContract.CalculateLeaseMonths(start, end) == 12);
    Assert(RentalContract.CalculateLeaseMonths(start, start) == 1);
});
// Проверки договора с несколькими помещениями, суммы и пересечения сроков.
var first = Contract("Д-001", person, room1, start, end, 1000m);
first.AddRentedRoom(new RentedRoomDetail(room3, "Склад", 12, 500m));
Test("несколько помещений и итог", () =>
{
    data.AddContract(first);
    Assert(first.TotalAmount == 1500m);
    Assert(first.IsActiveOn(start) && first.IsActiveOn(end) && !first.IsActiveOn(end.AddDays(1)));
});
Test("повтор помещения внутри договора", () => Reject<ArgumentException>(() =>
    first.AddRentedRoom(new RentedRoomDetail(room1, "Склад", 12, 100m))));
Test("дубли номера договора", () => Reject<InvalidOperationException>(() =>
    data.AddContract(Contract("д-001", legal, room2, start, end))));
Test("одновременная аренда одного помещения запрещена", () =>
    Reject<InvalidOperationException>(() => data.AddContract(Contract("Д-002", legal, room1, end, end.AddDays(1)))));
Test("срок начинается на следующий день — разрешено", () =>
    data.AddContract(Contract("Д-002", legal, room1, end.AddDays(1), end.AddMonths(1))));
Test("одинаковый номер комнаты в другом здании — разрешено", () =>
    data.AddContract(Contract("Д-003", legal, room2, start, end)));
Test("защита связей при удалении", () =>
{
    Reject<InvalidOperationException>(() => data.DeleteBuilding(a));
    Reject<InvalidOperationException>(() => data.DeleteRoom(a, room1));
    Reject<InvalidOperationException>(() => data.DeleteTenant(person));
});
Test("пустой договор не допускается", () => Reject<InvalidOperationException>(() =>
    data.AddContract(new RentalContract("Д-005", start, end, PaymentPeriod.Monthly, "", 0, person))));

// Независимый набор данных для проверки индивидуальных периодов и редактирования.
var advanced = new LeaseData();
var office = new Building("Центр", "Учебная, 1", 2, 2, "123");
var r1 = new Room(1, 25, 1, FinishType.Standard, false);
var r2 = new Room(2, 50, 2, FinishType.Improved, true);
office.AddRoom(r1); office.AddRoom(r2);
advanced.AddBuilding(office);
advanced.AddTenant(person);
advanced.AddTenant(legal);
var shortLease = new RentalContract("А-1", start, end, PaymentPeriod.Quarterly, "", 100m, person);
var shortEnd = new DateTime(2026, 3, 31);
shortLease.AddRentedRoom(new RentedRoomDetail(r1, "Склад", 3, 1000.01m));
shortLease.AddRentedRoom(new RentedRoomDetail(r2, "Офис", 12, 10000m));
Test("разные сроки внутри одного договора", () =>
{
    advanced.AddContract(shortLease);
    Assert(shortLease.RentedRooms[0].LeaseTermMonths == 3 && shortLease.RentedRooms[1].LeaseTermMonths == 12);
});
Test("период объекта не выходит за договор", () =>
{
    var c = new RentalContract("А-2", start, end, PaymentPeriod.Monthly, "", 0, person);
    Reject<ArgumentOutOfRangeException>(() => new RentedRoomDetail(r1, "Склад", 0, 100));
    Reject<ArgumentException>(() => c.AddRentedRoom(new RentedRoomDetail(r1, "Склад", 13, 100)));
});
Test("общая граница индивидуальных периодов конфликтует", () =>
{
    var c = new RentalContract("А-2", shortEnd, shortEnd.AddDays(10), PaymentPeriod.Monthly, "", 0, legal);
    c.AddRentedRoom(new RentedRoomDetail(r1, "Офис", 1, 100));
    Reject<InvalidOperationException>(() => advanced.AddContract(c));
});
var secondLease = new RentalContract("А-2", shortEnd.AddDays(1), shortEnd.AddMonths(1), PaymentPeriod.Monthly, "", 0, legal);
secondLease.AddRentedRoom(new RentedRoomDetail(r1, "Офис", 1, 500.01m));
Test("свободное помещение можно сдать до конца другого договора", () =>
{
    advanced.AddContract(secondLease);
    Assert(advanced.Contracts.Count == 2);
});
Test("занятость на конкретную дату и на интервал", () =>
{
    var date = new DateTime(2026, 5, 1);
    var list = advanced.GetOccupancy(date, date);
    Assert(!list.Single(x => x.RoomNumber == 1).IsBusy);
    Assert(list.Single(x => x.RoomNumber == 2).IsBusy);
    Assert(advanced.GetOccupancy(shortEnd, date).Single(x => x.RoomNumber == 1).IsBusy);
    Reject<ArgumentException>(() => advanced.GetOccupancy(date, shortEnd));
});
Test("полная стоимость договора без штрафа", () =>
{
    Assert(shortLease.TotalAmount == 11000.01m);
});
Test("индивидуальный срок: неполный месяц и високосный февраль", () =>
{
    var from = new DateTime(2028, 1, 31);
    var to = new DateTime(2028, 4, 2);
    Assert(RentalContract.CalculateRoomEndDate(from, to, 1) == new DateTime(2028, 2, 28));
    Assert(RentalContract.CalculateRoomEndDate(from, to, 2) == new DateTime(2028, 3, 30));
    Assert(RentalContract.CalculateRoomEndDate(from, to, 3) == to);
    Assert(RentalContract.CalculateRoomEndDate(from, from.AddDays(5), 1) == from.AddDays(5));
});
// Проверки редактирования и сохранения связей.
Test("редактирование договора без конфликта с самим собой", () =>
{
    var updated = new RentalContract("А-1", start, end, PaymentPeriod.SemiAnnual, "Изменено", 0, person);
    foreach (var d in shortLease.RentedRooms)
        updated.AddRentedRoom(new RentedRoomDetail(d.Room, d.RentPurpose, d.LeaseTermMonths, d.RentAmount));
    advanced.ReplaceContract(shortLease, updated);
    Assert(advanced.Contracts[0] == updated);
    var conflict = new RentalContract("А-1", start, end, PaymentPeriod.Monthly, "", 0, person);
    conflict.AddRentedRoom(new RentedRoomDetail(r1, "Склад", 12, 100));
    Reject<InvalidOperationException>(() => advanced.ReplaceContract(updated, conflict));
    Assert(advanced.Contracts[0] == updated);
});
Test("изменение помещения сохраняет ID и ссылки договоров", () =>
{
    var replacement = new Room(10, 30, 1, FinishType.Euro, true);
    advanced.ReplaceRoom(office, r1, replacement);
    Assert(replacement.RoomId == r1.RoomId);
    Assert(advanced.Contracts.SelectMany(c => c.RentedRooms)
        .Where(d => d.Room.RoomId == r1.RoomId).All(d => ReferenceEquals(d.Room, replacement)));
    Reject<ArgumentException>(() => advanced.ReplaceRoom(office, replacement,
        new Room(2, 30, 1, FinishType.Standard, false)));
});
Test("изменение арендатора сохраняет договоры", () =>
{
    var replacement = new IndividualTenant(person.Id, "987", "Новое ФИО", person.Passport);
    advanced.ReplaceTenant(person, replacement);
    Assert(ReferenceEquals(advanced.Contracts[0].Tenant, replacement));
    Assert(advanced.FindTenants("новое", 1).Single() == replacement);
    Assert(!advanced.FindTenants("новое", 2).Any());
    Assert(advanced.FindContracts("новое").Single() == advanced.Contracts[0]);
});
Test("редактирование здания сохраняет помещения", () =>
{
    var replacement = new Building("Другой район", "Учебная, 3", 3, 3, "321", office.Rooms);
    advanced.ReplaceBuilding(office, replacement);
    Assert(advanced.Buildings[0].Address == "Учебная, 3");
    Assert(ReferenceEquals(advanced.Buildings[0].Rooms[0], advanced.Contracts[0].RentedRooms[0].Room));
});
Test("несколько договоров одного арендатора", () =>
{
    var c = new RentalContract("А-3", end.AddDays(1), end.AddMonths(1), PaymentPeriod.Monthly, "", 0, advanced.Tenants[0]);
    c.AddRentedRoom(new RentedRoomDetail(advanced.Buildings[0].Rooms[0], "Офис", 1, 100));
    advanced.AddContract(c);
    Assert(advanced.Contracts.Count(x => x.Tenant.Id == person.Id) == 2);
});

// Проверки сохранения и загрузки во временной папке, без изменения рабочих данных.
string dir = Path.Combine(Path.GetTempPath(), "lease-tests-" + Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(dir);
try
{
    var path = Path.Combine(dir, "test.json");
    var service = new JsonDataService(path);
    Test("JSON: помещения, позиции и производные типы сохраняются", () =>
    {
        service.Save(data);
        var loaded = service.Load();
        Assert(loaded.Buildings.Count == 2 && loaded.Buildings[0].Rooms.Count == 2);
        Assert(loaded.Tenants[0] is IndividualTenant && loaded.Tenants[1] is LegalEntityTenant);
        Assert(loaded.Contracts.Count == 3 && loaded.Contracts[0].RentedRooms.Count == 2);
        Assert(loaded.Contracts[0].TotalAmount == 1500m);
        Assert(ReferenceEquals(loaded.Contracts[0].Tenant, loaded.Tenants[0]));
        Assert(ReferenceEquals(loaded.Contracts[0].RentedRooms[0].Room, loaded.Buildings[0].Rooms[0]));
        Assert(loaded.Buildings[0].Rooms[0].RoomId == room1.RoomId);
    });
    Test("резервная копия предыдущего сохранения", () =>
    {
        var before = File.ReadAllText(path);
        service.Save(data);
        Assert(File.ReadAllText(path + ".bak") == before);
    });
    Test("загрузка старого формата без RoomId", () =>
    {
        var json = JsonNode.Parse(File.ReadAllText(path))!;
        void RemoveIds(JsonNode? n)
        {
            if (n is JsonObject obj)
            {
                obj.Remove("RoomId");
                foreach (var child in obj.ToList()) RemoveIds(child.Value);
            }
            else if (n is JsonArray arr)
                foreach (var child in arr) RemoveIds(child);
        }
        RemoveIds(json);
        var old = Path.Combine(dir, "old.json");
        File.WriteAllText(old, json.ToJsonString());
        var loaded = new JsonDataService(old).Load();
        Assert(ReferenceEquals(loaded.Contracts[0].RentedRooms[0].Room, loaded.Buildings[0].Rooms[0]));
        Assert(loaded.Buildings[0].Rooms[0].RoomId != Guid.Empty);
    });
    Test("сохранение и загрузка индивидуальных сроков и изменённых связей", () =>
    {
        var path2 = Path.Combine(dir, "advanced.json");
        var svc = new JsonDataService(path2);
        svc.Save(advanced);
        var loaded = svc.Load();
        Assert(loaded.Contracts[0].RentedRooms[0].RentEndDate == shortEnd);
        Assert(loaded.Contracts[0].TotalAmount == 11000.01m);
        Assert(loaded.Contracts[0].TenantName == "Новое ФИО");
        Assert(loaded.Contracts[0].RentedRooms[0].Room.RoomNumber == 10);
        Assert(loaded.GetOccupancy(new DateTime(2026, 5, 1), new DateTime(2026, 5, 1))
            .Single(r => r.RoomNumber == 10).Status == "Свободно");
    });
    Test("JSON хранит срок в месяцах, даты позиции вычисляются при загрузке", () =>
    {
        var json = JsonNode.Parse(File.ReadAllText(path))!;
        var item = json["Contracts"]![0]!["RentedRoomsStorage"]![0]!.AsObject();
        Assert(item.ContainsKey("LeaseTermMonths"));
        Assert(!item.ContainsKey("RentStartDate") && !item.ContainsKey("RentEndDate"));
        var loaded = service.Load();
        Assert(loaded.Contracts[0].RentedRooms.All(d => d.RentStartDate == start && d.RentEndDate == end));
    });
    Test("неполный объект JSON не считается пустой базой", () =>
    {
        var incomplete = Path.Combine(dir, "incomplete.json");
        File.WriteAllText(incomplete, "{}");
        Reject<System.Text.Json.JsonException>(() => new JsonDataService(incomplete).Load());
    });
    Test("повреждённый JSON не перезаписывается при загрузке", () =>
    {
        var damaged = Path.Combine(dir, "damaged.json");
        File.WriteAllText(damaged, "{");
        Reject<System.Text.Json.JsonException>(() => new JsonDataService(damaged).Load());
        Assert(File.ReadAllText(damaged) == "{");
    });
}
finally
{
    // Удаление временных файлов после тестов.
    Directory.Delete(dir, true);
}

Console.WriteLine($"Итого: PASS {passed}, FAIL {failed}");
return failed == 0 ? 0 : 1;
