using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using AttendanceDesktop.Context;
using AttendanceDesktop.Models;
using static AttendanceDesktop.Context.ApiContext;

namespace AttendanceDesktop.Pages
{
    public class AttendanceRowView
    {
        public int IdStudent { get; set; }
        public string FullName { get; set; }
        public string Status { get; set; }
        public string Time { get; set; }
        public string RepeatTime { get; set; }
    }

    public class LessonPairOption
    {
        public int LessonId { get; set; }
        public int NumberPair { get; set; }
        public string DateText { get; set; }
        public string PairText { get; set; }
        public string DisciplineName { get; set; }
        public string TeacherName { get; set; }

        public override string ToString()
        {
            return PairText;
        }
    }

    public partial class MainPage : Page
    {
        private const string NoGroupLabel = "Без группы";

        private QrWindow _qrWindow;
        private LogsWindow _logsWindow;
        private bool _isInitializing = true;
        private bool _isUpdatingPairs = false;
        private List<StudentItemDto> _allStudents = new List<StudentItemDto>();
        private List<ScheduleLessonItem> _teacherLessons = new List<ScheduleLessonItem>();
        private readonly ApiContext _api = new ApiContext();
        private readonly ScheduleApiContext _scheduleApi = new ScheduleApiContext();
        private readonly DispatcherTimer _refreshTimer = new DispatcherTimer();

        public MainPage()
        {
            InitializeComponent();
            Loaded += MainPage_Loaded;
            Unloaded += MainPage_Unloaded;

            GroupComboBox.SelectionChanged += GroupComboBox_SelectionChanged;
            PairComboBox.SelectionChanged += PairComboBox_SelectionChanged;

            _refreshTimer.Interval = TimeSpan.FromSeconds(3);
            _refreshTimer.Tick += async (s, e) => await RefreshAttendanceGridAsync();
        }

        private async void MainPage_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                _isInitializing = true;

                CurrentTeacherText.Text = TeacherSession.IsLoggedIn
                    ? ("Преподаватель: " + TeacherSession.DisplayName)
                    : "Преподаватель: не выбран (все группы)";

                ActionLogger.Add("Система", "Загрузка студентов и расписания для: " + TeacherSession.DisplayName);

                _allStudents = await _api.GetStudentsAsync();
                List<ScheduleLessonItem> allLessons = await _scheduleApi.GetScheduleLessonsAsync();

                if (TeacherSession.IsLoggedIn)
                {
                    int teacherId = TeacherSession.CurrentTeacher.Id;
                    _teacherLessons = allLessons
                        .Where(l => l.TeacherId == teacherId)
                        .ToList();
                }
                else
                {
                    _teacherLessons = allLessons;
                }

                PopulateGroups();
                PopulatePairsForSelectedGroup();
                UpdateLessonInfoUi();

                _isInitializing = false;

                ActionLogger.Add("Система", "Доступно записей расписания преподавателя: " + _teacherLessons.Count);
                await RefreshAttendanceGridAsync();
            }
            catch (Exception ex)
            {
                _isInitializing = false;
                ActionLogger.Add("Ошибка", "Не удалось загрузить данные: " + ex.Message);
                MessageBox.Show("Не удалось загрузить данные: " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void MainPage_Unloaded(object sender, RoutedEventArgs e)
        {
            _refreshTimer.Stop();
        }

        private void LogoutButton_Click(object sender, RoutedEventArgs e)
        {
            _refreshTimer.Stop();
            ActionLogger.Add("Выход", "Преподаватель вышел: " + TeacherSession.DisplayName);
            TeacherSession.Clear();

            if (NavigationService != null)
            {
                NavigationService.Navigate(new Login());
            }
        }

        private async void GroupComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!IsLoaded || _isInitializing)
                return;

            PopulatePairsForSelectedGroup();
            UpdateLessonInfoUi();

            string group = GroupComboBox.SelectedItem as string;
            LessonPairOption pair = PairComboBox.SelectedItem as LessonPairOption;
            ActionLogger.Add("Фильтр", "Выбрана группа «" + (group ?? "—") + "», " + (pair != null ? pair.PairText : "пара не выбрана"));

            await RefreshAttendanceGridAsync();
        }

        private async void PairComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!IsLoaded || _isInitializing || _isUpdatingPairs)
                return;

            UpdateLessonInfoUi();

            LessonPairOption pair = PairComboBox.SelectedItem as LessonPairOption;
            if (pair != null)
            {
                ActionLogger.Add("Фильтр", "Выбрана пара: " + pair.PairText);
            }

            await RefreshAttendanceGridAsync();
        }

        private void PopulateGroups()
        {
            List<string> groups = new List<string>();

            if (TeacherSession.IsLoggedIn)
            {
                Dictionary<string, string> normalizedToName = new Dictionary<string, string>();

                foreach (ScheduleLessonItem lesson in _teacherLessons)
                {
                    string norm = ScheduleApiContext.NormalizeGroupName(lesson.GroupName);
                    if (!string.IsNullOrWhiteSpace(norm) && !normalizedToName.ContainsKey(norm))
                    {
                        normalizedToName[norm] = lesson.GroupName.Trim();
                    }
                }

                foreach (StudentItemDto student in _allStudents)
                {
                    string norm = ScheduleApiContext.NormalizeGroupName(student.GroupName);
                    if (!string.IsNullOrWhiteSpace(norm) && normalizedToName.ContainsKey(norm))
                    {
                        normalizedToName[norm] = student.GroupName.Trim();
                    }
                }

                groups = normalizedToName.Values
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .OrderBy(g => g)
                    .ToList();
            }
            else
            {
                groups = _allStudents
                    .Where(s => !string.IsNullOrWhiteSpace(s.GroupName))
                    .Select(s => s.GroupName.Trim())
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .OrderBy(g => g)
                    .ToList();

                if (_allStudents.Any(s => string.IsNullOrWhiteSpace(s.GroupName)))
                {
                    groups.Add(NoGroupLabel);
                }
            }

            GroupComboBox.ItemsSource = groups;
            if (groups.Count > 0)
            {
                GroupComboBox.SelectedIndex = 0;
            }
        }

        private void PopulatePairsForSelectedGroup()
        {
            _isUpdatingPairs = true;
            try
            {
                string group = GroupComboBox.SelectedItem as string;
                string normalizedGroup = ScheduleApiContext.NormalizeGroupName(group);
                List<ScheduleLessonItem> matched = new List<ScheduleLessonItem>();

                if (!string.IsNullOrWhiteSpace(normalizedGroup) && group != NoGroupLabel)
                {
                    matched = _teacherLessons
                        .Where(l => ScheduleApiContext.NormalizeGroupName(l.GroupName) == normalizedGroup)
                        .ToList();
                }

                List<ScheduleLessonItem> realSchedule = matched.Where(l => l.IsFromSchedule).ToList();
                List<ScheduleLessonItem> source = realSchedule.Count > 0 ? realSchedule : matched;

                source = source
                    .GroupBy(l => l.ScheduleId)
                    .Select(g => g.First())
                    .OrderBy(l => l.Date ?? DateTime.MaxValue)
                    .ThenBy(l => l.NumberPair)
                    .ThenBy(l => l.ScheduleId)
                    .ToList();

                List<LessonPairOption> options = new List<LessonPairOption>();

                foreach (ScheduleLessonItem item in source)
                {
                    string shortTitle = !string.IsNullOrWhiteSpace(item.DisciplineCode)
                        ? item.DisciplineCode
                        : item.DisciplineName;

                    string dateShort = item.Date.HasValue ? item.Date.Value.ToString("dd.MM") : "";
                    string dateFull = item.Date.HasValue ? item.Date.Value.ToString("dd.MM.yyyy") : "—";

                    string pairLabel = string.IsNullOrEmpty(dateShort)
                        ? (item.NumberPair + " пара — " + shortTitle + " (#" + item.ScheduleId + ")")
                        : (dateShort + " · " + item.NumberPair + " пара — " + shortTitle + " (#" + item.ScheduleId + ")");

                    options.Add(new LessonPairOption
                    {
                        LessonId = item.ScheduleId,
                        NumberPair = item.NumberPair,
                        DateText = dateFull,
                        PairText = pairLabel,
                        DisciplineName = string.IsNullOrWhiteSpace(item.DisciplineCode)
                            ? item.DisciplineName
                            : (item.DisciplineCode + " " + item.DisciplineName),
                        TeacherName = item.TeacherName
                    });
                }

                PairComboBox.ItemsSource = options;
                if (options.Count > 0)
                {
                    PairComboBox.SelectedIndex = 0;
                }
            }
            finally
            {
                _isUpdatingPairs = false;
            }
        }

        private void UpdateLessonInfoUi()
        {
            LessonPairOption pair = PairComboBox.SelectedItem as LessonPairOption;
            if (pair == null)
            {
                LessonInfoTextBlock.Text = "ID пары: —   |   Дисциплина: нет назначенных пар   |   Преподаватель: " + TeacherSession.DisplayName;
                return;
            }

            LessonInfoTextBlock.Text =
                "ID пары: " + pair.LessonId + " (" + (pair.DateText ?? "—") + ")" +
                "   |   Дисциплина: " + (pair.DisciplineName ?? "—") +
                "   |   Преподаватель: " + (pair.TeacherName ?? "—");
        }

        private List<StudentItemDto> GetStudentsForSelectedGroup()
        {
            string group = GroupComboBox.SelectedItem as string;
            if (string.IsNullOrEmpty(group))
                return new List<StudentItemDto>();

            if (group == NoGroupLabel)
            {
                return _allStudents
                    .Where(s => string.IsNullOrWhiteSpace(s.GroupName))
                    .OrderBy(s => s.FullName)
                    .ToList();
            }

            string normGroup = ScheduleApiContext.NormalizeGroupName(group);
            return _allStudents
                .Where(s => !string.IsNullOrWhiteSpace(s.GroupName) &&
                            ScheduleApiContext.NormalizeGroupName(s.GroupName) == normGroup)
                .OrderBy(s => s.FullName)
                .ToList();
        }

        private int? GetSelectedLessonId()
        {
            LessonPairOption option = PairComboBox.SelectedItem as LessonPairOption;
            if (option == null)
                return null;

            return option.LessonId;
        }

        private async Task RefreshAttendanceGridAsync()
        {
            List<StudentItemDto> groupStudents = GetStudentsForSelectedGroup();
            int? idLesson = GetSelectedLessonId();

            if (groupStudents.Count == 0)
            {
                AttendanceGrid.ItemsSource = null;
                return;
            }

            AttendanceRowView prevSelected = AttendanceGrid.SelectedItem as AttendanceRowView;
            int? selectedStudentId = prevSelected != null ? (int?)prevSelected.IdStudent : null;

            Dictionary<int, AttendanceRecordDto> recordsByStudent = new Dictionary<int, AttendanceRecordDto>();
            if (idLesson.HasValue)
            {
                try
                {
                    List<AttendanceRecordDto> records = await _api.GetLessonAttendanceAsync(idLesson.Value);
                    foreach (AttendanceRecordDto rec in records)
                    {
                        recordsByStudent[rec.IdStudent] = rec;
                    }
                }
                catch (Exception ex)
                {
                    ActionLogger.Add("Ошибка", "Ошибка загрузки посещаемости пары #" + idLesson.Value + ": " + ex.Message);
                }
            }

            List<AttendanceRowView> rows = new List<AttendanceRowView>();
            foreach (StudentItemDto student in groupStudents)
            {
                AttendanceRecordDto rec;
                if (recordsByStudent.TryGetValue(student.Id, out rec))
                {
                    rows.Add(new AttendanceRowView
                    {
                        IdStudent = student.Id,
                        FullName = student.FullName,
                        Status = FormatStatus(rec.Status),
                        Time = rec.CheckInTime.HasValue ? rec.CheckInTime.Value.ToString("HH:mm:ss") : "—",
                        RepeatTime = FormatRepeatTime(rec)
                    });
                }
                else
                {
                    rows.Add(new AttendanceRowView
                    {
                        IdStudent = student.Id,
                        FullName = student.FullName,
                        Status = "Не отмечен",
                        Time = "—",
                        RepeatTime = "—"
                    });
                }
            }

            AttendanceGrid.ItemsSource = rows;

            if (selectedStudentId.HasValue)
            {
                AttendanceGrid.SelectedItem = rows.FirstOrDefault(r => r.IdStudent == selectedStudentId.Value);
            }
        }

        private string FormatRepeatTime(AttendanceRecordDto rec)
        {
            if (rec == null || string.IsNullOrWhiteSpace(rec.Status))
                return "—";

            string normalized = rec.Status.Trim().ToLowerInvariant();
            if (normalized != "present")
                return "—";

            if (rec.IsRecovered && rec.LastUpdated.HasValue)
                return rec.LastUpdated.Value.ToString("HH:mm:ss") + " (восст.)";

            if (rec.CheckInTime.HasValue && rec.LastUpdated.HasValue)
            {
                double diffSeconds = (rec.LastUpdated.Value - rec.CheckInTime.Value).TotalSeconds;
                if (diffSeconds >= 2.0)
                    return rec.LastUpdated.Value.ToString("HH:mm:ss");
            }

            return "—";
        }

        private string FormatStatus(string status)
        {
            if (string.IsNullOrWhiteSpace(status))
                return "Не отмечен";

            switch (status.Trim().ToLowerInvariant())
            {
                case "present": return "Присутствует";
                case "absent": return "Отсутствует";
                case "late": return "Опоздал";
                default: return status;
            }
        }

        private async void CreateQrButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                int? idLesson = GetSelectedLessonId();
                if (!idLesson.HasValue)
                {
                    MessageBox.Show("Выберите пару.", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                string group = GroupComboBox.SelectedItem as string;
                LessonPairOption selectedPair = PairComboBox.SelectedItem as LessonPairOption;
                List<int> studentIds = GetStudentsForSelectedGroup()
                    .Select(s => s.Id)
                    .ToList();

                if (studentIds.Count == 0)
                {
                    MessageBox.Show("В выбранной группе нет студентов.", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                int currentLessonId = idLesson.Value;
                QrGenerateResponse qr = await _api.StartLessonAsync(currentLessonId, studentIds);

                string subjectDetails = selectedPair != null
                    ? (selectedPair.DisciplineName + ", преп. " + selectedPair.TeacherName)
                    : ("пара #" + currentLessonId);

                ActionLogger.Add("QR-код", "Запущена пара #" + currentLessonId + " («" + subjectDetails + "») для группы «" + group + "»");

                if (_qrWindow == null || !_qrWindow.IsLoaded)
                    _qrWindow = new QrWindow();

                List<int> checkedIds = new List<int>();

                _qrWindow.Show();
                _qrWindow.StartLessonFlow(
                    qr.Token,
                    async () =>
                    {
                        QrCheckResponse check = await _api.CreateCheckQrAsync(currentLessonId, null, checkedIds);
                        if (check == null)
                            return null;

                        checkedIds.Add(check.IdTargetStudent);
                        StudentItemDto target = _allStudents.FirstOrDefault(s => s.Id == check.IdTargetStudent);
                        string targetName = target != null ? target.FullName : ("Студент #" + check.IdTargetStudent);

                        return new CheckQrInfo
                        {
                            Token = check.Token,
                            StudentName = targetName
                        };
                    },
                    async (expiredToken) =>
                    {
                        await _api.FinishCheckAsync(expiredToken);
                        await RefreshAttendanceGridAsync();
                    });

                await RefreshAttendanceGridAsync();
                _refreshTimer.Start();
            }
            catch (Exception ex)
            {
                ActionLogger.Add("Ошибка", "Ошибка при создании общего QR: " + ex.Message);
                MessageBox.Show("Ошибка связи с сервером: " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void StudentQrButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                AttendanceRowView selectedRow = AttendanceGrid.SelectedItem as AttendanceRowView;
                if (selectedRow == null)
                {
                    MessageBox.Show("Выберите студента в таблице посещаемости.", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                int? idLesson = GetSelectedLessonId();
                if (!idLesson.HasValue)
                {
                    MessageBox.Show("Выберите пару.", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                QrCheckResponse check = await _api.CreateCheckQrAsync(idLesson.Value, selectedRow.IdStudent);

                if (_qrWindow == null || !_qrWindow.IsLoaded)
                    _qrWindow = new QrWindow(); _qrWindow.Show();
                _qrWindow.StartSingleStudentCheck(check.Token, selectedRow.FullName);

                _refreshTimer.Start();
            }
            catch (Exception ex)
            {
                ActionLogger.Add("Ошибка", "Ошибка при создании ручного QR: " + ex.Message);
                MessageBox.Show("Не удалось создать код для студента: " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void CreateAttendanceTable_Click(object sender, RoutedEventArgs e)
        {
            string group = GroupComboBox.SelectedItem as string;
            if (string.IsNullOrEmpty(group))
            {
                MessageBox.Show("Выберите группу.", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            ActionLogger.Add("Ведомость", "Открыта недельная ведомость для группы «" + group + "»");
            WeeklyAttendanceWindow window = new WeeklyAttendanceWindow(group);
            window.Show();
        }

        private void LogsButton_Click(object sender, RoutedEventArgs e)
        {
            if (_logsWindow == null || !_logsWindow.IsLoaded)
            {
                _logsWindow = new LogsWindow();
            }

            _logsWindow.Show();
            _logsWindow.Activate();
        }
    }
}