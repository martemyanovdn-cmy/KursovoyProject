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
using Курсовой_проект.ViewModels;

namespace Курсовой_проект.Views
{
    /// <summary>
    /// Логика взаимодействия для PacketsView.xaml
    /// </summary>
    public partial class PacketsView : UserControl
    {
        public PacketsView()
        {
            InitializeComponent();
            IsVisibleChanged += OnIsVisibleChanged;
        }

        private void OnIsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            if (e.NewValue is true && DataContext is PacketsViewModel vm)
            {
                vm.RefreshCommand.Execute(null);
            }
        }
    }
}
