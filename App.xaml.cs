using System.Configuration;
using System.Data;
using System.Windows;
using Курсовой_проект.Data;

namespace Курсовой_проект
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            DbInitializer.Initialize();
        }
    }

}
