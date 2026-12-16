using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using AttendanceDesktop.Context;
using AttendanceDesktop.Models;

namespace AttendanceDesktop.Pages
{
    public partial class MainPage : Page
    {
        private QrWindow _qrWindow;
        private List<StudentItemDto> _allStudents = new List<StudentItemDto>();
        private readonly ApiContext _api = new ApiContext();

        public MainPage()
        {
            InitializeComponent();
            Loaded += MainPage_Loaded;
        }

        private async void MainPage_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                _allStudents = await _api.GetStudentsAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось загрузить список студентов: " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private async void CreateQrButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                ComboBoxItem selectedPair = PairComboBox.SelectedItem as ComboBoxItem;
                if (selectedPair == null)
                {
                    MessageBox.Show("Выберите номер пары.", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                int idLesson = int.Parse(selectedPair.Content.ToString());

                if (_allStudents.Count == 0)
                {
                    _allStudents = await _api.GetStudentsAsync();
                }

                string group = GroupTextBox.Text.Trim();
                List<int> studentIds;

                if (string.IsNullOrEmpty(group))
                {
                    studentIds = _allStudents.Select(s => s.Id).ToList();
                }
                else
                {
                    studentIds = _allStudents
                        .Where(s => !string.IsNullOrEmpty(s.GroupName) &&
                                    string.Equals(s.GroupName.Trim(), group, StringComparison.OrdinalIgnoreCase))
                        .Select(s => s.Id)
                        .ToList();
                }

                if (studentIds.Count == 0)
                {
                    string availableGroups = string.Join(", ", _allStudents
                        .Where(s => !string.IsNullOrWhiteSpace(s.GroupName))
                        .Select(s => s.GroupName)
                        .Distinct());

                    MessageBox.Show(
                        "В группе «" + group + "» студенты не найдены.\nДоступные группы: " + availableGroups,
                        "Внимание",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);
                    return;
                }

                QrGenerateResponse qr = await _api.StartLessonAsync(idLesson, studentIds);

                if (_qrWindow == null || !_qrWindow.IsLoaded)
                    _qrWindow = new QrWindow();

                _qrWindow.UpdateQr(qr.Token);
                _qrWindow.Show();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка связи с сервером: " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void CreateAttendanceTable_Click(object sender, RoutedEventArgs e)
        {
            string group = GroupTextBox.Text.Trim();
            WeeklyAttendanceWindow window = new WeeklyAttendanceWindow(group);
            window.Show();
        }
    }
}