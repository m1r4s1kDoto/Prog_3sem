using CourseWork_LeasingAccountingSystem.Enums;
using CourseWork_LeasingAccountingSystem.Models;
using CourseWork_LeasingAccountingSystem.Services;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace CourseWork_LeasingAccountingSystem
{
    public partial class MainWindow
    {
        // Диалог создания и редактирования договора аренды.
        private sealed class ContractInputDialog : Window
        {
            // Элементы ввода реквизитов договора.
            private readonly TextBox _number = new();
            private readonly ComboBox _tenant = new() { DisplayMemberPath = "DisplayName" };
            private readonly DatePicker _start = new() { SelectedDate = DateTime.Today };
            private readonly DatePicker _end = new() { SelectedDate = DateTime.Today.AddMonths(12).AddDays(-1) };
            private readonly ComboBox _period = new() { DisplayMemberPath = "Label", SelectedValuePath = "Value" };
            private readonly TextBox _penalty = new() { Text = "0" };
            private readonly TextBox _terms = new() { AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, Height = 50 };
            // Поля для отдельной позиции аренды.
            private readonly ComboBox _room = new();
            private readonly TextBox _purpose = new();
            private readonly TextBox _months = new();
            private readonly TextBox _amount = new();
            private readonly ListBox _list = new() { Height = 100 };
            private readonly TextBlock _total = new() { FontWeight = FontWeights.Bold };
            // Временные позиции договора до подтверждения изменений.
            private readonly List<RoomLine> _lines = new();
            private RoomLine? _editingLine;

            // Результат заполнения формы; передается в главное окно после проверки.
            public RentalContract? ResultContract { get; private set; }

            // Настройка окна, справочников и полей ввода.
            public ContractInputDialog(LeaseData data, RentalContract? original = null)
            {
                Title = original == null ? "Новый договор аренды" : "Редактирование договора";
                Width = 650;
                SizeToContent = SizeToContent.Height;
                MaxHeight = SystemParameters.WorkArea.Height;
                WindowStartupLocation = WindowStartupLocation.CenterOwner;
                _number.Text = data.NextContractNumber();
                _tenant.ItemsSource = data.Tenants;
                _tenant.SelectedIndex = 0;
                _period.ItemsSource = Enum.GetValues<PaymentPeriod>()
                    .Select(v => new EnumOption<PaymentPeriod>(v, RentalContract.GetPaymentPeriodLabel(v))).ToList();
                _period.SelectedIndex = 0;
                // В списке отображаются помещения всех зданий.
                _room.ItemsSource = data.Buildings.SelectMany(b => b.Rooms.Select(r => new RoomOption(b, r))).ToList();
                _room.SelectedIndex = 0;
                // При редактировании восстанавливаем реквизиты и позиции исходного договора.
                if (original != null)
                {
                    _number.Text = original.ContractNumber;
                    _tenant.SelectedItem = original.Tenant;
                    _start.SelectedDate = original.StartDate;
                    _end.SelectedDate = original.EndDate;
                    _period.SelectedValue = original.PaymentPeriod;
                    _penalty.Text = original.PenaltyAmount.ToString(CultureInfo.InvariantCulture);
                    _terms.Text = original.AdditionalTerms;
                    var options = ((IEnumerable<RoomOption>)_room.ItemsSource).ToList();
                    foreach (var detail in original.RentedRooms)
                        _lines.Add(new RoomLine(options.Single(o => o.Room.RoomId == detail.Room.RoomId),
                            detail.RentPurpose, detail.LeaseTermMonths, detail.RentAmount));
                }

                // Размещение полей договора и формы ввода позиции.
                var panel = new StackPanel { Margin = new Thickness(14) };
                var grid = NewGrid();
                AddRow(grid, 0, "Номер договора:", _number);
                AddRow(grid, 1, "Арендатор:", _tenant);
                AddRow(grid, 2, "Дата начала:", _start);
                AddRow(grid, 3, "Дата окончания (вкл.):", _end);
                AddRow(grid, 4, "Периодичность оплаты:", _period);
                AddRow(grid, 5, "Штраф, ₽:", _penalty);
                AddRow(grid, 6, "Доп. условия:", _terms);
                panel.Children.Add(grid);
                panel.Children.Add(new Separator());
                var rooms = NewGrid();
                AddRow(rooms, 0, "Помещение:", _room);
                AddRow(rooms, 1, "Цель аренды:", _purpose);
                AddRow(rooms, 2, "Срок аренды, мес.:", _months);
                AddRow(rooms, 3, "Сумма за весь срок, ₽:", _amount);
                panel.Children.Add(rooms);
                var actions = new WrapPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 8) };
                var add = new Button { Content = "Добавить позицию", Padding = new Thickness(8, 4, 8, 4), Margin = new Thickness(0, 0, 8, 0) };
                var useContractDates = new Button { Content = "Весь срок договора", Padding = new Thickness(8, 4, 8, 4), Margin = new Thickness(0, 0, 8, 0) };
                // Автоматическое заполнение срока позиции по длительности договора.
                useContractDates.Click += (_, _) =>
                {
                    if (_start.SelectedDate is DateTime from && _end.SelectedDate is DateTime to && from <= to)
                        _months.Text = RentalContract.CalculateLeaseMonths(from, to).ToString();
                    else MessageBox.Show(this, "Сначала укажите корректные даты договора.", "Ошибка");
                };
                var remove = new Button { Content = "Убрать позицию", Padding = new Thickness(8, 4, 8, 4) };
                // Проверка новой или изменяемой позиции до включения в список.
                add.Click += (_, _) => TryAction(() =>
                {
                    if (_room.SelectedItem is not RoomOption selected)
                        throw new InvalidOperationException("Выберите помещение.");
                    if (string.IsNullOrWhiteSpace(_purpose.Text))
                        throw new ArgumentException("Введите цель аренды.");
                    // При редактировании исключаем из проверки текущую позицию.
                    if (_lines.Any(l => !ReferenceEquals(l, _editingLine) && l.Option.Room.RoomId == selected.Room.RoomId))
                        throw new InvalidOperationException("Помещение уже добавлено.");
                    if (_start.SelectedDate is not DateTime contractStart || _end.SelectedDate is not DateTime contractEnd)
                        throw new ArgumentException("Укажите даты договора.");
                    if (!int.TryParse(_months.Text.Trim(), out int months))
                        throw new ArgumentException("Введите срок помещения целым числом месяцев.");
                    // Проверяем, укладывается ли индивидуальный срок в срок договора.
                    _ = RentalContract.CalculateRoomEndDate(contractStart, contractEnd, months);
                    decimal amount = ParseMoney(_amount.Text, "Сумма аренды");
                    // Проверяем переполнение общей суммы перед изменением списка.
                    _ = _lines.Where(l => !ReferenceEquals(l, _editingLine)).Sum(l => l.Amount) + amount;
                    var line = new RoomLine(selected, _purpose.Text.Trim(), months, amount);
                    if (_editingLine != null) _lines[_lines.IndexOf(_editingLine)] = line;
                    else _lines.Add(line);
                    _editingLine = null;
                    add.Content = "Добавить позицию";
                    RefreshLines();
                    _amount.Clear();
                    _purpose.Clear();
                    _months.Clear();
                });
                // Удаление позиции из временного списка.
                remove.Click += (_, _) =>
                {
                    if (_list.SelectedItem is RoomLine line)
                    {
                        if (ReferenceEquals(_editingLine, line))
                        {
                            _editingLine = null;
                            add.Content = "Добавить позицию";
                            _amount.Clear();
                            _purpose.Clear();
                            _months.Clear();
                        }
                        _lines.Remove(line);
                        RefreshLines();
                    }
                };
                actions.Children.Add(add);
                var change = new Button { Content = "Изменить позицию", Padding = new Thickness(8, 4, 8, 4), Margin = new Thickness(0, 0, 8, 0) };
                // Перенос выбранной позиции в поля ввода для редактирования.
                change.Click += (_, _) =>
                {
                    if (_list.SelectedItem is not RoomLine line) return;
                    _room.SelectedItem = line.Option;
                    _purpose.Text = line.Purpose;
                    _months.Text = line.Months.ToString();
                    _amount.Text = line.Amount.ToString(CultureInfo.InvariantCulture);
                    _editingLine = line;
                    add.Content = "Сохранить позицию";
                };
                actions.Children.Add(change);
                var reset = new Button { Content = "Очистить поля", Padding = new Thickness(8, 4, 8, 4), Margin = new Thickness(0, 0, 8, 0) };
                // Очистка полей и отмена редактирования позиции без удаления из списка.
                reset.Click += (_, _) =>
                {
                    _editingLine = null;
                    add.Content = "Добавить позицию";
                    _purpose.Clear();
                    _amount.Clear();
                    _months.Clear();
                };
                actions.Children.Add(remove);
                actions.Children.Add(reset);
                actions.Children.Add(useContractDates);
                panel.Children.Add(actions);
                panel.Children.Add(_list);
                _total.Margin = new Thickness(0, 8, 0, 8);
                panel.Children.Add(_total);
                RefreshLines();
                var footer = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
                var ok = new Button { Content = original == null ? "Создать договор" : "Сохранить договор", Padding = new Thickness(12, 6, 12, 6), Margin = new Thickness(0, 0, 8, 0), IsDefault = true };
                var cancel = new Button { Content = "Отмена", Padding = new Thickness(12, 6, 12, 6), IsCancel = true };
                // Окончательная проверка договора и формирование результата.
                ok.Click += (_, _) => TryAction(() =>
                {
                    var tenant = _tenant.SelectedItem as Tenant ?? throw new ArgumentException("Выберите арендатора.");
                    if (_start.SelectedDate is not DateTime start || _end.SelectedDate is not DateTime end)
                        throw new ArgumentException("Выберите обе даты.");
                    if (_period.SelectedValue is not PaymentPeriod period)
                        throw new ArgumentException("Выберите периодичность оплаты.");
                    _ = RentalContract.CalculateLeaseMonths(start, end);
                    if (_lines.Count == 0)
                        throw new InvalidOperationException("Добавьте хотя бы одну позицию аренды.");
                    if (_editingLine != null || !string.IsNullOrWhiteSpace(_purpose.Text) || !string.IsNullOrWhiteSpace(_amount.Text) || !string.IsNullOrWhiteSpace(_months.Text))
                        throw new InvalidOperationException("Добавьте заполненную позицию в список или очистите поля цели и суммы.");
                    var result = new RentalContract(_number.Text, start, end, period, _terms.Text, ParseMoney(_penalty.Text, "Штраф"), tenant);
                    foreach (var line in _lines)
                        result.AddRentedRoom(new RentedRoomDetail(line.Option.Room, line.Purpose, line.Months, line.Amount));
                    // Проверка номера, связей и пересечения периодов перед сохранением.
                    data.CheckContract(result, original);
                    ResultContract = result;
                    DialogResult = true;
                });
                footer.Children.Add(ok);
                footer.Children.Add(cancel);
                panel.Children.Add(footer);
                Content = new ScrollViewer { Content = panel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            }

            // Создание двухколоночной сетки для полей ввода.
            private static Grid NewGrid()
            {
                var grid = new Grid();
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(190) });
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                return grid;
            }

            // Обновление списка позиций и общей стоимости.
            private void RefreshLines()
            {
                _list.ItemsSource = null;
                _list.ItemsSource = _lines;
                _total.Text = $"Итого за весь срок: {_lines.Sum(l => l.Amount):N2} ₽";
            }

            // Проверка денежного значения с точностью до копейки.
            private static decimal ParseMoney(string input, string label)
            {
                if (!decimal.TryParse(input.Trim().Replace(',', '.'), NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign,
                    CultureInfo.InvariantCulture, out decimal amount) || amount < 0 || decimal.Round(amount, 2) != amount)
                    throw new FormatException($"{label}: введите неотрицательное число, не более двух знаков после запятой.");
                return amount;
            }

            // Вывод сообщения при ошибке ввода без закрытия формы.
            private void TryAction(Action action)
            {
                try { action(); }
                catch (Exception ex)
                {
                    MessageBox.Show(this, ex.Message, "Ошибка ввода", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }

            // Временная запись позиции аренды для отображения в форме.
            private sealed record RoomLine(RoomOption Option, string Purpose, int Months, decimal Amount)
            {
                public override string ToString() => $"{Option} — {Purpose}, {Months} мес., {Amount:N2} ₽";
            }
        }
    }
}
