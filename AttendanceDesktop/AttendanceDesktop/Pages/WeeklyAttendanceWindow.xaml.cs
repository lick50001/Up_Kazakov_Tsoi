using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using AttendanceDesktop.Context;
using AttendanceDesktop.Models;

namespace AttendanceDesktop.Pages
{
    public partial class WeeklyAttendanceWindow : Window
    {
        private const string NoGroupLabel = "Без группы";
        private static readonly string[] DayNames = { "Пн", "Вт", "Ср", "Чт", "Пт" };

        private class DayColumnSlot
        {
            public DateTime Date { get; set; }
            public int DayIndex { get; set; }
            public ScheduleLessonItem Lesson { get; set; }
            public string CellSlotKey { get; set; }
        }

        private readonly string _groupName;
        private readonly ApiContext _api = new ApiContext();
        private readonly ScheduleApiContext _scheduleApi = new ScheduleApiContext();

        private DateTime _currentWeekMonday;
        private List<StudentItemDto> _groupStudents = new List<StudentItemDto>();
        private List<ScheduleLessonItem> _allGroupLessons = new List<ScheduleLessonItem>();
        private Dictionary<int, List<AttendanceRecordDto>> _recordsByLessonId = new Dictionary<int, List<AttendanceRecordDto>>();
        private readonly Dictionary<string, string> _manualStatuses = new Dictionary<string, string>();

        public WeeklyAttendanceWindow(string groupName)
        {
            InitializeComponent();
            _groupName = groupName ?? "";
            Title = "Ведомость — " + _groupName;
            HeaderTitleText.Text = "Группа: " + _groupName;

            DateTime today = DateTime.Today;
            int diffFromMonday = (7 + ((int)today.DayOfWeek - (int)DayOfWeek.Monday)) % 7;
            _currentWeekMonday = today.AddDays(-diffFromMonday);

            Loaded += WeeklyAttendanceWindow_Loaded;
        }

        private async void WeeklyAttendanceWindow_Loaded(object sender, RoutedEventArgs e)
        {
            await LoadDataAsync();
        }

        private async void RefreshButton_Click(object sender, RoutedEventArgs e)
        {
            await LoadDataAsync();
        }

        private void PrevWeekButton_Click(object sender, RoutedEventArgs e)
        {
            _currentWeekMonday = _currentWeekMonday.AddDays(-7);
            BuildTable();
        }

        private void NextWeekButton_Click(object sender, RoutedEventArgs e)
        {
            _currentWeekMonday = _currentWeekMonday.AddDays(7);
            BuildTable();
        }

        private async Task LoadDataAsync()
        {
            try
            {
                RefreshButton.IsEnabled = false;
                PrevWeekButton.IsEnabled = false;
                NextWeekButton.IsEnabled = false;

                Task < List < StudentItemDto>> studentsTask = _api.GetStudentsAsync();
                Task < List < ScheduleLessonItem>> scheduleTask = _scheduleApi.GetScheduleLessonsAsync();

                await Task.WhenAll(studentsTask, scheduleTask);

                List<StudentItemDto> allStudents = studentsTask.Result ?? new List<StudentItemDto>();
                List<ScheduleLessonItem> allLessons = scheduleTask.Result ?? new List<ScheduleLessonItem>();

                // Фильтруем по текущему преподавателю, если выполнен вход
                if (TeacherSession.IsLoggedIn)
                {
                    int teacherId = TeacherSession.CurrentTeacher.Id;
                    allLessons = allLessons
                        .Where(l => l.TeacherId == teacherId)
                        .ToList();
                }

                if (_groupName == NoGroupLabel)
                {
                    _groupStudents = allStudents
                        .Where(s => string.IsNullOrWhiteSpace(s.GroupName))
                        .OrderBy(s => s.FullName)
                        .ToList();
                }
                else
                {
                    string normalizedTarget = ScheduleApiContext.NormalizeGroupName(_groupName);
                    _groupStudents = allStudents
                        .Where(s => !string.IsNullOrWhiteSpace(s.GroupName) &&
                                    ScheduleApiContext.NormalizeGroupName(s.GroupName) == normalizedTarget)
                        .OrderBy(s => s.FullName)
                        .ToList();
                }

                string normalizedGroup = ScheduleApiContext.NormalizeGroupName(_groupName);
                List<ScheduleLessonItem> matchedLessons = new List<ScheduleLessonItem>();

                if (!string.IsNullOrWhiteSpace(normalizedGroup) && _groupName != NoGroupLabel)
                {
                    matchedLessons = allLessons
                        .Where(l => ScheduleApiContext.NormalizeGroupName(l.GroupName) == normalizedGroup)
                        .ToList();
                }

                List<ScheduleLessonItem> realSchedule = matchedLessons.Where(l => l.IsFromSchedule).ToList();
                List<ScheduleLessonItem> source = realSchedule.Count > 0 ? realSchedule : matchedLessons;

                _allGroupLessons = source
                    .GroupBy(l => l.ScheduleId)
                    .Select(g => g.First())
                    .OrderBy(l => l.Date ?? DateTime.MaxValue)
                    .ThenBy(l => l.NumberPair)
                    .ThenBy(l => l.ScheduleId)
                    .ToList();

                _recordsByLessonId = new Dictionary<int, List<AttendanceRecordDto>>();
                List < Task < KeyValuePair < int, List < AttendanceRecordDto>>>> tasks =
                    new List<Task<KeyValuePair<int, List<AttendanceRecordDto>>>>();

                foreach (ScheduleLessonItem lesson in _allGroupLessons)
                {
                    tasks.Add(FetchLessonRecordsSafeAsync(lesson.ScheduleId));
                }

                KeyValuePair < int, List < AttendanceRecordDto>>[] fetched = await Task.WhenAll(tasks);
                foreach (KeyValuePair < int, List < AttendanceRecordDto>> pair in fetched)
                {
                    _recordsByLessonId[pair.Key] = pair.Value;
                }

                BuildTable();
            }
            catch (Exception ex)
            {
                ActionLogger.Add("Ошибка", "Ошибка загрузки ведомости: " + ex.Message);
                MessageBox.Show("Не удалось загрузить ведомость: " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                RefreshButton.IsEnabled = true;
                PrevWeekButton.IsEnabled = true;
                NextWeekButton.IsEnabled = true;
            }
        }

        private async Task<KeyValuePair<int, List<AttendanceRecordDto>>> FetchLessonRecordsSafeAsync(int lessonId)
        {
            try
            {
                List<AttendanceRecordDto> list = await _api.GetLessonAttendanceAsync(lessonId);
                return new KeyValuePair<int, List<AttendanceRecordDto>>(lessonId, list ?? new List<AttendanceRecordDto>());
            }
            catch
            {
                return new KeyValuePair<int, List<AttendanceRecordDto>>(lessonId, new List<AttendanceRecordDto>());
            }
        }

        private void BuildTable()
        {
            DateTime friday = _currentWeekMonday.AddDays(4);
            WeekRangeText.Text = _currentWeekMonday.ToString("dd.MM.yyyy") + " — " + friday.ToString("dd.MM.yyyy");

            AttendanceTableGrid.Children.Clear();
            AttendanceTableGrid.RowDefinitions.Clear();
            AttendanceTableGrid.ColumnDefinitions.Clear();

            List<DayColumnSlot> slots = new List<DayColumnSlot>();
            int[] daySpans = new int[5];

            for (int dayIndex = 0; dayIndex < 5; dayIndex++)
            {
                DateTime dayDate = _currentWeekMonday.AddDays(dayIndex);
                int apiDayNumber = dayIndex + 1; List<ScheduleLessonItem> dayLessons = _allGroupLessons
                    .Where(l => (l.Date.HasValue && l.Date.Value.Date == dayDate) ||
                                (!l.Date.HasValue && l.DayOfWeek == apiDayNumber))
                    .OrderBy(l => l.NumberPair)
                    .ThenBy(l => l.ScheduleId)
                    .ToList();

                if (dayLessons.Count > 0)
                {
                    daySpans[dayIndex] = dayLessons.Count;
                    foreach (ScheduleLessonItem lesson in dayLessons)
                    {
                        slots.Add(new DayColumnSlot
                        {
                            Date = dayDate,
                            DayIndex = dayIndex,
                            Lesson = lesson,
                            CellSlotKey = "L_" + lesson.ScheduleId
                        });
                    }
                }
                else
                {
                    daySpans[dayIndex] = 1;
                    slots.Add(new DayColumnSlot
                    {
                        Date = dayDate,
                        DayIndex = dayIndex,
                        Lesson = null,
                        CellSlotKey = "D_" + dayDate.ToString("yyyyMMdd")
                    });
                }
            }

            AttendanceTableGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(230) });
            for (int i = 0; i < slots.Count; i++)
            {
                AttendanceTableGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(110) });
            }

            AttendanceTableGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(36) });
            AttendanceTableGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(28) });
            for (int r = 0; r < _groupStudents.Count; r++)
            {
                AttendanceTableGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(34) });
            }
            AttendanceTableGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            Border studentHeader = CreateCellBorder("#F3F4F6", new TextBlock
            {
                Text = "Студент",
                FontWeight = FontWeights.SemiBold,
                FontSize = 13,
                Foreground = BrushFromHex("#111827"),
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Left,
                Margin = new Thickness(10, 0, 10, 0)
            });
            Grid.SetRow(studentHeader, 0);
            Grid.SetRowSpan(studentHeader, 2);
            Grid.SetColumn(studentHeader, 0);
            AttendanceTableGrid.Children.Add(studentHeader);

            int colCursor = 1;
            for (int dayIndex = 0; dayIndex < 5; dayIndex++)
            {
                DateTime dayDate = _currentWeekMonday.AddDays(dayIndex);
                bool isToday = dayDate.Date == DateTime.Today;

                Border dayHeader = CreateCellBorder(isToday ? "#EFF6FF" : "#F3F4F6", new TextBlock
                {
                    Text = DayNames[dayIndex] + " (" + dayDate.ToString("dd.MM") + ")",
                    FontWeight = FontWeights.SemiBold,
                    FontSize = 13,
                    Foreground = BrushFromHex(isToday ? "#1D4ED8" : "#111827"),
                    VerticalAlignment = VerticalAlignment.Center,
                    HorizontalAlignment = HorizontalAlignment.Center
                });
                Grid.SetRow(dayHeader, 0);
                Grid.SetColumn(dayHeader, colCursor);
                Grid.SetColumnSpan(dayHeader, daySpans[dayIndex]);
                AttendanceTableGrid.Children.Add(dayHeader);

                colCursor += daySpans[dayIndex];
            }

            for (int i = 0; i < slots.Count; i++)
            {
                DayColumnSlot slot = slots[i];
                string pairTitle = slot.Lesson!= null
                    ? (slot.Lesson.NumberPair + " пара")
                    : "—";

                Border pairHeader = CreateCellBorder("#F9FAFB", new TextBlock
                {
                    Text = pairTitle,
                    FontSize = 12,
                    Foreground = BrushFromHex("#4B5563"),
                    VerticalAlignment = VerticalAlignment.Center,
                    HorizontalAlignment = HorizontalAlignment.Center
                });

                if (slot.Lesson != null)
                {
                    pairHeader.ToolTip = "ID пары: " + slot.Lesson.ScheduleId + "\nПреподаватель: " + (slot.Lesson.TeacherName ?? "—");
                }

                Grid.SetRow(pairHeader, 1);
                Grid.SetColumn(pairHeader, i + 1);
                AttendanceTableGrid.Children.Add(pairHeader);
            }

            List < Dictionary < int, AttendanceRecordDto>> recordsBySlot = new List<Dictionary<int, AttendanceRecordDto>>();
            foreach (DayColumnSlot slot in slots)
            {
                Dictionary<int, AttendanceRecordDto> map = new Dictionary<int, AttendanceRecordDto>();
                List<AttendanceRecordDto> list;
                if (slot.Lesson != null && _recordsByLessonId.TryGetValue(slot.Lesson.ScheduleId, out list) && list != null)
                {
                    foreach (AttendanceRecordDto rec in list)
                    {
                        map[rec.IdStudent] = rec;
                    }
                }
                recordsBySlot.Add(map);
            }

            for (int sIndex = 0; sIndex < _groupStudents.Count; sIndex++)
            {
                StudentItemDto student = _groupStudents[sIndex];
                int row = sIndex + 2;

                Border nameCell = CreateCellBorder("#FFFFFF", new TextBlock
                {
                    Text = student.FullName,
                    FontSize = 13,
                    Foreground = BrushFromHex("#111827"),
                    VerticalAlignment = VerticalAlignment.Center,
                    TextTrimming = TextTrimming.CharacterEllipsis,
                    Margin = new Thickness(10, 0, 8, 0)
                });
                Grid.SetRow(nameCell, row);
                Grid.SetColumn(nameCell, 0);
                AttendanceTableGrid.Children.Add(nameCell);

                for (int cIndex = 0; cIndex < slots.Count; cIndex++)
                {
                    DayColumnSlot slot = slots[cIndex];
                    string manualKey = student.Id + "_" + slot.CellSlotKey;

                    string statusCode;
                    if (!_manualStatuses.TryGetValue(manualKey, out statusCode))
                    {
                        AttendanceRecordDto rec;
                        recordsBySlot[cIndex].TryGetValue(student.Id, out rec);
                        statusCode = ResolveStatusFromRecord(rec);
                    }

                    TextBlock statusText = new TextBlock
                    {
                        FontSize = 13,
                        FontWeight = FontWeights.Bold,
                        VerticalAlignment = VerticalAlignment.Center,
                        HorizontalAlignment = HorizontalAlignment.Center
                    };

                    Border statusCell = CreateCellBorder("#FFFFFF", statusText);
                    statusCell.Cursor = Cursors.Hand;
                    ApplyStatusStyle(statusCell, statusText, statusCode);

                    string capturedKey = manualKey;
                    string capturedStudentName = student.FullName;
                    string capturedDayInfo = DayNames[slot.DayIndex] + " " + slot.Date.ToString("dd.MM");
                    statusCell.MouseLeftButtonUp += (sender, args) =>
                    {
                        OpenStatusMenu(statusCell, statusText, capturedKey, capturedStudentName, capturedDayInfo);
                    };

                    Grid.SetRow(statusCell, row);


                    Grid.SetColumn(statusCell, cIndex + 1);
                    AttendanceTableGrid.Children.Add(statusCell);
                }
            }

            int footerRow = _groupStudents.Count + 2;

            Border discLabelCell = CreateCellBorder("#F3F4F6", new TextBlock
            {
                Text = "Дисциплина",
                FontWeight = FontWeights.SemiBold,
                FontSize = 13,
                Foreground = BrushFromHex("#111827"),
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(10, 8, 10, 8)
            });
            Grid.SetRow(discLabelCell, footerRow);
            Grid.SetColumn(discLabelCell, 0);
            AttendanceTableGrid.Children.Add(discLabelCell);

            for (int i = 0; i < slots.Count; i++)
            {
                DayColumnSlot slot = slots[i];
                string discText = "—";
                string tooltipText = "Нет пары";

                if (slot.Lesson != null)
                {
                    discText = !string.IsNullOrWhiteSpace(slot.Lesson.DisciplineCode)
                        ? slot.Lesson.DisciplineCode
                        : slot.Lesson.DisciplineName;

                    string fullDisc = string.IsNullOrWhiteSpace(slot.Lesson.DisciplineCode)
                        ? slot.Lesson.DisciplineName
                        : (slot.Lesson.DisciplineCode + " " + slot.Lesson.DisciplineName);

                    tooltipText = fullDisc + "\nПреподаватель: " + (slot.Lesson.TeacherName ?? "—");
                }

                Border discCell = CreateCellBorder("#F9FAFB", new TextBlock
                {
                    Text = discText,
                    FontSize = 12,
                    FontWeight = FontWeights.Medium,
                    Foreground = BrushFromHex("#374151"),
                    TextWrapping = TextWrapping.Wrap,
                    TextAlignment = TextAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Margin = new Thickness(4, 6, 4, 6)
                });
                discCell.ToolTip = tooltipText;

                Grid.SetRow(discCell, footerRow);
                Grid.SetColumn(discCell, i + 1);
                AttendanceTableGrid.Children.Add(discCell);
            }
        }

        private void OpenStatusMenu(Border cell, TextBlock textBlock, string manualKey, string studentName, string dayInfo)
        {
            ContextMenu menu = new ContextMenu();

            menu.Items.Add(CreateMenuItem("Был (пусто)", "", cell, textBlock, manualKey, studentName, dayInfo));
            menu.Items.Add(new Separator());
            menu.Items.Add(CreateMenuItem("2 — Без объяснительной (красный)", "absent_no_excuse", cell, textBlock, manualKey, studentName, dayInfo));
            menu.Items.Add(CreateMenuItem("2 — Неуважительная причина (жёлтый)", "absent_unexcused", cell, textBlock, manualKey, studentName, dayInfo));
            menu.Items.Add(CreateMenuItem("2 — Уважительная причина (зелёный)", "absent_excused", cell, textBlock, manualKey, studentName, dayInfo));

            menu.PlacementTarget = cell;
            menu.IsOpen = true;
        }

        private MenuItem CreateMenuItem(string header, string statusCode, Border cell, TextBlock textBlock, string manualKey, string studentName, string dayInfo)
        {
            MenuItem item = new MenuItem { Header = header };
            item.Click += (s, e) =>
            {
                _manualStatuses[manualKey] = statusCode;
                ApplyStatusStyle(cell, textBlock, statusCode);
                ActionLogger.Add("Ведомость", studentName + " (" + dayInfo + "): " + header);
            };
            return item;
        }

        private string ResolveStatusFromRecord(AttendanceRecordDto rec)
        {
            if (rec == null || string.IsNullOrWhiteSpace(rec.Status))
                return "";

            string status = rec.Status.Trim().ToLowerInvariant();
            if (status == "present" || status == "late")
                return "";

            if (status == "excused")
                return "absent_excused";

            if (status == "absent")
            {
                if (string.IsNullOrWhiteSpace(rec.ExcuseStatus))
                    return "absent_no_excuse";

                string excuse = rec.ExcuseStatus.Trim().ToLowerInvariant();
                if (excuse == "none" || excuse == "нет" || excuse == "без объяснительной")
                    return "absent_no_excuse";

                if (excuse == "approved" || excuse == "valid" || excuse == "excused" || excuse == "respectful" ||
                    excuse == "уважительная" || excuse == "одобрена" || excuse == "принята" || excuse == "подтверждена")
                    return "absent_excused";

                return "absent_unexcused";
            }

            return "";
        }

        private void ApplyStatusStyle(Border cell, TextBlock textBlock, string statusCode)
        {
            switch (statusCode)
            {
                case "absent_no_excuse":
                    cell.Background = BrushFromHex("#FECACA");
                    textBlock.Foreground = BrushFromHex("#991B1B");
                    textBlock.Text = "2";
                    break;
                case "absent_unexcused":
                    cell.Background = BrushFromHex("#FEF08A");
                    textBlock.Foreground = BrushFromHex("#854D0E");
                    textBlock.Text = "2";
                    break;
                case "absent_excused":
                    cell.Background = BrushFromHex("#BBF7D0");
                    textBlock.Foreground = BrushFromHex("#166534");
                    textBlock.Text = "2";
                    break;
                default:
                    cell.Background = BrushFromHex("#FFFFFF");
                    textBlock.Foreground = BrushFromHex("#111827");
                    textBlock.Text = "";
                    break;
            }
        }

        private Border CreateCellBorder(string bgHex, UIElement child)
        {
            return new Border
            {
                Background = BrushFromHex(bgHex),
                BorderBrush = BrushFromHex("#D1D5DB"),
                BorderThickness = new Thickness(0, 0, 1, 1),
                Child = child
            };
        }

        private SolidColorBrush BrushFromHex(string hex)
        {
            return (SolidColorBrush)(new BrushConverter().ConvertFrom(hex));
        }
    }
}