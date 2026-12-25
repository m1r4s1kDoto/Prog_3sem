namespace CourseWork_LeasingAccountingSystem.Interfaces
{
    // Контракт для объектов, поддерживающих расчет итоговой суммы аренды
    public interface IRentCalculable
    {
        decimal GetTotalRentAmount(); // возвращает общую сумму аренды
    }
}
