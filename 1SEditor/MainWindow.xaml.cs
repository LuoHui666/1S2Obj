using HelixToolkit.Wpf;
using Microsoft.Win32;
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
using System.Windows.Media.Media3D;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace _1SEditor
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            Loaded += (s, e) => LoadObj(); // 窗口加载完成后自动调用 LoadObj
        }
        private void LoadObj()
        {
            try
            {
                var reader = new ObjReader();
                var model = reader.Read(@"C:\Users\Administrator\Desktop\1\1merge.obj");

                // 清空旧模型（保留灯光）
                viewport.Children.Clear();
                viewport.Children.Add(new SunLight());

                // 添加新模型
                viewport.Children.Add(new ModelVisual3D { Content = model });

                // 自动调整视角
                viewport.ZoomExtents();
            }
            catch (System.Exception ex)
            {
                MessageBox.Show($"加载失败:\n{ex.Message}", "错误",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        private void LoadObjButton_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog
            {
                Filter = "OBJ Files (*.obj)|*.obj|All files (*.*)|*.*",
                FileName = @"C:\Users\Administrator\Desktop\1\1merge.obj"
            };

            if (dlg.ShowDialog() == true)
            {
                try
                {
                    var reader = new ObjReader();
                    var model = reader.Read(dlg.FileName);

                    // 清空旧模型（保留灯光）
                    viewport.Children.Clear();
                    viewport.Children.Add(new SunLight());

                    // 添加新模型
                    viewport.Children.Add(new ModelVisual3D { Content = model });

                    // 自动调整视角
                    viewport.ZoomExtents();
                }
                catch (System.Exception ex)
                {
                    MessageBox.Show($"加载失败:\n{ex.Message}", "错误",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }
    }
}
