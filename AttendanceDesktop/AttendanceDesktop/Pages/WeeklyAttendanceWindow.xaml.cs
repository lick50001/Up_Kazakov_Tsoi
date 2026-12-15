using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace AttendanceDesktop.Pages
{
    public enum AbsenceStatus
    {
        Present = 0,
        Absent = 1,
        Explanatory = 2,
        Excused = 3
    }

    public class LessonColumn
    {
        public string DayName { get; set; }
        public string LessonTitle { get; set; }
    }

    public partial class WeeklyAttendanceWindow : Window
    {
        private readonly string _groupName;
        private List<string> _students;
        private List<LessonColumn> _lessons;
        private Dictionary<string, AbsenceStatus> _statuses = new Dictionary<string, AbsenceStatus>();

        public WeeklyAttendanceWindow(string groupName)
        {
            InitializeComponent();
            _groupName = groupName;
            GroupTitleText.Text = "Группа: " + _groupName;

            LoadWeeks();
        }

        private void LoadWeeks()
        {
            WeekComboBox.Items.Add("07.12.2026 — 12.12.2026");
            WeekComboBox.Items.Add("14.12.2026 — 19.12.2026");
            WeekComboBox.SelectedIndex = 1;
        }

        private void WeekComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (WeekComboBox.SelectedIndex < 0) return;

            LoadMockDataForWeek(WeekComboBox.SelectedIndex);
            BuildTable();
        }

        private void LoadMockDataForWeek(int weekIndex)
        {
            _students = new List<string>
            {
                "Иванов Иван Иванович",
                "Петров Пётр Сергеевич",
                "Сидорова Анна Алексеевна",
                "Козлов Дмитрий Олегович",
                "Смирнова Елена Игоревна"
            };

            _lessons = new List<LessonColumn>
            {
                new LessonColumn { DayName = "Пн", LessonTitle = "1. МДК 02.02" },
                new LessonColumn { DayName = "Пн", LessonTitle = "2. Базы данных" },
                new LessonColumn { DayName = "Вт", LessonTitle = "1. ОАиП" },
                new LessonColumn { DayName = "Вт", LessonTitle = "2. Математика" },
                new LessonColumn { DayName = "Ср", LessonTitle = "1. МДК 02.02" },
                new LessonColumn { DayName = "Чт", LessonTitle = "1. Сети" },
                new LessonColumn { DayName = "Чт", LessonTitle = "2. Физкультура" },
                new LessonColumn { DayName = "Пт", LessonTitle = "1. Базы данных" },
                new LessonColumn { DayName = "Сб", LessonTitle = "1. Практика" }
            };

            _statuses.Clear();

            if (weekIndex == 1)
            {
                _statuses["0_0"] = AbsenceStatus.Absent;
                _statuses["0_1"] = AbsenceStatus.Explanatory;
                _statuses["2_3"] = AbsenceStatus.Excused;
                _statuses["3_5"] = AbsenceStatus.Absent;
                _statuses["4_8"] = AbsenceStatus.Explanatory;
            }
            else
            {
                _statuses["1_2"] = AbsenceStatus.Absent;
                _statuses["2_0"] = AbsenceStatus.Absent;
                _statuses["3_1"] = AbsenceStatus.Excused;
            }
        }

        private void BuildTable()
        {
            AttendanceMatrixGrid.Children.Clear();
            AttendanceMatrixGrid.RowDefinitions.Clear();
            AttendanceMatrixGrid.ColumnDefinitions.Clear();

            AttendanceMatrixGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(220) });
            for (int c = 0; c < _lessons.Count; c++)
            {
                AttendanceMatrixGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(42) });
            }

            AttendanceMatrixGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(36) });
            for (int r = 0; r < _students.Count; r++)
            {
                AttendanceMatrixGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(34) });
            }
            AttendanceMatrixGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(130) });

            AddHeaderCell("Студент", 0, 0, 1, "#F9FAFB");

            int colIndex = 0;
            while (colIndex < _lessons.Count)
            {
                string currentDay = _lessons[colIndex].DayName;
                int span = 1;
                while (colIndex + span < _lessons.Count && _lessons[colIndex + span].DayName == currentDay)
                {
                    span++;
                }

                AddHeaderCell(currentDay, 0, colIndex + 1, span, "#EFF6FF");
                colIndex += span;
            }

            for (int r = 0; r < _students.Count; r++)
            {
                int gridRow = r + 1;

                Border nameCell = new Border
                {
                    BorderBrush = GetBrush("#E5E7EB"),
                    BorderThickness = new Thickness(0, 0, 1, 1),
                    Padding = new Thickness(10, 0, 10, 0),
                    Background = Brushes.White,
                    Child = new TextBlock
                    {
                        Text = _students[r],
                        VerticalAlignment = VerticalAlignment.Center,
                        FontSize = 13,
                        Foreground = GetBrush("#111827")
                    }
                };
                Grid.SetRow(nameCell, gridRow);
                Grid.SetColumn(nameCell, 0);
                AttendanceMatrixGrid.Children.Add(nameCell);

                for (int c = 0; c < _lessons.Count; c++)
                {
                    string key = r + "_" + c;
                    AbsenceStatus status = _statuses.ContainsKey(key) ? _statuses[key] : AbsenceStatus.Present;

                    Border cell = new Border
                    {
                        BorderBrush = GetBrush("#E5E7EB"),
                        BorderThickness = new Thickness(0, 0, 1, 1),
                        Background = GetStatusBrush(status),
                        Cursor = Cursors.Hand,
                        Tag = key
                    };
                    cell.MouseLeftButtonDown += StatusCell_Click;

                    Grid.SetRow(cell, gridRow);
                    Grid.SetColumn(cell, c + 1);
                    AttendanceMatrixGrid.Children.Add(cell);
                }
            }

            int bottomRow = _students.Count + 1;
            AddHeaderCell("Пары", bottomRow, 0, 1, "#F9FAFB");

            for (int c = 0; c < _lessons.Count; c++)
            {
                TextBlock rotatedText = new TextBlock
                {
                    Text = _lessons[c].LessonTitle,
                    FontSize = 12,
                    Foreground = GetBrush("#374151"),
                    VerticalAlignment = VerticalAlignment.Center,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    LayoutTransform = new RotateTransform(-90)
                };

                Border lessonCell = new Border
                {
                    BorderBrush = GetBrush("#E5E7EB"),
                    BorderThickness = new Thickness(0, 0, 1, 1),
                    Background = GetBrush("#F9FAFB"),
                    Padding = new Thickness(2, 6, 2, 6),
                    Child = rotatedText


                };

                Grid.SetRow(lessonCell, bottomRow);
                Grid.SetColumn(lessonCell, c + 1);
                AttendanceMatrixGrid.Children.Add(lessonCell);
            }
        }

        private void StatusCell_Click(object sender, MouseButtonEventArgs e)
        {
            Border cell = sender as Border;
            if (cell == null || cell.Tag == null) return;

            string key = cell.Tag.ToString();
            AbsenceStatus current = _statuses.ContainsKey(key) ? _statuses[key] : AbsenceStatus.Present;
            AbsenceStatus next = (AbsenceStatus)(((int)current + 1) % 4);

            _statuses[key] = next;
            cell.Background = GetStatusBrush(next);
        }

        private void AddHeaderCell(string text, int row, int col, int colSpan, string bgHex)
        {
            Border border = new Border
            {
                BorderBrush = GetBrush("#E5E7EB"),
                BorderThickness = new Thickness(0, 0, 1, 1),
                Background = GetBrush(bgHex),
                Child = new TextBlock
                {
                    Text = text,
                    FontSize = 13,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = GetBrush("#111827"),
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                }
            };

            Grid.SetRow(border, row);
            Grid.SetColumn(border, col);
            Grid.SetColumnSpan(border, colSpan);
            AttendanceMatrixGrid.Children.Add(border);
        }

        private SolidColorBrush GetStatusBrush(AbsenceStatus status)
        {
            switch (status)
            {
                case AbsenceStatus.Absent: return GetBrush("#DC2626");
                case AbsenceStatus.Explanatory: return GetBrush("#FACC15");
                case AbsenceStatus.Excused: return GetBrush("#16A34A");
                default: return Brushes.White;
            }
        }

        private SolidColorBrush GetBrush(string hex)
        {
            return (SolidColorBrush)new BrushConverter().ConvertFromString(hex);
        }
    }
}