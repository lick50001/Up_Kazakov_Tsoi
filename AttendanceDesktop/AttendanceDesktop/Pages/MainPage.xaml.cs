using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using AttendanceDesktop.Context;
using AttendanceDesktop.Models;
using AttendanceDesktop.Pages;
using static AttendanceDesktop.Context.ApiContext;

namespace AttendanceDesktop.Pages
{
    public class AttendanceRowView
    {
        public int IdStudent { get; set; }
        public string FullName { get; set; }
        public string Status { get; set; }
        public string Time { get; set; }
    }

    public partial class MainPage : Page
    {
        private const string NoGroupLabel = "Без группы";

        private QrWindow _qrWindow;
        private List<StudentItemDto> _allStudents = new List<StudentItemDto>();
        private readonly ApiContext _api = new ApiContext();
        private readonly DispatcherTimer _refreshTimer = new DispatcherTimer();

        public MainPage()
        {
            InitializeComponent();
            Loaded += MainPage_Loaded;
            Unloaded += MainPage_Unloaded;

            GroupComboBox.SelectionChanged += FilterChanged;
            PairComboBox.SelectionChanged += FilterChanged;

            _refreshTimer.Interval = TimeSpan.FromSeconds(3);
            _refreshTimer.Tick += async (s, e) => await RefreshAttendanceGridAsync();
        }

        private async void MainPage_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                _allStudents = await _api.GetStudentsAsync();
                PopulateGroups();
                await RefreshAttendanceGridAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось загрузить список студентов: " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void MainPage_Unloaded(object sender, RoutedEventArgs e)
        {
            _refreshTimer.Stop();
        }

        private async void FilterChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!IsLoaded)
                return;

            await RefreshAttendanceGridAsync();
        }

        private void PopulateGroups()
        {
            List<string> groups = _allStudents
                .Where(s => !string.IsNullOrWhiteSpace(s.GroupName))
                .Select(s => s.GroupName.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(g => g)
                .ToList();

            if (_allStudents.Any(s => string.IsNullOrWhiteSpace(s.GroupName)))
            {
                groups.Add(NoGroupLabel);
            }

            GroupComboBox.ItemsSource = groups;
            if (groups.Count > 0)
            {
                GroupComboBox.SelectedIndex = 0;
            }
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

            return _allStudents
                .Where(s => !string.IsNullOrWhiteSpace(s.GroupName) &&
                            string.Equals(s.GroupName.Trim(), group, StringComparison.OrdinalIgnoreCase))
                .OrderBy(s => s.FullName)
                .ToList();
        }

        private int? GetSelectedLessonId()
        {
            ComboBoxItem selectedPair = PairComboBox.SelectedItem as ComboBoxItem;
            if (selectedPair == null)
                return null;

            int idLesson;
            if (int.TryParse(selectedPair.Content.ToString(), out idLesson))
                return idLesson;

            return null;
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
                catch{}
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
                        Time = rec.CheckInTime.HasValue ? rec.CheckInTime.Value.ToString("HH:mm:ss") : "—"
                    });
                }
                else
                {
                    rows.Add(new AttendanceRowView
                    {
                        IdStudent = student.Id,
                        FullName = student.FullName,
                        Status = "Не отмечен",
                        Time = "—"
                    });
                }
            }

            AttendanceGrid.ItemsSource = rows;

            if (selectedStudentId.HasValue)
            {
                AttendanceGrid.SelectedItem = rows.FirstOrDefault(r => r.IdStudent == selectedStudentId.Value);
            }
        }

        private string FormatStatus(string status)
        {
            if (string.IsNullOrWhiteSpace(status))
                return "Не отмечен";

            switch (status.Trim().ToLowerInvariant())
            {
                case "present":
                    return "Присутствует";
                case "absent":
                    return "Отсутствует";
                case "late":
                    return "Опоздал";
                default:
                    return status;
            }
        }

        private async void CreateQrButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                int? idLesson = GetSelectedLessonId();
                if (!idLesson.HasValue)
                {
                    MessageBox.Show("Выберите номер пары.", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (_allStudents.Count == 0)
                {
                    _allStudents = await _api.GetStudentsAsync();
                    PopulateGroups();
                }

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
                        return new CheckQrInfo
                        {
                            Token = check.Token,
                            StudentName = target != null ? target.FullName : ("Студент #" + check.IdTargetStudent)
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
                    MessageBox.Show("Выберите номер пары.", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                QrCheckResponse check = await _api.CreateCheckQrAsync(idLesson.Value, selectedRow.IdStudent);

                if (_qrWindow == null || !_qrWindow.IsLoaded)
                    _qrWindow = new QrWindow();

                _qrWindow.Show();
                _qrWindow.StartSingleStudentCheck(check.Token, selectedRow.FullName);

                _refreshTimer.Start();
            }
            catch (Exception ex)
            {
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

            WeeklyAttendanceWindow window = new WeeklyAttendanceWindow(group);
            window.Show();
        }
    }
}