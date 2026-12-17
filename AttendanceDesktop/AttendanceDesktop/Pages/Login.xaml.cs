using System;
using System.Windows;
using System.Windows.Controls;
using AttendanceDesktop.Context;

namespace AttendanceDesktop.Pages
{
    public partial class Login : Page
    {
        private readonly ScheduleApiContext _scheduleApi = new ScheduleApiContext();

        public Login()
        {
            InitializeComponent();
            Loaded += (s, e) => LoginTextBox.Focus();
        }

        private async void LoginButton_Click(object sender, RoutedEventArgs e)
        {
            ErrorTextBlock.Visibility = Visibility.Collapsed;

            string login = (LoginTextBox.Text ?? "").Trim();
            string password = PasswordBox.Password ?? "";

            if (string.IsNullOrWhiteSpace(login))
            {
                ShowError("Введите email или фамилию преподавателя.");
                return;
            }

            if (string.IsNullOrWhiteSpace(password))
            {
                ShowError("Введите пароль.");
                return;
            }

            try
            {
                LoginButton.IsEnabled = false;
                LoginButton.Content = "Вход...";

                StudyTeacherDto teacher = await _scheduleApi.LoginTeacherAsync(login, password);
                if (teacher == null)
                {
                    ShowError("Преподаватель не найден или неверный пароль.");
                    return;
                }

                TeacherSession.CurrentTeacher = teacher;
                ActionLogger.Add("Вход", "Авторизован преподаватель: " + TeacherSession.DisplayName + " (ID=" + teacher.Id + ")");

                if (NavigationService != null)
                {
                    NavigationService.Navigate(new MainPage());
                }
            }
            catch (Exception ex)
            {
                ActionLogger.Add("Ошибка", "Ошибка входа: " + ex.Message);
                ShowError("Нет связи с сервером: " + ex.Message);
            }
            finally
            {
                LoginButton.IsEnabled = true;
                LoginButton.Content = "Войти";
            }
        }

        private void ShowError(string message)
        {
            ErrorTextBlock.Text = message;
            ErrorTextBlock.Visibility = Visibility.Visible;
        }
    }
}