using CourseWork_LeasingAccountingSystem.Enums;
using CourseWork_LeasingAccountingSystem.Models;
using CourseWork_LeasingAccountingSystem.Services;
using System;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace CourseWork_LeasingAccountingSystem
{
    // Главное окно приложения и обработчики действий пользователя.
    public partial class MainWindow : Window
    {
        // Сервис хранения, текущие данные и признаки загрузки и сохранения.
        private readonly JsonDataService _storage = new();
        private LeaseData _data = new();
        private bool _loadFailed;
        private bool _dirty;

        // Инициализация окна, списков и загрузка сохраненных данных.
        public MainWindow()
        {
            InitializeComponent();
            RoomFinishCombo.ItemsSource = Enum.GetValues<FinishType>()
                .Select(v => new EnumOption<FinishType>(v, Room.GetFinishLabel(v))).ToList();
            RoomFinishCombo.SelectedIndex = 0;

            OccupancyFrom.SelectedDate = DateTime.Today;
            OccupancyTo.SelectedDate = DateTime.Today;
            LoadData();
            _ready = true;
            RefreshAll();
        }

        // Загрузка данных; при ошибке блокируем редактирование, чтобы сохранить исходный файл.
        private void LoadData()
        {
            try
            {
                _data = _storage.Load();
            }
            catch (Exception ex)
            {
                _loadFailed = true;
                MainTabs.IsEnabled = false;
                StatusText.Content = "Данные не загружены. Исходный файл не изменён.";
                MessageBox.Show($"Не удалось загрузить данные:\n{ex.Message}\n\nФайл: {_storage.FilePath}\nПроверьте файл или резервную копию .bak. Редактирование отключено.",
                    "Ошибка загрузки", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // Сохранение текущего состояния и вывод сообщения о результате.
        private bool SaveData()
        {
            if (_loadFailed) return false;
            try
            {
                _storage.Save(_data);
                _dirty = false;
                StatusText.Content = $"Сохранено в {_storage.FilePath} ({DateTime.Now:HH:mm:ss})";
                return true;
            }
            catch (Exception ex)
            {
                StatusText.Content = "Изменения не сохранены.";
                MessageBox.Show(this, $"Ошибка сохранения: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }
        }

        // Автоматическое сохранение после изменений и обновление интерфейса.
        private void SaveChanges()
        {
            _dirty = true;
            SaveData();
            RefreshAll();
        }

        // Запрос подтверждения действия.
        private bool Confirm(string message) =>
            MessageBox.Show(this, message, "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes;

        // Обновление списков с сохранением выбранного здания, если оно еще существует.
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

            RefreshFilters();
            RefreshOccupancy();
        }

        // Вывод помещений только выбранного здания.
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

        // Обновление списка помещений при выборе другого здания.
        private void BuildingsList_SelectionChanged(object sender, SelectionChangedEventArgs e) => RefreshRooms();

        // Создание здания через диалоговое окно.
        private void AddBuilding_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var dialog = new BuildingInputDialog { Owner = this };
                if (dialog.ShowDialog() != true || dialog.ResultBuilding == null)
                    return;

                _data.AddBuilding(dialog.ResultBuilding);
                SaveChanges();
                BuildingsList.SelectedItem = dialog.ResultBuilding;
            }
            catch (Exception ex) { MessageBox.Show(ex.Message, "Ошибка"); }
        }

        // Удаление здания после подтверждения пользователя.
        private void DeleteBuilding_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (BuildingsList.SelectedItem is Building b && Confirm($"Удалить здание {b.Address}?"))
                {
                    _data.DeleteBuilding(b);
                    SaveChanges();
                }
            }
            catch (Exception ex) { MessageBox.Show(this, ex.Message, "Ошибка"); }
        }

        // Удаление выбранного помещения с проверкой его связей.
        private void DeleteRoom_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (BuildingsList.SelectedItem is Building b && RoomsGrid.SelectedItem is Room r &&
                    Confirm($"Удалить помещение №{r.RoomNumber}?"))
                {
                    _data.DeleteRoom(b, r);
                    SaveChanges();
                }
            }
            catch (Exception ex) { MessageBox.Show(this, ex.Message, "Ошибка"); }
        }

        // Проверка полей ввода и добавление помещения в выбранное здание.
        private void AddRoom_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (BuildingsList.SelectedItem is not Building building)
                    throw new InvalidOperationException("Выберите здание.");

                if (!int.TryParse(RoomNumberBox.Text.Trim(), out int num))
                    throw new FormatException("Некорректный номер помещения.");
                // Площадь вводится с точкой или запятой в качестве разделителя.
                if (!double.TryParse(RoomAreaBox.Text.Trim().Replace(',', '.'), NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out double area))
                    throw new FormatException("Некорректная площадь помещения.");
                if (!int.TryParse(RoomFloorBox.Text.Trim(), out int floor))
                    throw new FormatException("Некорректный этаж.");

                if (RoomFinishCombo.SelectedValue is not FinishType finish)
                    throw new InvalidOperationException("Выберите тип отделки.");

                building.AddRoom(new Room(num, area, floor, finish, RoomPhoneCheck.IsChecked == true));
                SaveChanges();
                BuildingsList.SelectedItem = building;

                RoomNumberBox.Clear();
                RoomAreaBox.Clear();
                RoomFloorBox.Clear();
                RoomPhoneCheck.IsChecked = false;
            }
            catch (Exception ex) { MessageBox.Show(ex.Message, "Ошибка"); }
        }

        // Добавление арендатора — физического лица.
        private void AddIndividual_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                int nextId = _data.NextTenantId();
                var dialog = new IndividualTenantDialog(nextId) { Owner = this };
                if (dialog.ShowDialog() != true || dialog.ResultTenant == null)
                    return;

                _data.AddTenant(dialog.ResultTenant);
                SaveChanges();
            }
            catch (Exception ex) { MessageBox.Show(ex.Message, "Ошибка"); }
        }

        // Добавление арендатора — юридического лица.
        private void AddLegal_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                int nextId = _data.NextTenantId();
                var dialog = new LegalTenantDialog(nextId) { Owner = this };
                if (dialog.ShowDialog() != true || dialog.ResultTenant == null)
                    return;

                _data.AddTenant(dialog.ResultTenant);
                SaveChanges();
            }
            catch (Exception ex) { MessageBox.Show(ex.Message, "Ошибка"); }
        }

        // Удаление арендатора, если на него не ссылаются договоры.
        private void DeleteTenant_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (TenantsGrid.SelectedItem is Tenant t && Confirm($"Удалить арендатора {t.GetDisplayName()}?"))
                {
                    _data.DeleteTenant(t);
                    SaveChanges();
                }
            }
            catch (Exception ex) { MessageBox.Show(this, ex.Message, "Ошибка"); }
        }

        // Создание договора при наличии арендаторов и помещений.
        private void AddContract_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (_data.Tenants.Count == 0 || !_data.Buildings.Any(b => b.Rooms.Count > 0))
                    throw new InvalidOperationException("Сначала добавьте арендатора и помещение.");
                var dialog = new ContractInputDialog(_data) { Owner = this };
                if (dialog.ShowDialog() != true || dialog.ResultContract == null) return;
                _data.AddContract(dialog.ResultContract);
                SaveChanges();
            }
            catch (Exception ex) { MessageBox.Show(this, ex.Message, "Ошибка"); }
        }

        // Просмотр реквизитов договора и списка арендуемых помещений.
        private void ViewContract_Click(object sender, RoutedEventArgs e)
        {
            if (ContractsGrid.SelectedItem is RentalContract contract)
                ShowContractDetails(contract);
        }

        // Удаление выбранного договора.
        private void DeleteContract_Click(object sender, RoutedEventArgs e)
        {
            if (ContractsGrid.SelectedItem is RentalContract contract &&
                Confirm($"Удалить договор №{contract.ContractNumber}?"))
            {
                _data.DeleteContract(contract);
                SaveChanges();
            }
        }

        // Ручное сохранение данных.
        private void SaveNow_Click(object sender, RoutedEventArgs e) => SaveData();

        // При закрытии проверяем, остались ли несохраненные изменения.
        private void Window_Closing(object sender, CancelEventArgs e)
        {
            if (_loadFailed || !_dirty) return;
            if (!SaveData() && !Confirm("Изменения не сохранены. Всё равно закрыть приложение?"))
                e.Cancel = true;
        }

        // Значение перечисления и подпись для выпадающего списка.
        private sealed record EnumOption<T>(T Value, string Label);

        // Помещение вместе со зданием для однозначного выбора в договоре.
        private sealed record RoomOption(Building Building, Room Room)
        {
            public override string ToString() => $"{Building.Address} — №{Room.RoomNumber} ({Room.UsefulArea} м²)";
        }

        // Добавление подписи и поля ввода в одну строку формы.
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

        // Диалог создания и редактирования здания.
        private sealed class BuildingInputDialog : Window
        {
            private readonly TextBox _district = new();
            private readonly TextBox _address = new();
            private readonly TextBox _floors = new();
            private readonly TextBox _roomsCount = new();
            private readonly TextBox _phone = new();

            public Building? ResultBuilding { get; private set; }

            // При редактировании заполняем поля текущими реквизитами здания.
            public BuildingInputDialog(Building? original = null)
            {
                Title = original == null ? "Новое здание" : "Редактирование здания";
                if (original != null)
                {
                    _district.Text = original.District;
                    _address.Text = original.Address;
                    _floors.Text = original.FloorsCount.ToString();
                    _roomsCount.Text = original.TotalRoomsForRent.ToString();
                    _phone.Text = original.CommandantPhone;
                }
                Width = 400;
                SizeToContent = SizeToContent.Height;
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

                grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(12) });
                grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

                var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
                var ok = new Button { Content = original == null ? "Добавить" : "Сохранить", Width = 95, Margin = new Thickness(0, 0, 8, 0), IsDefault = true };
                var cancel = new Button { Content = "Отмена", Width = 95, IsCancel = true };
                ok.Click += (_, _) =>
                {
                    try
                    {
                        if (!int.TryParse(_floors.Text.Trim(), out int floors))
                            throw new FormatException("Введите целое число этажей.");
                        if (!int.TryParse(_roomsCount.Text.Trim(), out int rooms))
                            throw new FormatException("Введите целое число помещений.");

                        // При изменении здания сохраняем ранее добавленные помещения.
                        ResultBuilding = new Building(_district.Text, _address.Text, floors, rooms, _phone.Text, original?.Rooms);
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
        }

        // Диалог ввода реквизитов физического лица.
        private sealed class IndividualTenantDialog : Window
        {
            private readonly int _id;
            private readonly TextBox _fullName = new();
            private readonly TextBox _phone = new();
            private readonly TextBox _passportSeriesNumber = new();
            private readonly TextBox _passportIssuedBy = new();
            private readonly DatePicker _passportDate = new() { SelectedDate = DateTime.Today.AddYears(-5) };

            public IndividualTenant? ResultTenant { get; private set; }

            // Заполнение формы с сохранением ID при изменении арендатора.
            public IndividualTenantDialog(int id, IndividualTenant? original = null)
            {
                _id = id;
                Title = original == null ? "Новый арендатор (физ. лицо)" : "Редактирование физ. лица";
                if (original != null)
                {
                    _fullName.Text = original.FullName;
                    _phone.Text = original.Phone;
                    _passportSeriesNumber.Text = original.Passport.SeriesAndNumber;
                    _passportDate.SelectedDate = original.Passport.IssueDate;
                    _passportIssuedBy.Text = original.Passport.IssuedBy;
                }
                Width = 430;
                SizeToContent = SizeToContent.Height;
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

                grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(12) });
                grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

                var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
                var ok = new Button { Content = original == null ? "Добавить" : "Сохранить", Width = 95, Margin = new Thickness(0, 0, 8, 0), IsDefault = true };
                var cancel = new Button { Content = "Отмена", Width = 95, IsCancel = true };
                ok.Click += (_, _) =>
                {
                    try
                    {
                        var issueDate = _passportDate.SelectedDate ?? throw new ArgumentException("Выберите дату выдачи паспорта.");
                        // Паспортные данные проверяются в конструкторе модели.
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
        }

        // Диалог ввода реквизитов юридического лица.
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

            // Заполнение формы с сохранением ID при изменении организации.
            public LegalTenantDialog(int id, LegalEntityTenant? original = null)
            {
                _id = id;
                Title = original == null ? "Новый арендатор (юр. лицо)" : "Редактирование юр. лица";
                if (original != null)
                {
                    _company.Text = original.CompanyName;
                    _director.Text = original.DirectorFullName;
                    _address.Text = original.LegalAddress;
                    _phone.Text = original.Phone;
                    _bank.Text = original.BankName;
                    _account.Text = original.CheckingAccount;
                    _inn.Text = original.Inn;
                }
                Width = 450;
                SizeToContent = SizeToContent.Height;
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

                grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(12) });
                grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

                var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
                var ok = new Button { Content = original == null ? "Добавить" : "Сохранить", Width = 95, Margin = new Thickness(0, 0, 8, 0), IsDefault = true };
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
        }
    }
}
