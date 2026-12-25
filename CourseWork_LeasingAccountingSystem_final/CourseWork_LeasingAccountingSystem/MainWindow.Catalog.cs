using CourseWork_LeasingAccountingSystem.Enums;
using CourseWork_LeasingAccountingSystem.Models;
using CourseWork_LeasingAccountingSystem.Services;
using System;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace CourseWork_LeasingAccountingSystem
{
    public partial class MainWindow
    {
        // Признак готовности элементов окна к обработке событий.
        private bool _ready;
        // ID арендатора, выбранного для просмотра его договоров.
        private int? _tenantContractFilter;

        // Редактирование здания через ту же форму, что и при добавлении.
        private void EditBuilding_Click(object sender, RoutedEventArgs e)
        {
            if (BuildingsList.SelectedItem is not Building original) return;
            try
            {
                var dialog = new BuildingInputDialog(original) { Owner = this };
                if (dialog.ShowDialog() != true || dialog.ResultBuilding == null) return;
                _data.ReplaceBuilding(original, dialog.ResultBuilding);
                SaveChanges();
                BuildingsList.SelectedItem = dialog.ResultBuilding;
            }
            catch (Exception ex) { MessageBox.Show(this, ex.Message, "Ошибка"); }
        }

        // Редактирование выбранного помещения с заполнением его текущих реквизитов.
        private void EditRoom_Click(object sender, RoutedEventArgs e)
        {
            if (BuildingsList.SelectedItem is not Building building || RoomsGrid.SelectedItem is not Room original) return;
            var number = new TextBox { Text = original.RoomNumber.ToString() };
            var area = new TextBox { Text = original.UsefulArea.ToString(CultureInfo.InvariantCulture) };
            var floor = new TextBox { Text = original.FloorNumber.ToString() };
            var finish = new ComboBox
            {
                ItemsSource = Enum.GetValues<FinishType>().Select(v => new EnumOption<FinishType>(v, Room.GetFinishLabel(v))).ToList(),
                DisplayMemberPath = "Label", SelectedValuePath = "Value"
            };
            finish.SelectedValue = original.FinishType;
            var phone = new CheckBox { IsChecked = original.HasPhone };
            var grid = new Grid { Margin = new Thickness(14) };
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(140) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            AddRow(grid, 0, "Номер:", number);
            AddRow(grid, 1, "Площадь, м²:", area);
            AddRow(grid, 2, "Этаж:", floor);
            AddRow(grid, 3, "Вид отделки:", finish);
            AddRow(grid, 4, "Телефон:", phone);
            var dialog = new Window
            {
                Owner = this, Title = "Редактирование помещения", Width = 400,
                SizeToContent = SizeToContent.Height, WindowStartupLocation = WindowStartupLocation.CenterOwner,
                ResizeMode = ResizeMode.NoResize, Content = grid
            };
            var save = new Button { Content = "Сохранить", IsDefault = true, Padding = new Thickness(8, 4, 8, 4) };
            AddRow(grid, 5, "", save);
            AddRow(grid, 6, "", new Button { Content = "Отмена", IsCancel = true, Padding = new Thickness(8, 4, 8, 4) });
            // Проверка введенных данных и замена помещения с сохранением его ID.
            save.Click += (_, _) =>
            {
                try
                {
                    if (!int.TryParse(number.Text, out int n) || !int.TryParse(floor.Text, out int f) ||
                        !double.TryParse(area.Text.Trim().Replace(',', '.'), NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign,
                        CultureInfo.InvariantCulture, out double a) || finish.SelectedValue is not FinishType type)
                        throw new FormatException("Проверьте номер, этаж, площадь и отделку.");
                    var replacement = new Room(n, a, f, type, phone.IsChecked == true);
                    _data.ReplaceRoom(building, original, replacement);
                    dialog.DialogResult = true;
                }
                catch (Exception ex) { MessageBox.Show(dialog, ex.Message, "Ошибка"); }
            };
            if (dialog.ShowDialog() == true) SaveChanges();
        }

        // Выбор формы редактирования в зависимости от категории арендатора.
        private void EditTenant_Click(object sender, RoutedEventArgs e)
        {
            if (TenantsGrid.SelectedItem is not Tenant original) return;
            try
            {
                Tenant? replacement = null;
                if (original is IndividualTenant person)
                {
                    var dialog = new IndividualTenantDialog(person.Id, person) { Owner = this };
                    if (dialog.ShowDialog() == true) replacement = dialog.ResultTenant;
                }
                else if (original is LegalEntityTenant company)
                {
                    var dialog = new LegalTenantDialog(company.Id, company) { Owner = this };
                    if (dialog.ShowDialog() == true) replacement = dialog.ResultTenant;
                }
                if (replacement == null) return;
                _data.ReplaceTenant(original, replacement);
                SaveChanges();
            }
            catch (Exception ex) { MessageBox.Show(this, ex.Message, "Ошибка"); }
        }

        // Редактирование договора без изменения исходного объекта до подтверждения.
        private void EditContract_Click(object sender, RoutedEventArgs e)
        {
            if (ContractsGrid.SelectedItem is not RentalContract original) return;
            try
            {
                var dialog = new ContractInputDialog(_data, original) { Owner = this };
                if (dialog.ShowDialog() != true || dialog.ResultContract == null) return;
                _data.ReplaceContract(original, dialog.ResultContract);
                SaveChanges();
            }
            catch (Exception ex) { MessageBox.Show(this, ex.Message, "Ошибка"); }
        }

        // Текстовые запросы и фильтры применяются одновременно.
        private void RefreshFilters()
        {
            if (!_ready) return;
            TenantsGrid.ItemsSource = _data.FindTenants(TenantSearch.Text, TenantCategory.SelectedIndex).ToList();
            ContractsGrid.ItemsSource = _data.FindContracts(ContractSearch.Text, ContractStatus.SelectedIndex)
                .Where(c => !_tenantContractFilter.HasValue || c.Tenant.Id == _tenantContractFilter.Value).ToList();
        }

        // Обновление таблиц при изменении поисковой строки или категории.
        private void FilterChanged(object sender, RoutedEventArgs e) => RefreshFilters();

        // Переход к договорам выбранного арендатора с фильтрацией по ID.
        private void TenantContracts_Click(object sender, RoutedEventArgs e)
        {
            if (TenantsGrid.SelectedItem is not Tenant t) return;
            ContractSearch.Text = "";
            ContractStatus.SelectedIndex = 0;
            _tenantContractFilter = t.Id;
            RefreshFilters();
            MainTabs.SelectedIndex = 2;
            ContractFilterNote.Text = $"Договоры арендатора: {t.GetDisplayName()} (ID {t.Id}). Для сброса нажмите «Сбросить».";
        }

        // Сброс текстового поиска и фильтра по арендатору.
        private void ResetContractFilter_Click(object sender, RoutedEventArgs e)
        {
            ContractSearch.Clear();
            ContractStatus.SelectedIndex = 0;
            _tenantContractFilter = null;
            ContractFilterNote.Text = "";
            RefreshFilters();
        }

        // При изменении общего фильтра снимаем ограничение по конкретному арендатору.
        private void ContractFilterChanged(object sender, RoutedEventArgs e)
        {
            if (!_ready) return;
            _tenantContractFilter = null;
            ContractFilterNote.Text = "";
            RefreshFilters();
        }

        // Выборка занятости по указанному периоду с последующей фильтрацией.
        private void RefreshOccupancy()
        {
            if (!_ready) return;
            if (OccupancyFrom.SelectedDate is not DateTime from || OccupancyTo.SelectedDate is not DateTime to || from > to)
            {
                OccupancyGrid.ItemsSource = null;
                OccupancySummary.Text = "Укажите корректные даты начала и окончания.";
                return;
            }
            var all = _data.GetOccupancy(from, to);
            // Фильтр по состоянию помещения, адресу или номеру.
            var filtered = all.Where(r => (OccupancyStatus.SelectedIndex == 0 ||
                OccupancyStatus.SelectedIndex == 1 && !r.IsBusy ||
                OccupancyStatus.SelectedIndex == 2 && r.IsBusy) &&
                (LeaseData.Matches(r.Address, OccupancySearch.Text) || LeaseData.Matches(r.RoomNumber.ToString(), OccupancySearch.Text))).ToList();
            OccupancyGrid.ItemsSource = filtered;
            // Подсчет всех, свободных, занятых и отображаемых помещений.
            OccupancySummary.Text = $"Всего: {all.Count}; свободно весь период: {all.Count(r => !r.IsBusy)}; занято хотя бы один день: {all.Count(r => r.IsBusy)}. Показано: {filtered.Count}.";
        }

        // Пересчет занятости при изменении дат или фильтров.
        private void OccupancyChanged(object sender, RoutedEventArgs e) => RefreshOccupancy();

        // Поиск адреса здания по уникальному ID помещения.
        private string RoomAddress(Room room) =>
            _data.Buildings.First(b => b.Rooms.Any(r => r.RoomId == room.RoomId)).Address + $" — №{room.RoomNumber}";

        // Окно просмотра договора, его реквизитов и отдельных сроков аренды.
        private void ShowContractDetails(RentalContract contract)
        {
            var panel = new DockPanel { Margin = new Thickness(12) };
            var info = new TextBlock
            {
                Text = $"Арендатор: {contract.TenantName}\nДоговор: {contract.StartDate:dd.MM.yyyy} — {contract.EndDate:dd.MM.yyyy}\n" +
                    $"Периодичность: {contract.PaymentPeriodLabel}. Штраф: {contract.PenaltyAmount:N2} ₽\n" +
                    $"Условия: {contract.AdditionalTerms}\nИтого за весь срок: {contract.TotalAmount:N2} ₽",
                TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 10)
            };
            DockPanel.SetDock(info, Dock.Top);
            panel.Children.Add(info);
            var rooms = new DataGrid { IsReadOnly = true, AutoGenerateColumns = false, CanUserAddRows = false };
            AddColumn(rooms, "Помещение", "Room", 2);
            AddColumn(rooms, "Цель", "Purpose", 1);
            AddColumn(rooms, "Начало", "Start", 1);
            AddColumn(rooms, "Конец", "End", 1);
            AddColumn(rooms, "Месяцев", "Months", 0.7);
            AddColumn(rooms, "Стоимость, ₽", "Amount", 1);
            rooms.ItemsSource = contract.RentedRooms.Select(d => new
            {
                Room = RoomAddress(d.Room), Purpose = d.RentPurpose, Start = d.RentStartDate.ToString("dd.MM.yyyy"),
                End = d.RentEndDate.ToString("dd.MM.yyyy"), Months = d.LeaseTermMonths, Amount = d.RentAmount.ToString("N2")
            }).ToList();
            panel.Children.Add(rooms);
            new Window
            {
                Owner = this, Title = $"Договор № {contract.ContractNumber}",
                Width = 920, Height = 530, MinWidth = 640, MinHeight = 350,
                WindowStartupLocation = WindowStartupLocation.CenterOwner, Content = panel
            }.ShowDialog();
        }

        // Добавление столбца с привязкой к полю отображаемого объекта.
        private static void AddColumn(DataGrid grid, string header, string path, double width)
        {
            grid.Columns.Add(new DataGridTextColumn
            {
                Header = header, Binding = new System.Windows.Data.Binding(path),
                Width = new DataGridLength(width, DataGridLengthUnitType.Star)
            });
        }
    }
}
