using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.Win32;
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
            public int DisplayPairNumber { get; set; }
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

        private List<DayColumnSlot> _currentSlots = new List<DayColumnSlot>();
        private int[] _currentDaySpans = new int[5];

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
                ExportButton.IsEnabled = false;
                PrevWeekButton.IsEnabled = false;
                NextWeekButton.IsEnabled = false;

                Task < List < StudentItemDto>> studentsTask = _api.GetStudentsAsync();
                Task < List < ScheduleLessonItem>> scheduleTask = _scheduleApi.GetScheduleLessonsAsync();

                await Task.WhenAll(studentsTask, scheduleTask);

                List<StudentItemDto> allStudents = studentsTask.Result ?? new List<StudentItemDto>();
                List<ScheduleLessonItem> allLessons = scheduleTask.Result ?? new List<ScheduleLessonItem>();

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
                ExportButton.IsEnabled = true;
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
            catch (Exception ex)
            {
                ActionLogger.Add("Ошибка", $"Ведомость: пара #{lessonId} — {ex.Message}");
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
                int apiDayNumber = dayIndex + 1;

                List<ScheduleLessonItem> dayLessons = _allGroupLessons
                    .Where(l => (l.Date.HasValue && l.Date.Value.Date == dayDate) ||
                                (!l.Date.HasValue && l.DayOfWeek == apiDayNumber))
                    .OrderBy(l => l.NumberPair)
                    .ThenBy(l => l.ScheduleId)
                    .ToList();

                if (dayLessons.Count > 0)
                {
                    daySpans[dayIndex] = dayLessons.Count;
                    for (int pIndex = 0; pIndex < dayLessons.Count; pIndex++)
                    {
                        ScheduleLessonItem lesson = dayLessons[pIndex];
                        int pairNumber = lesson.NumberPair > 0 ? lesson.NumberPair : (pIndex + 1);

                        slots.Add(new DayColumnSlot
                        {
                            Date = dayDate,
                            DayIndex = dayIndex,
                            DisplayPairNumber = pairNumber,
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
                        DisplayPairNumber = 0,
                        Lesson = null,
                        CellSlotKey = "D_" + dayDate.ToString("yyyyMMdd")
                    });
                }
            }

            _currentSlots = slots;
            _currentDaySpans = daySpans;

            AttendanceTableGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(38) });
            AttendanceTableGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(220) });
            for (int i = 0; i < slots.Count; i++)
            {
                AttendanceTableGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(110) });
            }

            AttendanceTableGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(36) });
            AttendanceTableGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(30) });
            for (int r = 0; r < _groupStudents.Count; r++)
            {
                AttendanceTableGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(34) });
            }
            AttendanceTableGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            Border numHeader = CreateCellBorder("#F3F4F6", new TextBlock
            {
                Text = "№",
                FontWeight = FontWeights.SemiBold,
                FontSize = 13,
                Foreground = BrushFromHex("#111827"),
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center
            });
            Grid.SetRow(numHeader, 0);
            Grid.SetRowSpan(numHeader, 2);
            Grid.SetColumn(numHeader, 0);
            AttendanceTableGrid.Children.Add(numHeader);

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
            Grid.SetColumn(studentHeader, 1);
            AttendanceTableGrid.Children.Add(studentHeader);

            Border pairNumberLabel = CreateCellBorder("#F9FAFB", new TextBlock
            {
                Text = "№ пары",
                FontWeight = FontWeights.SemiBold,
                FontSize = 12,
                Foreground = BrushFromHex("#4B5563"),
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(8, 0, 10, 0)
            });
            Grid.SetRow(pairNumberLabel, 1);
            Grid.SetColumn(pairNumberLabel, 1);
            AttendanceTableGrid.Children.Add(pairNumberLabel);

            int colCursor = 2;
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
                string pairTitle = slot.Lesson != null
                    ? ("Пара №" + slot.DisplayPairNumber)
                    : "—";

                Border pairHeader = CreateCellBorder("#F9FAFB", new TextBlock
                {
                    Text = pairTitle,
                    FontSize = 12,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = BrushFromHex(slot.Lesson != null ? "#374151" : "#9CA3AF"),
                    VerticalAlignment = VerticalAlignment.Center,
                    HorizontalAlignment = HorizontalAlignment.Center
                });

                if (slot.Lesson != null)
                {
                    pairHeader.ToolTip = "ID пары: " + slot.Lesson.ScheduleId + "\nПреподаватель: " + (slot.Lesson.TeacherName ?? "—");
                }

                Grid.SetRow(pairHeader, 1);
                Grid.SetColumn(pairHeader, i + 2);
                AttendanceTableGrid.Children.Add(pairHeader);
            }

            for (int sIndex = 0; sIndex < _groupStudents.Count; sIndex++)
            {
                StudentItemDto student = _groupStudents[sIndex];
                int row = sIndex + 2;

                Border indexCell = CreateCellBorder("#FFFFFF", new TextBlock
                {
                    Text = (sIndex + 1).ToString(),
                    FontSize = 12,
                    Foreground = BrushFromHex("#6B7280"),
                    VerticalAlignment = VerticalAlignment.Center,
                    HorizontalAlignment = HorizontalAlignment.Center
                });
                Grid.SetRow(indexCell, row);
                Grid.SetColumn(indexCell, 0);
                AttendanceTableGrid.Children.Add(indexCell);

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
                Grid.SetColumn(nameCell, 1);
                AttendanceTableGrid.Children.Add(nameCell);

                for (int cIndex = 0; cIndex < slots.Count; cIndex++)
                {
                    DayColumnSlot slot = slots[cIndex];
                    string manualKey = student.Id + "_" + slot.CellSlotKey;
                    string statusCode = GetEffectiveStatusCode(student.Id, slot);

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
                    string capturedDayInfo = DayNames[slot.DayIndex] + " " + slot.Date.ToString("dd.MM") +
                                             (slot.DisplayPairNumber > 0 ? (", пара №" + slot.DisplayPairNumber) : "");
                    statusCell.MouseLeftButtonUp += (sender, args) =>
                    {
                        OpenStatusMenu(statusCell, statusText, slot, student.Id, capturedKey, capturedStudentName, capturedDayInfo);
                    };

                    Grid.SetRow(statusCell, row);
                    Grid.SetColumn(statusCell, cIndex + 2);
                    AttendanceTableGrid.Children.Add(statusCell);
                }
            }

            int footerRow = _groupStudents.Count + 2;

            Border discEmptyNum = CreateCellBorder("#F3F4F6", new TextBlock { Text = "" });
            Grid.SetRow(discEmptyNum, footerRow);
            Grid.SetColumn(discEmptyNum, 0);
            AttendanceTableGrid.Children.Add(discEmptyNum);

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
            Grid.SetColumn(discLabelCell, 1);
            AttendanceTableGrid.Children.Add(discLabelCell);

            for (int i = 0; i < slots.Count; i++)
            {
                DayColumnSlot slot = slots[i];
                string discText = GetDisciplineShortText(slot);
                string tooltipText = "Нет пары";

                if (slot.Lesson != null)
                {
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
                Grid.SetColumn(discCell, i + 2);
                AttendanceTableGrid.Children.Add(discCell);
            }
        }

        private string GetEffectiveStatusCode(int studentId, DayColumnSlot slot)
        {
            string manualKey = studentId + "_" + slot.CellSlotKey;
            string manualStatus;
            if (_manualStatuses.TryGetValue(manualKey, out manualStatus))
                return manualStatus;

            if (slot.Lesson == null)
                return "";

            List<AttendanceRecordDto> list;
            if (_recordsByLessonId.TryGetValue(slot.Lesson.ScheduleId, out list) && list != null)
            {
                AttendanceRecordDto rec = list.FirstOrDefault(r => r.IdStudent == studentId);
                return ResolveStatusFromRecord(rec);
            }

            return "";
        }

        private string GetDisciplineShortText(DayColumnSlot slot)
        {
            if (slot.Lesson == null)
                return "—";

            return !string.IsNullOrWhiteSpace(slot.Lesson.DisciplineCode)
                ? slot.Lesson.DisciplineCode
                : slot.Lesson.DisciplineName;
        }

        private void ExportButton_Click(object sender, RoutedEventArgs e)
        {
            if (_groupStudents.Count == 0 || _currentSlots.Count == 0)
            {
                MessageBox.Show("Нет данных для экспорта.", "Внимание", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            DateTime friday = _currentWeekMonday.AddDays(4);
            string safeGroup = SanitizeFileName(_groupName);
            string defaultName = "Ведомость_" + safeGroup + "_" +
                                 _currentWeekMonday.ToString("dd.MM") + "-" + friday.ToString("dd.MM.yyyy");

            SaveFileDialog dialog = new SaveFileDialog
            {
                Title = "Сохранить ведомость в файл",
                Filter = "Excel ведомость с цветами (*.xls)|*.xls|CSV таблица (*.csv)|*.csv|HTML документ (*.html)|*.html",
                DefaultExt = ".xls",
                FileName = defaultName
            };

            if (dialog.ShowDialog() != true)
                return;

            try
            {
                string ext = (Path.GetExtension(dialog.FileName) ?? "").ToLowerInvariant();
                if (ext == ".csv")
                {
                    File.WriteAllText(dialog.FileName, BuildCsvExport(), new UTF8Encoding(true));
                }
                else if (ext == ".html" || ext == ".htm")
                {
                    File.WriteAllText(dialog.FileName, BuildHtmlExport(), new UTF8Encoding(true));
                }
                else
                {
                    File.WriteAllText(dialog.FileName, BuildExcelXmlExport(), new UTF8Encoding(true));
                }

                ActionLogger.Add("Ведомость", "Ведомость группы «" + _groupName + ">> сохранена в файл " + Path.GetFileName(dialog.FileName));
                MessageBox.Show("Ведомость успешно сохранена:\n" + dialog.FileName, "Готово", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                ActionLogger.Add("Ошибка", "Ошибка экспорта ведомости: " + ex.Message);
                MessageBox.Show("Не удалось сохранить файл: " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private string BuildExcelXmlExport()
        {
            DateTime friday = _currentWeekMonday.AddDays(4


);
            int totalCols = 2 + _currentSlots.Count;
            StringBuilder sb = new StringBuilder();

            sb.AppendLine("<?xml version=\"1.0\" encoding=\"UTF-8\"?>");
            sb.AppendLine("<?mso-application progid=\"Excel.Sheet\"?>");
            sb.AppendLine("<Workbook xmlns=\"urn:schemas-microsoft-com:office:spreadsheet\" xmlns:ss=\"urn:schemas-microsoft-com:office:spreadsheet\">");
            sb.AppendLine("  <Styles>");
            sb.AppendLine("    <Style ss:ID=\"Title\"><Font ss:FontName=\"Calibri\" ss:Size=\"13\" ss:Bold=\"1\"/><Alignment ss:Vertical=\"Center\"/></Style>");
            sb.AppendLine("    <Style ss:ID=\"Header\"><Font ss:FontName=\"Calibri\" ss:Size=\"11\" ss:Bold=\"1\"/><Alignment ss:Horizontal=\"Center\" ss:Vertical=\"Center\" ss:WrapText=\"1\"/><Interior ss:Color=\"#F3F4F6\" ss:Pattern=\"Solid\"/><Borders><Border ss:Position=\"Bottom\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\"/><Border ss:Position=\"Left\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\"/><Border ss:Position=\"Right\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\"/><Border ss:Position=\"Top\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\"/></Borders></Style>");
            sb.AppendLine("    <Style ss:ID=\"SubHeader\"><Font ss:FontName=\"Calibri\" ss:Size=\"10\" ss:Bold=\"1\"/><Alignment ss:Horizontal=\"Center\" ss:Vertical=\"Center\"/><Interior ss:Color=\"#F9FAFB\" ss:Pattern=\"Solid\"/><Borders><Border ss:Position=\"Bottom\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\"/><Border ss:Position=\"Left\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\"/><Border ss:Position=\"Right\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\"/><Border ss:Position=\"Top\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\"/></Borders></Style>");
            sb.AppendLine("    <Style ss:ID=\"StudentName\"><Font ss:FontName=\"Calibri\" ss:Size=\"11\"/><Alignment ss:Horizontal=\"Left\" ss:Vertical=\"Center\"/><Borders><Border ss:Position=\"Bottom\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\"/><Border ss:Position=\"Left\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\"/><Border ss:Position=\"Right\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\"/><Border ss:Position=\"Top\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\"/></Borders></Style>");
            sb.AppendLine("    <Style ss:ID=\"CellWhite\"><Font ss:FontName=\"Calibri\" ss:Size=\"11\"/><Alignment ss:Horizontal=\"Center\" ss:Vertical=\"Center\"/><Interior ss:Color=\"#FFFFFF\" ss:Pattern=\"Solid\"/><Borders><Border ss:Position=\"Bottom\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\"/><Border ss:Position=\"Left\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\"/><Border ss:Position=\"Right\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\"/><Border ss:Position=\"Top\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\"/></Borders></Style>");
            sb.AppendLine("    <Style ss:ID=\"CellRed\"><Font ss:FontName=\"Calibri\" ss:Size=\"11\" ss:Bold=\"1\" ss:Color=\"#991B1B\"/><Alignment ss:Horizontal=\"Center\" ss:Vertical=\"Center\"/><Interior ss:Color=\"#FECACA\" ss:Pattern=\"Solid\"/><Borders><Border ss:Position=\"Bottom\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\"/><Border ss:Position=\"Left\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\"/><Border ss:Position=\"Right\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\"/><Border ss:Position=\"Top\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\"/></Borders></Style>");
            sb.AppendLine("    <Style ss:ID=\"CellYellow\"><Font ss:FontName=\"Calibri\" ss:Size=\"11\" ss:Bold=\"1\" ss:Color=\"#854D0E\"/><Alignment ss:Horizontal=\"Center\" ss:Vertical=\"Center\"/><Interior ss:Color=\"#FEF08A\" ss:Pattern=\"Solid\"/><Borders><Border ss:Position=\"Bottom\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\"/><Border ss:Position=\"Left\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\"/><Border ss:Position=\"Right\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\"/><Border ss:Position=\"Top\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\"/></Borders></Style>");
            sb.AppendLine("    <Style ss:ID=\"CellGreen\"><Font ss:FontName=\"Calibri\" ss:Size=\"11\" ss:Bold=\"1\" ss:Color=\"#166534\"/><Alignment ss:Horizontal=\"Center\" ss:Vertical=\"Center\"/><Interior ss:Color=\"#BBF7D0\" ss:Pattern=\"Solid\"/><Borders><Border ss:Position=\"Bottom\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\"/><Border ss:Position=\"Left\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\"/><Border ss:Position=\"Right\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\"/><Border ss:Position=\"Top\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\"/></Borders></Style>");
            sb.AppendLine("  </Styles>");
            sb.AppendLine("  <Worksheet ss:Name=\"Ведомость\">");
            sb.AppendLine("    <Table>");
            sb.AppendLine("      <Column ss:Width=\"32\"/>");
            sb.AppendLine("      <Column ss:Width=\"190\"/>");
            for (int i = 0; i < _currentSlots.Count; i++)
                sb.AppendLine("      <Column ss:Width=\"86\"/>");

            string title = "Ведомость посещаемости — группа " + _groupName + " (" +
                           _currentWeekMonday.ToString("dd.MM.yyyy") + " — " + friday.ToString("dd.MM.yyyy") + ")";
            sb.AppendLine("      <Row ss:Height=\"26\">");
            sb.AppendLine("        <Cell ss:StyleID=\"Title\" ss:MergeAcross=\"" + (totalCols - 1) + "\"><Data ss:Type=\"String\">" + XmlEsc(title) + "</Data></Cell>");
            sb.AppendLine("      </Row>");

            sb.AppendLine("      <Row ss:Height=\"24\">");
            sb.AppendLine("        <Cell ss:StyleID=\"Header\"><Data ss:Type=\"String\">№</Data></Cell>");
            sb.AppendLine("        <Cell ss:StyleID=\"Header\"><Data ss:Type=\"String\">Студент</Data></Cell>");
            for (int dayIndex = 0; dayIndex < 5; dayIndex++)
            {
                DateTime dayDate = _currentWeekMonday.AddDays(dayIndex);
                string dayText = DayNames[dayIndex] + " (" + dayDate.ToString("dd.MM") + ")";
                string mergeAttr = _currentDaySpans[dayIndex] > 1
                    ? (" ss:MergeAcross=\"" + (_currentDaySpans[dayIndex] - 1) + "\"")
                    : "";
                sb.AppendLine("        <Cell ss:StyleID=\"Header\"" + mergeAttr + "><Data ss:Type=\"String\">" + XmlEsc(dayText) + "</Data></Cell>");
            }
            sb.AppendLine("      </Row>");

            sb.AppendLine("      <Row ss:Height=\"22\">");
            sb.AppendLine("        <Cell ss:StyleID=\"SubHeader\"><Data ss:Type=\"String\"></Data></Cell>");
            sb.AppendLine("        <Cell ss:StyleID=\"SubHeader\"><Data ss:Type=\"String\">№ пары</Data></Cell>");
            foreach (DayColumnSlot slot in _currentSlots)
            {
                string pairText = slot.Lesson != null ? ("Пара №" + slot.DisplayPairNumber) : "—";
                sb.AppendLine("        <Cell ss:StyleID=\"SubHeader\"><Data ss:Type=\"String\">" + XmlEsc(pairText) + "</Data></Cell>");
            }
            sb.AppendLine("      </Row>");

            for (int sIndex = 0; sIndex < _groupStudents.Count; sIndex++)
            {
                StudentItemDto student = _groupStudents[sIndex];
                sb.AppendLine("      <Row ss:Height=\"22\">");
                sb.AppendLine("        <Cell ss:StyleID=\"CellWhite\"><Data ss:Type=\"Number\">" + (sIndex + 1) + "</Data></Cell>");
                sb.AppendLine("        <Cell ss:StyleID=\"StudentName\"><Data ss:Type=\"String\">" + XmlEsc(student.FullName) + "</Data></Cell>");

                foreach (DayColumnSlot slot in _currentSlots)
                {
                    string statusCode = GetEffectiveStatusCode(student.Id, slot);
                    string styleId = "CellWhite";
                    string cellText = "";

                    if (statusCode == "absent_no_excuse") { styleId = "CellRed"; cellText = "2"; }
                    else if (statusCode == "absent_unexcused")
                    {


                        styleId = "CellYellow"; cellText = "2";
                    }
                    else if (statusCode == "absent_excused") { styleId = "CellGreen"; cellText = "2"; }

                    sb.AppendLine("        <Cell ss:StyleID=\"" + styleId + "\"><Data ss:Type=\"String\">" + cellText + "</Data></Cell>");
                }

                sb.AppendLine("      </Row>");
            }

            sb.AppendLine("      <Row ss:Height=\"26\">");
            sb.AppendLine("        <Cell ss:StyleID=\"Header\"><Data ss:Type=\"String\"></Data></Cell>");
            sb.AppendLine("        <Cell ss:StyleID=\"Header\"><Data ss:Type=\"String\">Дисциплина</Data></Cell>");
            foreach (DayColumnSlot slot in _currentSlots)
            {
                sb.AppendLine("        <Cell ss:StyleID=\"SubHeader\"><Data ss:Type=\"String\">" + XmlEsc(GetDisciplineShortText(slot)) + "</Data></Cell>");
            }
            sb.AppendLine("      </Row>");

            sb.AppendLine("      <Row/>");
            sb.AppendLine("      <Row>");
            sb.AppendLine("        <Cell ss:StyleID=\"CellWhite\"><Data ss:Type=\"String\"></Data></Cell>");
            sb.AppendLine("        <Cell><Data ss:Type=\"String\">Пусто — был на паре</Data></Cell>");
            sb.AppendLine("      </Row>");
            sb.AppendLine("      <Row>");
            sb.AppendLine("        <Cell ss:StyleID=\"CellRed\"><Data ss:Type=\"String\">2</Data></Cell>");
            sb.AppendLine("        <Cell><Data ss:Type=\"String\">Без объяснительной</Data></Cell>");
            sb.AppendLine("      </Row>");
            sb.AppendLine("      <Row>");
            sb.AppendLine("        <Cell ss:StyleID=\"CellYellow\"><Data ss:Type=\"String\">2</Data></Cell>");
            sb.AppendLine("        <Cell><Data ss:Type=\"String\">Объяснительная (неуважительная причина)</Data></Cell>");
            sb.AppendLine("      </Row>");
            sb.AppendLine("      <Row>");
            sb.AppendLine("        <Cell ss:StyleID=\"CellGreen\"><Data ss:Type=\"String\">2</Data></Cell>");
            sb.AppendLine("        <Cell><Data ss:Type=\"String\">Уважительная причина</Data></Cell>");
            sb.AppendLine("      </Row>");

            sb.AppendLine("    </Table>");
            sb.AppendLine("  </Worksheet>");
            sb.AppendLine("</Workbook>");
            return sb.ToString();
        }

        private string BuildCsvExport()
        {
            StringBuilder sb = new StringBuilder();

            List<string> dayRow = new List<string> { "№", "Студент" };
            List<string> pairRow = new List<string> { "", "№ пары" };
            foreach (DayColumnSlot slot in _currentSlots)
            {
                dayRow.Add(DayNames[slot.DayIndex] + " " + slot.Date.ToString("dd.MM"));
                pairRow.Add(slot.Lesson != null ? ("Пара №" + slot.DisplayPairNumber) : "—");
            }
            sb.AppendLine(string.Join(";", dayRow.Select(EscapeCsv)));
            sb.AppendLine(string.Join(";", pairRow.Select(EscapeCsv)));

            for (int sIndex = 0; sIndex < _groupStudents.Count; sIndex++)
            {
                StudentItemDto student = _groupStudents[sIndex];
                List<string> row = new List<string> { (sIndex + 1).ToString(), student.FullName };
                foreach (DayColumnSlot slot in _currentSlots)
                {
                    string statusCode = GetEffectiveStatusCode(student.Id, slot);
                    if (statusCode == "absent_no_excuse") row.Add("2 (без об.)");
                    else if (statusCode == "absent_unexcused") row.Add("2 (неув.)");
                    else if (statusCode == "absent_excused") row.Add("2 (ув.)");
                    else row.Add("");
                }
                sb.AppendLine(string.Join(";", row.Select(EscapeCsv)));
            }

            List<string> discRow = new List<string> { "", "Дисциплина" };
            foreach (DayColumnSlot slot in _currentSlots)
                discRow.Add(GetDisciplineShortText(slot));
            sb.AppendLine(string.Join(";", discRow.Select(EscapeCsv)));

            return sb.ToString();
        }

        private string BuildHtmlExport()
        {
            DateTime friday = _currentWeekMonday.AddDays(4);
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("<!DOCTYPE html><html lang=\"ru\"><head><meta charset=\"UTF-8\"><title>Ведомость</title>");
            sb.AppendLine("<style>body{font-family:Segoe UI,Arial,sans-serif;padding:20px;}table{border-collapse:collapse;}th,td{border:1px solid #cbd5e1;padding:6px 10px;text-align:center;}th{background:#f3f4f6;}td.name{text-align:left;}.red{background:#fecaca;color:#991b1b;font-weight:bold;}.yellow{background:#fef08a;color:#854d0e;font-weight:bold;}.green{background:#bbf7d0;color:#166534;font-weight:bold;}</style>");
            sb.AppendLine("</head><body>");
            sb.AppendLine("<h2>Ведомость посещаемости — группа " + XmlEsc(_groupName) + " (" +
                          _currentWeekMonday.ToString("dd.MM.yyyy") + " — " + friday.ToString("dd.MM.yyyy") + ")</h2>");
            sb.AppendLine("<table><tr><th rowspan=\"2\">№</th><th>Студент</th>");
            for (int dayIndex = 0; dayIndex < 5; dayIndex++)
            {
                DateTime dayDate = _currentWeekMonday.AddDays(dayIndex);
                sb.Append("<th colspan=\"" + _currentDaySpans[dayIndex] + "\">" + DayNames[dayIndex] + " (" + dayDate.ToString("dd.MM") + ")</th>");
            }
            sb.AppendLine("</tr><tr><th>№ пары</th>");
            foreach (DayColumnSlot slot in _currentSlots)
                sb.Append("<th>" + (slot.Lesson != null ? ("Пара №" + slot.DisplayPairNumber) : "—") + "</th>");
            sb.AppendLine("</tr>");

            for (int sIndex = 0; sIndex < _groupStudents.Count; sIndex++)
            {
                StudentItemDto student = _groupStudents[sIndex];
                sb.Append("<tr><td>" + (sIndex + 1) + "</td><td class=\"name\">" + XmlEsc(student.FullName) + "</td>");
                foreach (DayColumnSlot slot in _currentSlots)
                {
                    string statusCode = GetEffectiveStatusCode(student.Id, slot);
                    if (statusCode == "absent_no_excuse") sb.Append("<td class=\"red\">2</td>");
                    else if (statusCode == "absent_unexcused") sb.Append("<td class=\"yellow\">2</td>");
                    else if (statusCode == "absent_excused") sb.Append("<td class=\"green\">2</td>");
                    else sb.Append("<td></td>");
                }
                sb.AppendLine("</tr>");
            }

            sb.Append("<tr><th></th><th>Дисциплина</th>");
            foreach (DayColumnSlot slot in _currentSlots)
                sb.Append("<th>" + XmlEsc(GetDisciplineShortText(slot)) + "</th>");
            sb.AppendLine("</tr></table></body></html>");
            return sb.ToString();
        }

        private string XmlEsc(string value)
        {
            return SecurityElement.Escape(value ?? "") ?? "";
        }

        private string EscapeCsv(string value)
        {
            if (string.IsNullOrEmpty(value))
                return "";

            if (value.Contains(";") || value.Contains("\"") || value.Contains("\n") || value.Contains("\r"))
                return "\"" + value.Replace("\"", "\"\"") + "\"";

            return value;
        }

        private string SanitizeFileName(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
                return "Группа";

            string result = raw.Trim();
            foreach (char c in Path.GetInvalidFileNameChars())
                result = result.Replace(c, '_');

            return result;
        }

        private void OpenStatusMenu(Border cell, TextBlock textBlock, DayColumnSlot slot, int studentId, string manualKey, string studentName, string dayInfo)
        {
            ContextMenu menu = new ContextMenu();

            menu.Items.Add(CreateMenuItem("Был (пусто)", "", cell, textBlock, slot, studentId, manualKey, studentName, dayInfo));
            menu.Items.Add(new Separator());
            menu.Items.Add(CreateMenuItem("2 — Без объяснительной (красный)", "absent_no_excuse", cell, textBlock, slot, studentId, manualKey, studentName, dayInfo));
            menu.Items.Add(CreateMenuItem("2 — Неуважительная причина (жёлтый)", "absent_unexcused", cell, textBlock, slot, studentId, manualKey, studentName, dayInfo));
            menu.Items.Add(CreateMenuItem("2 — Уважительная причина (зелёный)", "absent_excused", cell, textBlock, slot, studentId, manualKey, studentName, dayInfo));

            menu.PlacementTarget = cell;
            menu.IsOpen = true;
        }

        private MenuItem CreateMenuItem(string header, string statusCode, Border cell, TextBlock textBlock, DayColumnSlot slot, int studentId, string manualKey, string studentName, string dayInfo)
        {
            MenuItem item = new MenuItem { Header = header };
            item.Click += async (s, e) =>
            {
                _manualStatuses[manualKey] = statusCode;
                ApplyStatusStyle(cell, textBlock, statusCode);

                if (slot.Lesson == null || slot.Lesson.ScheduleId <= 0)
                {
                    ActionLogger.Add("Ведомость", "Локально изменено (нет ID пары): " + studentName + " -> " + header);
                    return;
                }

                try
                {
                    int lessonId = slot.Lesson.ScheduleId;

                    if (string.IsNullOrEmpty(statusCode))
                    {
                        await _api.RecoverStudentAsync(lessonId, studentId);
                    }
                    else if (statusCode == "absent_no_excuse")
                    {
                        await _api.UpdateExcuseStatusAsync(lessonId, studentId, null);
                    }
                    else if (statusCode == "absent_unexcused")
                    {
                        await _api.UpdateExcuseStatusAsync(lessonId, studentId, 0);
                    }
                    else if (statusCode == "absent_excused")
                    {
                        await _api.UpdateExcuseStatusAsync(lessonId, studentId, 1);
                    }

                    ActionLogger.Add("Ведомость", studentName + " (" + dayInfo + "): " + header + " [сохранено]");
                }
                catch (Exception ex)
                {
                    ActionLogger.Add("Ошибка", "Не удалось сохранить статус (" + studentName + "): " + ex.Message);
                    MessageBox.Show("Не удалось сохранить статус в БД: " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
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
                if (excuse == "1" || excuse == "approved" || excuse == "valid" || excuse == "excused" ||
                    excuse == "respectful" || excuse == "уважительная" || excuse == "одобрена" || excuse == "принята")
                    return "absent_excused";

                if (excuse == "0" || excuse == "rejected" || excuse == "unexcused" || excuse == "неуважительная")
                    return "absent_unexcused";

                return "absent_no_excuse";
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
            return (SolidColorBrush)(new BrushConverter().ConvertFrom(hex))


;
        }
    }
}