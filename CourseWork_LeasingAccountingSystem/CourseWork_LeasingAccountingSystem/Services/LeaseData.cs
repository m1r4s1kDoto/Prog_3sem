using CourseWork_LeasingAccountingSystem.Models;
using System.Collections.Generic;

namespace CourseWork_LeasingAccountingSystem.Services
{
    /// Корневой контейнер данных системы для сохранения и загрузки между запусками.
    public class LeaseData
    {
        public List<Building> Buildings { get; set; } = new(); //Список зданий и их помещений
        public List<Tenant> Tenants { get; set; } = new(); //Список арендаторов
        public List<RentalContract> Contracts { get; set; } = new(); //Список договоров аренды
    }
}