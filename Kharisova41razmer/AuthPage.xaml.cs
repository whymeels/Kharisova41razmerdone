using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace Kharisova41razmer
{
    /// <summary>
    /// Логика взаимодействия для AuthPage.xaml
    /// </summary>


    public partial class AuthPage : Page
    {
        // Для капчи
        private string currentCaptcha = "";
        private int failedAttempts = 0;

        // Для времени блокировки
        private DispatcherTimer _timer;
        private int _remainingSeconds = 0;
        private string _originalButtonText = "Войти";

        public AuthPage()
        {
            InitializeComponent();
            _originalButtonText = LogBtn.Content.ToString();
            _timer = new DispatcherTimer();
            _timer.Interval = TimeSpan.FromSeconds(1);
            _timer.Tick += (s, e) =>
            {
                _remainingSeconds--;
                if (_remainingSeconds <= 0)
                {
                    _timer.Stop();
                    LogBtn.IsEnabled = true;
                    LogBtn.Content = _originalButtonText;
                }
                // Убрано обновление текста кнопки с временем
            };
        }
        // Метод генерации капчи
        private string GenerateCaptcha()
        {
            const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
            var random = new Random();
            return new string(Enumerable.Repeat(chars, 4)
                .Select(s => s[random.Next(s.Length)]).ToArray());
        }

        // Метод отображения капчи
        private void ShowCaptcha()
        {
            if (!string.IsNullOrEmpty(currentCaptcha))
            {
                captchaOneWord.Text = currentCaptcha[0].ToString();
                captchaTwoWord.Text = currentCaptcha[1].ToString();
                captchaThreeWord.Text = currentCaptcha[2].ToString();
                captchaFourWord.Text = currentCaptcha[3].ToString();

                CaptchaPanel.Visibility = Visibility.Visible;
                // Кнопка теперь в строке 4 (индекс 4)
                Grid.SetRow(LogBtn, 4);
                Grid.SetColumn(LogBtn, 0);
                Grid.SetColumnSpan(LogBtn, 2);
                CaptchaInput.Focus();
            }
        }

        // Метод блокировки кнопки - без показа времени
        private void BlockLoginButton(int seconds)
        {
            _remainingSeconds = seconds;
            LogBtn.IsEnabled = false;
            _timer.Start();

            // Сбрасываем капчу
            currentCaptcha = "";
            failedAttempts = 0;
            CaptchaPanel.Visibility = Visibility.Collapsed;
            CaptchaInput.Text = "";

            // Возвращаем кнопку на место - строка 4 (индекс 4), колонка 1
            Grid.SetRow(LogBtn, 4);
            Grid.SetColumn(LogBtn, 1);
            Grid.SetColumnSpan(LogBtn, 1);
        }


        private void GuestBtn_Click(object sender, RoutedEventArgs e)
        {
            Manager.MainFrame.Navigate(new ProductPage(null));
            MessageBox.Show("Вы вошли как гость");
        }

        private void LogBtn_Click(object sender, RoutedEventArgs e)
        {
            // Проверка блокировки по таймеру
            if (!LogBtn.IsEnabled)
            {
                return; // Кнопка заблокирована, ничего не делаем
            }

            string login = TBLog.Text;
            string password = TBPassword.Text;

            if (login == "" || password == "")
            {
                MessageBox.Show("Есть пустые поля");
                return;
            }

            // Если капча отображается, проверяем её
            if (CaptchaPanel.Visibility == Visibility.Visible)
            {
                if (string.IsNullOrEmpty(CaptchaInput.Text))
                {
                    MessageBox.Show("Введите капчу!");
                    return;
                }

                if (CaptchaInput.Text.ToUpper() != currentCaptcha)
                {
                    MessageBox.Show("Неверная капча! Кнопка заблокирована на 10 секунд.");
                    BlockLoginButton(10);
                    return;
                }

                // Капча верная, скрываем её
                CaptchaPanel.Visibility = Visibility.Collapsed;
                CaptchaInput.Text = "";
            }

            User user = Kharisova41Entities.GetContext().User.ToList()
                .Find(p => p.UserLogin == login && p.UserPassword == password);

            if (user != null)
            {
                Manager.MainFrame.Navigate(new ProductPage(user));
                TBLog.Text = "";
                TBPassword.Text = "";
                MessageBox.Show("Вы успешно вошли в аккаунт");
                failedAttempts = 0;
                currentCaptcha = "";
            }
            else
            {
                failedAttempts++;

                // После первой ошибки показываем капчу
                if (failedAttempts >= 1 && CaptchaPanel.Visibility != Visibility.Visible)
                {
                    currentCaptcha = GenerateCaptcha();
                    ShowCaptcha();
                    MessageBox.Show("Неверные данные! Введите капчу.");
                    return;
                }

                MessageBox.Show("Введены неверные данные! Проверьте еще раз");

                // Блокировка на 10 секунд только если капча не показана
                if (CaptchaPanel.Visibility != Visibility.Visible)
                {
                    _remainingSeconds = 10;
                    LogBtn.IsEnabled = false;
                    _timer.Start();
                }
            }
        }
    }
}

