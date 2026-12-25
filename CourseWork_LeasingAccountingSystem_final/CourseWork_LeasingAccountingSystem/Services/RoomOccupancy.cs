namespace CourseWork_LeasingAccountingSystem.Services
{
    // Результат выборки сведений о занятости отдельного помещения.
    public record RoomOccupancy(string Address, int RoomNumber, int Floor, double Area, bool IsBusy, string Contracts)
    {
        public string Status => IsBusy ? "Занято" : "Свободно";
    }
}
