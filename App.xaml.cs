// Подключение базовых классов WPF: Application, Window и других.
using System.Windows;

// Подключение класса DbInitializer из папки Data.
using Курсовой_проект.Data;

namespace Курсовой_проект
{
    /// <summary>
    /// Логика взаимодействия для App.xaml.
    /// Этот класс — точка входа в WPF-приложение.
    /// </summary>
    public partial class App : Application
    {
        // Переопределяем метод, который WPF вызывает при старте приложения.
        protected override void OnStartup(StartupEventArgs e)
        {
            // Вызываем базовую реализацию OnStartup.
            base.OnStartup(e);

            // Внутри DbInitializer инициализируется база данных, создаётся traffic.db.
            DbInitializer.Initialize();
        }
    }

}
