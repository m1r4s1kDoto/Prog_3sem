using CourseWork_LeasingAccountingSystem.Enums;
using CourseWork_LeasingAccountingSystem.Models;
using CourseWork_LeasingAccountingSystem.Services;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace LeaseAccountingSystem.Wpf
{
    public partial class MainWindow : Window
    {
        private readonly JsonDataService _storage = new();
        private LeaseData _data = new();

        public MainWindow()
        {
            InitializeComponent();
            RoomFinishCombo.ItemsSource = Enum.GetValues<FinishType>();
            RoomFinishCombo.SelectedIndex = 0;

            LoadData();
            RefreshAll();
        }

        private void LoadData()
        {
            _data = _storage.Load();
        }

        private void SaveData()
        {
            try
            {
                _storage.Save(_data);
                StatusText.Content = $"Сохранено в {_storage.FilePath} ({DateTime.Now:HH:mm:ss})";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка сохранения: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void RefreshAll()
        {
            var selectedBuilding = BuildingsList.SelectedItem as Building;

            BuildingsList.ItemsSource = null;
            BuildingsList.ItemsSource = _data.Buildings;
            if (selectedBuilding != null && _data.Buildings.Contains(selectedBuilding))
                BuildingsList.SelectedItem = selectedBuilding;
            else if (_data.Buildings.Count > 0)
                BuildingsList.SelectedIndex = 0;

            RefreshRooms();

            TenantsGrid.ItemsSource = null;
            TenantsGrid.ItemsSource = _data.Tenants;

            ContractTenantCombo.ItemsSource = null;
            ContractTenantCombo.ItemsSource = _data.Tenants;
            if (_data.Tenants.Count > 0)
                ContractTenantCombo.SelectedIndex = 0;

            var allRooms = _data.Buildings
                .SelectMany(b => b.Rooms.Select(r => new RoomOption(b, r)))
                .ToList();
            ContractRoomCombo.ItemsSource = null;
            ContractRoomCombo.ItemsSource = allRooms;
            if (allRooms.Count > 0)
                ContractRoomCombo.SelectedIndex = 0;

            ContractsGrid.ItemsSource = null;
            ContractsGrid.ItemsSource = _data.Contracts;
        }

        private void RefreshRooms()
        {
            if (BuildingsList.SelectedItem is Building building)
            {
                RoomsGrid.ItemsSource = null;
                RoomsGrid.ItemsSource = building.Rooms;
            }
            else
            {
                RoomsGrid.ItemsSource = null;
            }
        }

        private void BuildingsList_SelectionChanged(object sender, SelectionChangedEventArgs e) => RefreshRooms();

        private void AddBuilding_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var dialog = new BuildingInputDialog { Owner = this };
                if (dialog.ShowDialog() != true || dialog.ResultBuilding == null)
                    return;

                _data.Buildings.Add(dialog.ResultBuilding);
                SaveData();
                RefreshAll();
                BuildingsList.SelectedItem = dialog.ResultBuilding;
            }
            catch (Exception ex) { MessageBox.Show(ex.Message, "Ошибка"); }
        }

        private void DeleteBuilding_Click(object sender, RoutedEventArgs e)
        {
            if (BuildingsList.SelectedItem is Building b)
            {
                _data.Buildings.Remove(b);
                SaveData();
                RefreshAll();
            }
        }

        private void AddRoom_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (BuildingsList.SelectedItem is not Building building)
                    throw new InvalidOperationException("Выберите здание.");

                if (!int.TryParse(RoomNumberBox.Text.Trim(), out int num))
                    throw new FormatException("Некорректный номер помещения.");
                if (!double.TryParse(RoomAreaBox.Text.Trim().Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out double area))
                    throw new FormatException("Некорректная площадь помещения.");
                if (!int.TryParse(RoomFloorBox.Text.Trim(), out int floor))
                    throw new FormatException("Некорректный этаж.");

                FinishType finish = (FinishType)RoomFinishCombo.SelectedItem!;

                building.AddRoom(new Room(num, area, floor, finish, RoomPhoneCheck.IsChecked == true));
                SaveData();
                RefreshAll();
                BuildingsList.SelectedItem = building;

                RoomNumberBox.Clear();
                RoomAreaBox.Clear();
                RoomFloorBox.Clear();
                RoomPhoneCheck.IsChecked = false;
            }
            catch (Exception ex) { MessageBox.Show(ex.Message, "Ошибка"); }
        }

        private void AddIndividual_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                int nextId = _data.Tenants.Count == 0 ? 1 : _data.Tenants.Max(t => t.Id) + 1;
                var dialog = new IndividualTenantDialog(nextId) { Owner = this };
                if (dialog.ShowDialog() != true || dialog.ResultTenant == null)
                    return;

                _data.Tenants.Add(dialog.ResultTenant);
                SaveData();
                RefreshAll();
            }
            catch (Exception ex) { MessageBox.Show(ex.Message, "Ошибка"); }
        }

        private void AddLegal_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                int nextId = _data.Tenants.Count == 0 ? 1 : _data.Tenants.Max(t => t.Id) + 1;
                var dialog = new LegalTenantDialog(nextId) { Owner = this };
                if (dialog.ShowDialog() != true || dialog.ResultTenant == null)
                    return;

                _data.Tenants.Add(dialog.ResultTenant);
                SaveData();
                RefreshAll();
            }
            catch (Exception ex) { MessageBox.Show(ex.Message, "Ошибка"); }
        }

        private void DeleteTenant_Click(object sender, RoutedEventArgs e)
        {
            if (TenantsGrid.SelectedItem is Tenant t)
            {
                _data.Tenants.Remove(t);
                SaveData();
                RefreshAll();
            }
        }

        private void AddContract_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (ContractTenantCombo.SelectedItem is not Tenant tenant)
                    throw new InvalidOperationException("Выберите арендатора.");
                if (ContractRoomCombo.SelectedItem is not RoomOption roomOpt)
                    throw new InvalidOperationException("Выберите помещение.");

                if (!decimal.TryParse(ContractAmountBox.Text.Trim().Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out decimal amount))
                    throw new FormatException("Некорректная сумма аренды.");

                string number = string.IsNullOrWhiteSpace(ContractNumberBox.Text)
                    ? $"Д-{_data.Contracts.Count + 1:000}"
                    : ContractNumberBox.Text.Trim();

                var contract = new RentalContract(
                    number,
                    DateTime.Today,
                    DateTime.Today.AddMonths(12),
                    PaymentPeriod.Monthly,
                    "Стандартные условия",
                    5000m,
                    tenant);

                contract.AddRentedRoom(new RentedRoomDetail(roomOpt.Room, "Офис", 12, amount));
                _data.Contracts.Add(contract);

                SaveData();
                RefreshAll();
                ContractNumberBox.Clear();
                ContractAmountBox.Clear();
            }
            catch (Exception ex) { MessageBox.Show(ex.Message, "Ошибка"); }
        }

        private void SaveNow_Click(object sender, RoutedEventArgs e) => SaveData();

        private void Window_Closing(object sender, CancelEventArgs e) => SaveData();

        private sealed record RoomOption(Building Building, Room Room)
        {
            public override string ToString() => $"{Building.Address} — №{Room.RoomNumber} ({Room.UsefulArea} м²)";
        }

        private sealed class BuildingInputDialog : Window
        {
            private readonly TextBox _district = new();
            private readonly TextBox _address = new();
            private readonly TextBox _floors = new();
            private readonly TextBox _roomsCount = new();
            private readonly TextBox _phone = new();

            public Building? ResultBuilding { get; private set; }

            public BuildingInputDialog()
            {
                Title = "Новое здание";
                Width = 400;
                Height = 290;
                WindowStartupLocation = WindowStartupLocation.CenterOwner;
                ResizeMode = ResizeMode.NoResize;

                var grid = new Grid { Margin = new Thickness(14) };
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(160) });
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

                AddRow(grid, 0, "Район:", _district);
                AddRow(grid, 1, "Улица, дом:", _address);
                AddRow(grid, 2, "Этажей:", _floors);
                AddRow(grid, 3, "Помещений:", _roomsCount);
                AddRow(grid, 4, "Тел. коменданта:", _phone);

                grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
                grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

                var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
                var ok = new Button { Content = "Добавить", Width = 95, Margin = new Thickness(0, 0, 8, 0), IsDefault = true };
                var cancel = new Button { Content = "Отмена", Width = 95, IsCancel = true };
                ok.Click += (_, _) =>
                {
                    try
                    {
                        if (!int.TryParse(_floors.Text.Trim(), out int floors))
                            throw new FormatException("Введите целое число этажей.");
                        if (!int.TryParse(_roomsCount.Text.Trim(), out int rooms))
                            throw new FormatException("Введите целое число помещений.");

                        ResultBuilding = new Building(_district.Text, _address.Text, floors, rooms, _phone.Text);
                        DialogResult = true;
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show(ex.Message, "Ошибка ввода", MessageBoxButton.OK, MessageBoxImage.Warning);
                    }
                };
                buttons.Children.Add(ok);
                buttons.Children.Add(cancel);
                Grid.SetRow(buttons, 6);
                Grid.SetColumnSpan(buttons, 2);
                grid.Children.Add(buttons);

                Content = grid;
            }

            private static void AddRow(Grid grid, int row, string label, Control input)
            {
                grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                var tb = new TextBlock { Text = label, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 8) };
                input.Margin = new Thickness(0, 0, 0, 8);
                Grid.SetRow(tb, row);
                Grid.SetColumn(tb, 0);
                Grid.SetRow(input, row);
                Grid.SetColumn(input, 1);
                grid.Children.Add(tb);
                grid.Children.Add(input);
            }
        }

        private sealed class IndividualTenantDialog : Window
        {
            private readonly int _id;
            private readonly TextBox _fullName = new();
            private readonly TextBox _phone = new();
            private readonly TextBox _passportSeriesNumber = new();
            private readonly TextBox _passportIssuedBy = new();
            private readonly DatePicker _passportDate = new() { SelectedDate = DateTime.Today.AddYears(-5) };

            public IndividualTenant? ResultTenant { get; private set; }

            public IndividualTenantDialog(int id)
            {
                _id = id;
                Title = "Новый арендатор (физ. лицо)";
                Width = 430;
                Height = 290;
                WindowStartupLocation = WindowStartupLocation.CenterOwner;
                ResizeMode = ResizeMode.NoResize;

                var grid = new Grid { Margin = new Thickness(14) };
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(165) });
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

                AddRow(grid, 0, "ФИО:", _fullName);
                AddRow(grid, 1, "Телефон:", _phone);
                AddRow(grid, 2, "Серия и номер:", _passportSeriesNumber);
                AddRow(grid, 3, "Дата выдачи:", _passportDate);
                AddRow(grid, 4, "Кем выдан:", _passportIssuedBy);

                grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
                grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

                var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
                var ok = new Button { Content = "Добавить", Width = 95, Margin = new Thickness(0, 0, 8, 0), IsDefault = true };
                var cancel = new Button { Content = "Отмена", Width = 95, IsCancel = true };
                ok.Click += (_, _) =>
                {
                    try
                    {
                        var issueDate = _passportDate.SelectedDate ?? throw new ArgumentException("Выберите дату выдачи паспорта.");
                        var passport = new PassportData(_passportSeriesNumber.Text, issueDate, _passportIssuedBy.Text);
                        ResultTenant = new IndividualTenant(_id, _phone.Text, _fullName.Text, passport);
                        DialogResult = true;
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show(ex.Message, "Ошибка ввода", MessageBoxButton.OK, MessageBoxImage.Warning);
                    }
                };
                buttons.Children.Add(ok);
                buttons.Children.Add(cancel);
                Grid.SetRow(buttons, 6);
                Grid.SetColumnSpan(buttons, 2);
                grid.Children.Add(buttons);

                Content = grid;
            }

            private static void AddRow(Grid grid, int row, string label, Control input)
            {
                grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                var tb = new TextBlock { Text = label, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 8) };
                input.Margin = new Thickness(0, 0, 0, 8);
                Grid.SetRow(tb, row);
                Grid.SetColumn(tb, 0);
                Grid.SetRow(input, row);
                Grid.SetColumn(input, 1);
                grid.Children.Add(tb);
                grid.Children.Add(input);
            }
        }

        private sealed class LegalTenantDialog : Window
        {
            private readonly int _id;
            private readonly TextBox _company = new();
            private readonly TextBox _director = new();
            private readonly TextBox _address = new();
            private readonly TextBox _phone = new();
            private readonly TextBox _bank = new();
            private readonly TextBox _account = new();
            private readonly TextBox _inn = new();

            public LegalEntityTenant? ResultTenant { get; private set; }

            public LegalTenantDialog(int id)
            {
                _id = id;
                Title = "Новый арендатор (юр. лицо)";
                Width = 450;
                Height = 360;
                WindowStartupLocation = WindowStartupLocation.CenterOwner;
                ResizeMode = ResizeMode.NoResize;

                var grid = new Grid { Margin = new Thickness(14) };
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(165) });
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

                AddRow(grid, 0, "Организация:", _company);
                AddRow(grid, 1, "Руководитель:", _director);
                AddRow(grid, 2, "Юр. адрес:", _address);
                AddRow(grid, 3, "Телефон:", _phone);
                AddRow(grid, 4, "Банк:", _bank);
                AddRow(grid, 5, "Расчётный счёт:", _account);
                AddRow(grid, 6, "ИНН:", _inn);

                grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
                grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

                var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
                var ok = new Button { Content = "Добавить", Width = 95, Margin = new Thickness(0, 0, 8, 0), IsDefault = true };
                var cancel = new Button { Content = "Отмена", Width = 95, IsCancel = true };
                ok.Click += (_, _) =>
                {
                    try
                    {
                        ResultTenant = new LegalEntityTenant(
                            _id,
                            _phone.Text,
                            _company.Text,
                            _director.Text,
                            _address.Text,
                            _bank.Text,
                            _account.Text,
                            _inn.Text);
                        DialogResult = true;
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show(ex.Message, "Ошибка ввода", MessageBoxButton.OK, MessageBoxImage.Warning);
                    }
                };
                buttons.Children.Add(ok);
                buttons.Children.Add(cancel);
                Grid.SetRow(buttons, 8);
                Grid.SetColumnSpan(buttons, 2);
                grid.Children.Add(buttons);

                Content = grid;
            }

            private static void AddRow(Grid grid, int row, string label, Control input)
            {
                grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                var tb = new TextBlock { Text = label, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 8) };
                input.Margin = new Thickness(0, 0, 0, 8);
                Grid.SetRow(tb, row);
                Grid.SetColumn(tb, 0);
                Grid.SetRow(input, row);
                Grid.SetColumn(input, 1);
                grid.Children.Add(tb);
                grid.Children.Add(input);
            }
        }
    }
}