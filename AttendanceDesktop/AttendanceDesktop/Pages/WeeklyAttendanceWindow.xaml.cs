using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using Microsoft.Win32;
using AttendanceDesktop.Context;
using AttendanceDesktop.Models;
using System.Windows.Documents;

namespace AttendanceDesktop.Pages
{
    public class LessonSummaryRow
    {
        public int ScheduleId { get; set; }
        public string DateText { get; set; }
        public string DayName { get; set; }
        public int NumberPair { get; set; }
        public string Discipline { get; set; }
        public string Teacher { get; set; }
        public int PresentCount { get; set; }
        public int AbsentCount { get; set; }
        public int NotMarkedCount { get; set; }
    }

    public partial class WeeklyAttendanceWindow : Window
    {
        private const string NoGroupLabel = "Без группы";

        private readonly string _groupName;
        private readonly ApiContext _api = new ApiContext();
        private readonly ScheduleApiContext _scheduleApi = new ScheduleApiContext();

        private List<StudentItemDto> _groupStudents = new List<StudentItemDto>();
        private List<ScheduleLessonItem> _allGroupLessons = new List<ScheduleLessonItem>();
        private Dictionary<int, List<AttendanceRecordDto>>_recordsByLessonId = new Dictionary<int, List<AttendanceRecordDto>>();

        private DataTable _currentMatrixTable;
        private List<string> _currentCsvHeaders = new List<string>();
        private List<string> _currentCsvColumnKeys = new List<string>();

        public WeeklyAttendanceWindow(string groupName)
        {
            InitializeComponent();
            _groupName = groupName ?? "";
            Title = "Ведомость посещаемости — " + _groupName;
            HeaderTitleText.Text = "Ведомость посещаемости группы «" + _groupName + "»";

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

        private void CurrentWeekCheckBox_Changed(object sender, RoutedEventArgs e)
        {
            if (!IsLoaded)
                return;

            BuildTables();
        }

        private async Task LoadDataAsync()
        {
            try
            {
                RefreshButton.IsEnabled = false;
                ExportCsvButton.IsEnabled = false;
                SummaryStatsText.Text = "Загрузка студентов, расписания и посещаемости...";

                Task<List<StudentItemDto>> studentsTask = _api.GetStudentsAsync();
                Task<List<ScheduleLessonItem>> scheduleTask = _scheduleApi.GetScheduleLessonsAsync();

                await Task.WhenAll(studentsTask, scheduleTask);

                List<StudentItemDto> allStudents = studentsTask.Result ?? new List<StudentItemDto>();
                List<ScheduleLessonItem> allLessons = scheduleTask.Result ?? new List<ScheduleLessonItem>();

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

                if (_allGroupLessons.Count == 0)
                {
                    for (int i = 1; i <= 5; i++)
                    {
                        _allGroupLessons.Add(new ScheduleLessonItem
                        {
                            ScheduleId = i,
                            NumberPair = i,
                            GroupName = _groupName,
                            DisciplineName = "Не указана в расписании",
                            DisciplineCode = "",
                            TeacherName = "—",
                            IsFromSchedule = false
                        });
                    }
                }

                _recordsByLessonId = new Dictionary<int, List<AttendanceRecordDto>>();
                List<Task<KeyValuePair<int, List<AttendanceRecordDto>>>> attendanceTasks =
                    new List<Task<KeyValuePair<int, List<AttendanceRecordDto>>>>();

                foreach (ScheduleLessonItem lesson in _allGroupLessons)
                {
                    attendanceTasks.Add(FetchLessonRecordsSafeAsync(lesson.ScheduleId));
                }

                KeyValuePair<int, List<AttendanceRecordDto>>[] fetched = await Task.WhenAll(attendanceTasks);
                foreach (KeyValuePair<int, List<AttendanceRecordDto>> pair in fetched)
                {
                    _recordsByLessonId[pair.Key] = pair.Value;
                }

                BuildTables();
                ActionLogger.Add("Ведомость", "Сформирована ведомость группы «" + _groupName + "» (студентов: " + _groupStudents.Count + ", пар: " + _allGroupLessons.Count + ")");
            }
            catch (Exception ex)
            {
                ActionLogger.Add("Ошибка", "Ошибка загрузки ведомости: " + ex.Message);
                SummaryStatsText.Text = "Ошибка загрузки данных: " + ex.Message;
                MessageBox.Show("Не удалось загрузить ведомость: " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                RefreshButton.IsEnabled = true;
                ExportCsvButton.IsEnabled = true;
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

        private List<ScheduleLessonItem> GetVisibleLessons()
        {
            bool onlyCurrentWeek = CurrentWeekCheckBox.IsChecked == true;
            if (!onlyCurrentWeek)
                return _allGroupLessons;

            DateTime today = DateTime.Today;
            int diffFromMonday = (7 + ((int)today.DayOfWeek - (int)DayOfWeek.Monday)) % 7;
            DateTime weekStart = today.AddDays(-diffFromMonday);
            DateTime weekEnd = weekStart.AddDays(6);

            return _allGroupLessons
                .Where(l => l.Date.HasValue &&
                            l.Date.Value.Date >= weekStart &&
                            l.Date.Value.Date <= weekEnd)
                .ToList();
        }

        private void BuildTables()
        {
            List<ScheduleLessonItem> lessons = GetVisibleLessons();

            DataTable table = new DataTable();
            _currentCsvHeaders = new List<string>();
            _currentCsvColumnKeys = new List<string>();

            MatrixGrid.Columns.Clear();

            table.Columns.Add("StudentName", typeof(string));
            _currentCsvHeaders.Add("Студент");
            _currentCsvColumnKeys.Add("StudentName");

            MatrixGrid.Columns.Add(new DataGridTextColumn
            {
                Header = "Студент",
                Binding = new Binding("StudentName"),
                Width = new DataGridLength(220)
            });

            Style statusStyle = (Style)FindResource("StatusCellTextStyle");
            Style centerStyle = (Style)FindResource("CenterCellTextStyle");
            Style absentStyle = (Style)FindResource("AbsentSummaryTextStyle");

            List<LessonSummaryRow> lessonSummaries = new List<LessonSummaryRow>();

            for (int i = 0; i < lessons.Count; i++)
            {
                ScheduleLessonItem lesson = lessons[i];
                string colKey = "Lesson_" + i;

                table.Columns.Add(colKey, typeof(string));

                string dateShort = lesson.Date.HasValue ? lesson.Date.Value.ToString("dd.MM") : "—";
                string dateFull = lesson.Date.HasValue ? lesson.Date.Value.ToString("dd.MM.yyyy") : "—";
                string dayShort = GetDayShortName(lesson.Date, lesson.DayOfWeek);
                string discShort = !string.IsNullOrWhiteSpace(lesson.DisciplineCode)
                    ? lesson.DisciplineCode
                    : TrimShort(lesson.DisciplineName, 14);
                string discFull = string.IsNullOrWhiteSpace(lesson.DisciplineCode)
                    ? lesson.DisciplineName
                    : (lesson.DisciplineCode + " " + lesson.DisciplineName);

                string headerText = dateShort + (string.IsNullOrEmpty(dayShort) ? "" : (" (" + dayShort + ")")) +
                                    "\n" + lesson.NumberPair + " пара · #" + lesson.ScheduleId +
                                    "\n" + discShort;

                string toolTipText =
                    "ID пары: " + lesson.ScheduleId +
                    "\nДата: " + dateFull + (string.IsNullOrEmpty(dayShort) ? "" : (" (" + dayShort + ")")) +
                    "\nПара №" + lesson.NumberPair +
                    "\nДисциплина: " + discFull +
                    "\nПреподаватель: " + (lesson.TeacherName ?? "—");

                TextBlock headerBlock = new TextBlock
                {
                    Text = headerText,
                    TextAlignment = TextAlignment.Center,
                    TextWrapping = TextWrapping.Wrap,
                    ToolTip = toolTipText
                };

                MatrixGrid.Columns.Add(new DataGridTextColumn
                {
                    Header = headerBlock,
                    Binding = new Binding(colKey),
                    Width = new DataGridLength(110),
                    ElementStyle = statusStyle


                });

                _currentCsvHeaders.Add(dateShort + " " + lesson.NumberPair + " пара (" + discShort + " #" + lesson.ScheduleId + ")");
                _currentCsvColumnKeys.Add(colKey);

                lessonSummaries.Add(new LessonSummaryRow
                {
                    ScheduleId = lesson.ScheduleId,
                    DateText = dateFull,
                    DayName = string.IsNullOrEmpty(dayShort) ? "—" : dayShort,
                    NumberPair = lesson.NumberPair,
                    Discipline = discFull,
                    Teacher = string.IsNullOrWhiteSpace(lesson.TeacherName) ? "—" : lesson.TeacherName
                });
            }

            table.Columns.Add("PresentCount", typeof(int));
            table.Columns.Add("AbsentCount", typeof(int));
            table.Columns.Add("AbsentHours", typeof(int));
            table.Columns.Add("AttendancePercent", typeof(string));

            MatrixGrid.Columns.Add(new DataGridTextColumn
            {
                Header = "Были",
                Binding = new Binding("PresentCount"),
                Width = new DataGridLength(60),
                ElementStyle = centerStyle
            });
            MatrixGrid.Columns.Add(new DataGridTextColumn
            {
                Header = "Пропуски",
                Binding = new Binding("AbsentCount"),
                Width = new DataGridLength(78),
                ElementStyle = absentStyle
            });
            MatrixGrid.Columns.Add(new DataGridTextColumn
            {
                Header = "Часы (Н)",
                Binding = new Binding("AbsentHours"),
                Width = new DataGridLength(74),
                ElementStyle = absentStyle
            });
            MatrixGrid.Columns.Add(new DataGridTextColumn
            {
                Header = "Посещ.",
                Binding = new Binding("AttendancePercent"),
                Width = new DataGridLength(68),
                ElementStyle = centerStyle
            });

            _currentCsvHeaders.Add("Были");
            _currentCsvColumnKeys.Add("PresentCount");
            _currentCsvHeaders.Add("Пропуски (пар)");
            _currentCsvColumnKeys.Add("AbsentCount");
            _currentCsvHeaders.Add("Пропуски (часов)");
            _currentCsvColumnKeys.Add("AbsentHours");
            _currentCsvHeaders.Add("Посещаемость");
            _currentCsvColumnKeys.Add("AttendancePercent");

            List<Dictionary<int, AttendanceRecordDto>> mapsByLessonIndex = new List<Dictionary<int, AttendanceRecordDto>>();
            foreach (ScheduleLessonItem lesson in lessons)
            {
                Dictionary<int, AttendanceRecordDto> map = new Dictionary<int, AttendanceRecordDto>();
                List<AttendanceRecordDto> records;
                if (_recordsByLessonId.TryGetValue(lesson.ScheduleId, out records) && records != null)
                {
                    foreach (AttendanceRecordDto rec in records)
                    {
                        map[rec.IdStudent] = rec;
                    }
                }
                mapsByLessonIndex.Add(map);
            }

            int totalPresent = 0;
            int totalAbsent = 0;

            foreach (StudentItemDto student in _groupStudents)
            {
                DataRow row = table.NewRow();
                row["StudentName"] = student.FullName;

                int studentPresent = 0;
                int studentAbsent = 0;

                for (int i = 0; i < lessons.Count; i++)
                {
                    string colKey = "Lesson_" + i;
                    AttendanceRecordDto rec;
                    if (mapsByLessonIndex[i].TryGetValue(student.Id, out rec) && rec != null)
                    {
                        string mark = StatusToShortMark(rec.Status);
                        row[colKey] = mark; if (mark == "+" || mark == "Оп")
                        {
                            studentPresent++;
                            lessonSummaries[i].PresentCount++;
                        }
                        else if (mark == "Н")
                        {
                            studentAbsent++;
                            lessonSummaries[i].AbsentCount++;
                        }
                        else
                        {
                            lessonSummaries[i].NotMarkedCount++;
                        }
                    }
                    else
                    {
                        row[colKey] = "—";
                        lessonSummaries[i].NotMarkedCount++;
                    }
                }

                int totalMarked = studentPresent + studentAbsent;
                string percentText = totalMarked > 0
                    ? Math.Round((double)studentPresent * 100.0 / totalMarked) + "%"
                    : "—";

                row["PresentCount"] = studentPresent;
                row["AbsentCount"] = studentAbsent;
                row["AbsentHours"] = studentAbsent * 2;
                row["AttendancePercent"] = percentText;

                totalPresent += studentPresent;
                totalAbsent += studentAbsent;

                table.Rows.Add(row);
            }

            _currentMatrixTable = table;
            MatrixGrid.ItemsSource = table.DefaultView;
            LessonsGrid.ItemsSource = lessonSummaries;

            int allMarked = totalPresent + totalAbsent;
            string overallPercent = allMarked > 0
                ? Math.Round((double)totalPresent * 100.0 / allMarked) + "%"
                : "нет отметок";

            SummaryStatsText.Text =
                "Студентов: " + _groupStudents.Count +
                "   |   Пар в ведомости: " + lessons.Count +
                "   |   Всего пропусков: " + totalAbsent + " (" + (totalAbsent * 2) + " ч.)" +
                "   |   Общая посещаемость: " + overallPercent;
        }

        private string StatusToShortMark(string status)
        {
            if (string.IsNullOrWhiteSpace(status))
                return "—";

            switch (status.Trim().ToLowerInvariant())
            {
                case "present":
                    return "+";
                case "absent":
                    return "Н";
                case "late":
                    return "Оп";
                default:
                    return status.Trim();
            }
        }

        private string GetDayShortName(DateTime? date, int apiDayOfWeek)
        {
            if (date.HasValue)
            {
                switch (date.Value.DayOfWeek)
                {
                    case DayOfWeek.Monday: return "Пн";
                    case DayOfWeek.Tuesday: return "Вт";
                    case DayOfWeek.Wednesday: return "Ср";
                    case DayOfWeek.Thursday: return "Чт";
                    case DayOfWeek.Friday: return "Пт";
                    case DayOfWeek.Saturday: return "Сб";
                    case DayOfWeek.Sunday: return "Вс";
                }
            }

            switch (apiDayOfWeek)
            {
                case 1: return "Пн";
                case 2: return "Вт";
                case 3: return "Ср";
                case 4: return "Чт";
                case 5: return "Пт";
                case 6: return "Сб";
                case 7: return "Вс";
                default: return "";
            }
        }

        private string TrimShort(string text, int maxLen)
        {
            if (string.IsNullOrWhiteSpace(text))
                return "—";

            string trimmed = text.Trim();
            if (trimmed.Length <= maxLen)
                return trimmed;

            return trimmed.Substring(0, maxLen - 1) + "…";
        }

        private void ExportCsvButton_Click(object sender, RoutedEventArgs e)
        {
            if (_currentMatrixTable == null || _currentMatrixTable.Rows.Count == 0)
            {
                MessageBox.Show("Нет данных для экспорта.", "Внимание", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            SaveFileDialog dialog = new SaveFileDialog
            {
                Title = "Сохранить ведомость",
                Filter = "CSV (Excel) (*.csv)|*.csv",
                FileName = "Ведомость_" + _groupName + "_" + DateTime.Now.ToString("yyyy-MM-dd") + ".csv"
            };

            if (dialog.ShowDialog() != true)
                return;

            try
            {
                StringBuilder sb = new StringBuilder();
                sb.AppendLine(string.Join(";", _currentCsvHeaders.Select(EscapeCsv)));

                foreach (DataRow row in _currentMatrixTable.Rows)
                {
                    List<string> values = new List<string>();
                    foreach (string key in _currentCsvColumnKeys)
                    {
                        object val = row[key];
                        values.Add(EscapeCsv(val != null ? val.ToString() : ""));
                    }
                    sb.AppendLine(string.Join(";", values));
                }

                File.WriteAllText(dialog.FileName, sb.ToString(), new UTF8Encoding(true));
                ActionLogger.Add("Ведомость", "Экспортирована ведомость группы «" + _groupName + "» в " + Path.GetFileName(dialog.FileName));
                MessageBox.Show("Ведомость сохранена:\n" + dialog.FileName, "Готово", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                ActionLogger.Add("Ошибка", "Ошибка экспорта ведомости: " + ex.Message);
                MessageBox.Show("Не удалось сохранить файл: " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private string EscapeCsv(string value)
        {
            if (string.IsNullOrEmpty(value))
                return "";

            if (value.Contains(";") || value.Contains("\"") || value.Contains("\n") || value.Contains("\r"))
            {
                return "\"" + value.Replace("\"", "\"\"") + "\"";
            }

            return value;
        }
    }
}