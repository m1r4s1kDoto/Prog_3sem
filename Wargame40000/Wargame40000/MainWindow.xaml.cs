using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Wargame40000.Models;

namespace Wargame40000
{
    /// <summary>
    /// Главное окно WPF: отображает декоративных королей, поле 8x16, панели расстановки и боя.
    /// </summary>
    public partial class MainWindow : Window
    {
        /// <summary>Светлая клетка шахматной доски.</summary>
        private static readonly Brush ChessWhite = Brushes.White;

        /// <summary>Зелёная клетка шахматной доски.</summary>
        private static readonly Brush ChessGreen = new SolidColorBrush(Color.FromRgb(118, 165, 120));

        /// <summary>Цвет клетки со стеной.</summary>
        private static readonly Brush WallBrush = new SolidColorBrush(Color.FromRgb(59, 63, 69));

        /// <summary>Подсветка зоны расстановки фигур (8x3).</summary>
        private static readonly Brush DeployUnitZone = new SolidColorBrush(Color.FromRgb(214, 234, 248));

        /// <summary>Подсветка зоны расстановки стен.</summary>
        private static readonly Brush DeployWallZone = new SolidColorBrush(Color.FromRgb(249, 231, 159));

        /// <summary>Подсветка доступных клеток для хода.</summary>
        private static readonly Brush MoveHighlight = new SolidColorBrush(Color.FromRgb(183, 240, 177));

        /// <summary>Подсветка доступных целей для атаки.</summary>
        private static readonly Brush AttackHighlight = new SolidColorBrush(Color.FromRgb(245, 169, 169));

        /// <summary>Экземпляр игрового поля и логики.</summary>
        private readonly GameBoard _board = new();

        /// <summary>Текущий выбранный юнит во время боя.</summary>
        private Unit? _selectedUnit;

        /// <summary>Текущий режим клика в бою (ход или атака).</summary>
        private InteractionMode _mode = InteractionMode.Move;

        /// <summary>Инициализирует окно, выпадающий список фигур и первичную отрисовку.</summary>
        public MainWindow()
        {
            InitializeComponent();
            BattleLogList.ItemsSource = _board.BattleLog;

            UnitKindCombo.ItemsSource = new[]
            {
                new ComboItem(UnitKind.Pawn, "Пешка (1)"),
                new ComboItem(UnitKind.Knight, "Конь (3)"),
                new ComboItem(UnitKind.Bishop, "Слон (3)"),
                new ComboItem(UnitKind.Rook, "Ладья (4)"),
                new ComboItem(UnitKind.Queen, "Ферзь (6)")
            };
            UnitKindCombo.SelectedIndex = 0;

            RenderAll();
        }

        /// <summary>Элемент выпадающего списка для выбора вида фигуры при расстановке.</summary>
        private sealed record ComboItem(UnitKind Kind, string Label)
        {
            public override string ToString() => Label;
        }

        /// <summary>Переключает видимость панелей и полностью перерисовывает сетку поля.</summary>
        private void RenderAll()
        {
            bool isSetup = _board.Phase != GamePhase.Battle;

            SetupPanel.Visibility = isSetup ? Visibility.Visible : Visibility.Collapsed;
            BattlePanel.Visibility = isSetup ? Visibility.Collapsed : Visibility.Visible;
            ConfirmSetupButton.Visibility = isSetup ? Visibility.Visible : Visibility.Collapsed;
            ModeButton.Visibility = isSetup ? Visibility.Collapsed : Visibility.Visible;
            EndTurnButton.Visibility = isSetup ? Visibility.Collapsed : Visibility.Visible;

            if (isSetup)
            {
                int team = _board.CurrentTeam;
                PhaseText.Text = $"Расстановка: Команда {team}";
                PhaseText.Foreground = team == 1 ? Brushes.RoyalBlue : Brushes.Crimson;
                StatusInfoText.Text =
                    $"Провизия: {_board.GetSpentProvision(team)}/{GameBoard.ProvisionLimit}\n" +
                    $"Стен осталось: {_board.GetWallsLeft(team)}/{GameBoard.WallsPerTeam}\n" +
                    (team == 1
                        ? "Синяя зона (8x3): столбцы 1..3. Жёлтая зона стен: столбцы 4..7."
                        : "Синяя зона (8x3): столбцы 14..16. Жёлтая зона стен: столбцы 10..13.");
            }
            else
            {
                PhaseText.Text = $"Бой — Ход {_board.TurnSystem.TurnNumber}: Команда {_board.CurrentTeam}";
                PhaseText.Foreground = _board.CurrentTeam == 1 ? Brushes.RoyalBlue : Brushes.Crimson;
                StatusInfoText.Text = "ЛКМ: действие/выбор. ПКМ в расстановке: убрать объект.";
                ModeButton.Content = _mode == InteractionMode.Move ? "Режим: ХОД (сменить на АТАКУ)" : "Режим: АТАКА (сменить на ХОД)";

                if (_selectedUnit == null || !_selectedUnit.IsAlive)
                {
                    UnitInfoText.Text = "Выберите свою фигуру.";
                    PassiveInfoText.Text = string.Empty;
                }
                else
                {
                    UnitInfoText.Text =
                        $"{_selectedUnit.Glyph} {_selectedUnit.Name} (К{_selectedUnit.Team})\n" +
                        $"HP: {_selectedUnit.Hp}/{_selectedUnit.MaxHp} | Щит: {_selectedUnit.ShieldHp} | Урон: {_selectedUnit.AttackDamage}\n" +
                        $"Действий: {_selectedUnit.ActionsLeft}/{_selectedUnit.ActionsPerTurn}";
                    PassiveInfoText.Text = string.Join("\n", _selectedUnit.Passives.Select(p => $"{p.Name}: {p.Description}"));
                }
            }

            BoardGrid.Children.Clear();
            for (int r = 0; r < GameBoard.Rows; r++)
            {
                for (int c = 0; c < GameBoard.Cols; c++)
                {
                    var pos = new Position(r, c);
                    var cell = _board.GetCell(pos);
                    var unit = _board.GetUnitAt(pos);

                    var btn = new Button
                    {
                        Margin = new Thickness(0.5),
                        Background = GetBrush(cell, pos, unit),
                        BorderBrush = (_selectedUnit != null && _selectedUnit.Pos.IsSame(pos)) ? Brushes.Gold : Brushes.Gray,
                        BorderThickness = (_selectedUnit != null && _selectedUnit.Pos.IsSame(pos)) ? new Thickness(3) : new Thickness(0.5),
                        Content = BuildContent(cell, unit)
                    };

                    var clickPos = pos;
                    btn.Click += (_, _) => OnLeftClick(clickPos);
                    btn.MouseRightButtonDown += (_, e) => { OnRightClick(clickPos); e.Handled = true; };
                    BoardGrid.Children.Add(btn);
                }
            }
        }

        /// <summary>Выбирает цвет заливки клетки с учётом фазы, подсветки, юнита и типа поверхности.</summary>
        private Brush GetBrush(GridCell cell, Position pos, Unit? unit)
        {
            if (_board.Phase == GamePhase.Battle)
            {
                if (_mode == InteractionMode.Attack && _board.CanAttack(_selectedUnit, pos))
                    return AttackHighlight;
                if (_mode == InteractionMode.Move && _board.CanMoveTo(_selectedUnit, pos))
                    return MoveHighlight;
            }

            if (unit != null)
                return unit.Team == 1 ? Brushes.CornflowerBlue : Brushes.IndianRed;

            if (cell.Type == CellType.Wall)
                return WallBrush;

            if (_board.Phase != GamePhase.Battle)
            {
                int team = _board.CurrentTeam;
                if (_board.IsUnitDeployZone(team, pos)) return DeployUnitZone;
                if (_board.IsWallDeployZone(team, pos)) return DeployWallZone;
            }

            return (pos.Row + pos.Col) % 2 == 0 ? ChessWhite : ChessGreen;
        }

        /// <summary>
        /// Формирует визуальную «миниатюру» в стиле Warhammer 40,000 поверх шахматной роли.
        /// Имена классов и свойств в модели не меняются.
        /// </summary>
        private static object BuildContent(GridCell cell, Unit? unit)
        {
            var root = new Grid
            {
                HorizontalAlignment = HorizontalAlignment.Stretch,
                VerticalAlignment = VerticalAlignment.Stretch
            };

            if (unit != null)
            {
                // Рамка-жетон (подставка миниатюры)
                var basePlate = new Border
                {
                    CornerRadius = new CornerRadius(3),
                    BorderThickness = new Thickness(1.2),
                    BorderBrush = unit.Team == 1
                        ? new SolidColorBrush(Color.FromRgb(212, 175, 55))  // золото Империума
                        : new SolidColorBrush(Color.FromRgb(190, 140, 60)), // бронза Хаоса/Ксеносов
                    Background = unit.Team == 1
                        ? new SolidColorBrush(Color.FromRgb(28, 62, 118))
                        : new SolidColorBrush(Color.FromRgb(112, 26, 32)),
                    Padding = new Thickness(1)
                };

                var stack = new StackPanel
                {
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                };

                // Векторный силуэт/геральдика по типу фигуры
                var emblem = CreateWarhammerEmblem(unit.Kind, unit.Team);
                stack.Children.Add(emblem);

                // Короткая подпись роли + шахматный глиф
                stack.Children.Add(new TextBlock
                {
                    Text = $"{unit.Glyph} {GetWarhammerTag(unit.Kind)}",
                    FontSize = 8.5,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = new SolidColorBrush(Color.FromRgb(245, 236, 205)),
                    HorizontalAlignment = HorizontalAlignment.Center
                });

                // HP и щит
                string shield = unit.ShieldHp > 0 ? $" +{unit.ShieldHp}" : string.Empty;
                stack.Children.Add(new TextBlock
                {
                    Text = $"{unit.Hp}/{unit.MaxHp}{shield}",
                    FontSize = 8.5,
                    FontWeight = FontWeights.Bold,
                    Foreground = Brushes.White,
                    HorizontalAlignment = HorizontalAlignment.Center
                });

                basePlate.Child = stack;
                root.Children.Add(basePlate);
                return root;
            }

            // Стена — бастион/баррикада
            if (cell.Type == CellType.Wall)
            {
                root.Children.Add(new Border
                {
                    Background = new SolidColorBrush(Color.FromRgb(45, 48, 54)),
                    BorderBrush = new SolidColorBrush(Color.FromRgb(110, 115, 122)),
                    BorderThickness = new Thickness(1),
                    Child = new TextBlock
                    {
                        Text = "╬",
                        FontSize = 15,
                        FontWeight = FontWeights.Bold,
                        Foreground = new SolidColorBrush(Color.FromRgb(175, 180, 188)),
                        HorizontalAlignment = HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center
                    }
                });
                return root;
            }

            // Укрытие (если используется в других режимах)
            if (cell.Type == CellType.Cover)
            {
                root.Children.Add(new TextBlock
                {
                    Text = "▲",
                    FontSize = 12,
                    Foreground = Brushes.SaddleBrown,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                });
            }

            return root;
        }

        /// <summary>Создаёт векторную эмблему под тип шахматной фигуры в духе Warhammer.</summary>
        private static FrameworkElement CreateWarhammerEmblem(UnitKind kind, int team)
        {
            Brush stroke = team == 1
                ? new SolidColorBrush(Color.FromRgb(235, 210, 120))
                : new SolidColorBrush(Color.FromRgb(235, 145, 95));

            // Простые геометрические силуэты (Path) без внешних ассетов
            string pathData = kind switch
            {
                // Пешка -> шлем/забрало пехотинца
                UnitKind.Pawn => "M 6,16 L 6,9 Q 11,3 16,9 L 16,16 Z M 8,11 L 14,11",
                // Конь -> острый «гребень»/штурмовой силуэт
                UnitKind.Knight => "M 5,16 L 7,6 L 13,4 L 17,9 L 14,12 L 16,16 Z",
                // Слон -> прицел/остроконечный капюшон снайпера
                UnitKind.Bishop => "M 11,3 L 17,11 L 11,18 L 5,11 Z M 11,7 L 11,14 M 8,10.5 L 14,10.5",
                // Ладья -> башня/крепостной щит
                UnitKind.Rook => "M 5,4 L 8,4 L 8,7 L 10,7 L 10,4 L 12,4 L 12,7 L 14,7 L 14,4 L 17,4 L 16,17 L 6,17 Z",
                // Ферзь -> корона/звезда командира
                UnitKind.Queen => "M 4,15 L 5,6 L 9,11 L 11,4 L 13,11 L 17,6 L 18,15 Z",
                _ => "M 5,15 L 17,15"
            };

            return new System.Windows.Shapes.Path
            {
                Data = Geometry.Parse(pathData),
                Stroke = stroke,
                StrokeThickness = 1.6,
                StrokeLineJoin = PenLineJoin.Round,
                Width = 22,
                Height = 19,
                Stretch = Stretch.Uniform,
                HorizontalAlignment = HorizontalAlignment.Center
            };
        }

        /// <summary>Короткая тематическая подпись роли (не меняет имена в модели).</summary>
        private static string GetWarhammerTag(UnitKind kind) => kind switch
        {
            UnitKind.Pawn => "Гвард",
            UnitKind.Knight => "Байк",
            UnitKind.Bishop => "Снайп",
            UnitKind.Rook => "Дред",
            UnitKind.Queen => "Лорд",
            _ => string.Empty
        };

        /// <summary>Обрабатывает левый клик по клетке в фазе расстановки или боя.</summary>
        private void OnLeftClick(Position pos)
        {
            if (_board.Phase != GamePhase.Battle)
            {
                int team = _board.CurrentTeam;
                bool ok = ToolWallRadio.IsChecked == true
                    ? _board.TryPlaceWall(team, pos)
                    : UnitKindCombo.SelectedItem is ComboItem item && _board.TryPlaceUnit(team, item.Kind, pos);

                if (!ok)
                    _board.BattleLog.Add("Нельзя поставить объект в эту клетку (проверьте зону, лимит 20 провизии или 5 стен).");

                RenderAll();
                return;
            }

            if (_board.GetWinnerTeam() != null) return;
            var clicked = _board.GetUnitAt(pos);

            if (_selectedUnit != null && _selectedUnit.Team == _board.CurrentTeam)
            {
                if (_mode == InteractionMode.Attack && _board.TryAttack(_selectedUnit, pos))
                {
                    CheckVictoryAndRender();
                    return;
                }
                if (_mode == InteractionMode.Move && _board.TryMove(_selectedUnit, pos))
                {
                    CheckVictoryAndRender();
                    return;
                }
            }

            if (clicked != null)
            {
                _selectedUnit = clicked;
                _mode = InteractionMode.Move;
                RenderAll();
            }
        }

        /// <summary>Обрабатывает правый клик по клетке для удаления объекта при расстановке.</summary>
        private void OnRightClick(Position pos)
        {
            if (_board.Phase == GamePhase.Battle) return;
            _board.TryRemovePlacement(_board.CurrentTeam, pos);
            RenderAll();
        }

        /// <summary>Подтверждает расстановку текущей команды.</summary>
        private void ConfirmSetup_Click(object sender, RoutedEventArgs e)
        {
            if (!_board.ConfirmCurrentSetup(out string error))
            {
                MessageBox.Show(error, "Расстановка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            _selectedUnit = null;
            RenderAll();
        }

        /// <summary>Перерисовывает поле и при необходимости показывает окно победы.</summary>
        private void CheckVictoryAndRender()
        {
            RenderAll();
            int? winner = _board.GetWinnerTeam();
            if (winner != null)
                MessageBox.Show($"Победила Команда {winner}!", "Конец боя", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        /// <summary>Переключает режим клика в бою между ходом и атакой.</summary>
        private void ToggleMode_Click(object sender, RoutedEventArgs e)
        {
            _mode = _mode == InteractionMode.Move ? InteractionMode.Attack : InteractionMode.Move;
            RenderAll();
        }

        /// <summary>Завершает ход текущей команды.</summary>
        private void EndTurn_Click(object sender, RoutedEventArgs e)
        {
            _selectedUnit = null;
            _mode = InteractionMode.Move;
            _board.EndTurn();
            RenderAll();
        }

        /// <summary>Сбрасывает расстановку и возвращает игру в начало.</summary>
        private void ResetSetup_Click(object sender, RoutedEventArgs e)
        {
            _selectedUnit = null;
            _mode = InteractionMode.Move;
            _board.ResetToSetup();
            RenderAll();
        }

        /// <summary>Перерисовывает поле при смене выбранного инструмента расстановки.</summary>
        private void ToolChanged(object sender, RoutedEventArgs e)
        {
            if (IsLoaded) RenderAll();
        }
    }
}