using _1S2Obj;
using HelixToolkit.Wpf;
using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Media3D;
using Trv2Obj;
using static Trv2Obj.OBJExporter;

namespace _1SEditor
{
    public partial class MainWindow : Window
    {
        private string _filepath; // 用于贴图查找
        private GeometryModel3D _highlightedModel = null;
        private Dictionary<PartObj, GeometryModel3D> _partToModel = new Dictionary<PartObj, GeometryModel3D>();
        public MainWindow(PartObj obj, string filepath = null)
        {
            InitializeComponent();
            //Loaded += (s, e) => LoadObj();
            _filepath = filepath;
            Loaded += (s, e) => Load1S(obj);
        }
        private void Load1S(PartObj obj)
        {
            try
            {
                viewport.Children.Clear();
                viewport.Children.Add(new SunLight());

                // 渲染obj
                var modelGroup = BuildModelRecursive(obj, new TransformStack());
                viewport.Children.Add(new ModelVisual3D { Content = modelGroup });
                // 同步樹狀結構
                treeParts.ItemsSource = new List<PartObj> { obj };

                // 自动调整视角
                viewport.ZoomExtents();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"加载失败:\n{ex.Message}", "错误",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        // ✅ 點擊樹節點事件
        private void treeParts_SelectedItemChanged(object sender, RoutedPropertyChangedEventArgs<object> e)
        {
            if (e.NewValue is PartObj selectedPart)
            {
                HighlightPart(selectedPart);
            }
        }

        // ✅ 高亮功能
        private void HighlightPart(PartObj part)
        {
            // 清除前一次高亮
            if (_highlightedModel != null)
            {
                _highlightedModel.Material = new DiffuseMaterial(new SolidColorBrush(Colors.LightGray));
                _highlightedModel.BackMaterial = _highlightedModel.Material;
            }

            // 找到對應模型
            if (_partToModel.TryGetValue(part, out var model))
            {
                // 高亮
                model.Material = new DiffuseMaterial(new SolidColorBrush(Colors.Yellow));
                model.BackMaterial = model.Material;
                _highlightedModel = model;
            }
        }

        // ✅ 按 Z 鍵聚焦
        private void MainWindow_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Z && _highlightedModel != null)
            {
                var bounds = _highlightedModel.Bounds;
                viewport.ZoomExtents(bounds);
            }
        }
        // 递归构建模型树
        private Model3DGroup BuildModelRecursive(PartObj part, TransformStack parentTransform = null)
        {
            var group = new Model3DGroup();
            if (part == null) return group;

            // 累積變換
            var currentTransform = TransformStack.Combine(parentTransform, part);

            // 構建當前幾何
            if (part.Vertices?.Count > 0 && part.Indices?.Count > 0)
            {
                var geometry = CreateGeometry(part, _filepath);
                if (geometry != null)
                {
                    geometry.Transform = CreateTransformFromStack(currentTransform);
                    group.Children.Add(geometry);
                }
            }

            // 遞歸子節點
            if (part.Child != null)
            {
                foreach (var child in part.Child)
                {
                    if (child != null)
                    {
                        var childGroup = BuildModelRecursive(child, currentTransform);
                        if (childGroup.Children.Count > 0)
                            group.Children.Add(childGroup);
                    }
                }
            }

            return group;
        }
        private Transform3D CreateTransformFromStack(OBJExporter.TransformStack transform)
        {
            var M = transform.M;
            var T = transform.T;

            // 注意 HelixToolkit/WPF 的 Matrix3D 是列主序
            var matrix = new Matrix3D(
                M[0, 0], M[1, 0], M[2, 0], 0,
                M[0, 1], M[1, 1], M[2, 1], 0,
                M[0, 2], M[1, 2], M[2, 2], 0,
                T[0], T[1], T[2], 1
            );

            return new MatrixTransform3D(matrix);
        }
        // 从 PartObj 创建 GeometryModel3D
        private GeometryModel3D CreateGeometry(PartObj part, string filepathBase)
        {
            var mesh = new MeshGeometry3D();

            // 顶点
            foreach (var v in part.Vertices)
            {
                if (v != null && v.Length >= 3)
                {
                    mesh.Positions.Add(new Point3D(v[0], v[1], v[2]));
                }
            }

            // UV
            if (part.Uvs != null)
            {
                foreach (var uv in part.Uvs)
                {
                    if (uv != null && uv.Length >= 2)
                    {
                        mesh.TextureCoordinates.Add(new Point(uv[0], uv[1]));
                    }
                }
            }

            // 法线（暂不变换，后面由 Transform 处理）
            if (part.Normals != null)
            {
                foreach (var n in part.Normals)
                {
                    if (n != null && n.Length >= 3)
                    {
                        mesh.Normals.Add(new Vector3D(n[0], n[1], n[2]));
                    }
                }
            }

            // 面索引
            foreach (var face in part.Indices)
            {
                if (face == null || face.Length < 3) continue;
                int[] indices = face.Select(i => Math.Max(0, i - 1)).ToArray();

                if (indices.Length == 3)
                {
                    mesh.TriangleIndices.Add(indices[0]);
                    mesh.TriangleIndices.Add(indices[1]);
                    mesh.TriangleIndices.Add(indices[2]);
                }
                else if (indices.Length == 4)
                {
                    mesh.TriangleIndices.Add(indices[0]);
                    mesh.TriangleIndices.Add(indices[1]);
                    mesh.TriangleIndices.Add(indices[2]);

                    mesh.TriangleIndices.Add(indices[0]);
                    mesh.TriangleIndices.Add(indices[2]);
                    mesh.TriangleIndices.Add(indices[3]);
                }
            }

            // 材质
            Material material;
            var brush = LoadTextureFromPart(part, filepathBase);
            if (brush != null)
            {
                material = new DiffuseMaterial(brush);
            }
            else
            {
                material = new DiffuseMaterial(new SolidColorBrush(Colors.LightGray))
                {
                    AmbientColor = Colors.Gray
                };
            }

            return new GeometryModel3D(mesh, material);
        }

        // 从 PartObj 创建 Transform3D（局部变换）
        private Transform3D CreateTransform(PartObj part)
        {
            // 构建 3x3 矩阵 M 和平移 T，与 OBJExporter 一致
            float[,] M = new float[3, 3]
            {
        { 1f, 0f, 0f },
        { 0f, 1f, 0f },
        { 0f, 0f, 1f }
            };
            float[] T = new float[3] { 0f, 0f, 0f };

            bool hasScaleBase = part.ScaleBase != null && part.ScaleBase.Length == 3;
            bool hasScale = part.Scale != null && part.Scale.Length == 3;

            if (hasScaleBase)
            {
                M[0, 0] = part.ScaleBase[0].X; M[0, 1] = part.ScaleBase[0].Y; M[0, 2] = part.ScaleBase[0].Z;
                M[1, 0] = part.ScaleBase[1].X; M[1, 1] = part.ScaleBase[1].Y; M[1, 2] = part.ScaleBase[1].Z;
                M[2, 0] = part.ScaleBase[2].X; M[2, 1] = part.ScaleBase[2].Y; M[2, 2] = part.ScaleBase[2].Z;

                if (hasScale)
                {
                    float[,] scaleM = new float[3, 3]
                    {
                { part.Scale[0], 0f, 0f },
                { 0f, part.Scale[1], 0f },
                { 0f, 0f, part.Scale[2] }
                    };
                    M = Multiply(M, scaleM);
                }
            }
            else if (hasScale)
            {
                for (int i = 0; i < 3; i++)
                    M[i, i] = part.Scale[i];
            }


            // 平移
            if (part.Coord != null && part.Coord.Length >= 3)
            {
                T[0] = part.Coord[0];
                T[1] = part.Coord[1];
                T[2] = part.Coord[2];
            }

            // 构建 4x4 矩阵
            var matrix = new Matrix3D(
                M[0, 0], M[1, 0], M[2, 0], 0,
                M[0, 1], M[1, 1], M[2, 1], 0,
                M[0, 2], M[1, 2], M[2, 2], 0,
                T[0], T[1], T[2], 1
            );

            return new MatrixTransform3D(matrix);
        }

        // 添加矩阵乘法（3x3）
        private static float[,] Multiply(float[,] A, float[,] B)
        {
            float[,] C = new float[3, 3];
            for (int r = 0; r < 3; r++)
            {
                for (int c = 0; c < 3; c++)
                {
                    C[r, c] = A[r, 0] * B[0, c] + A[r, 1] * B[1, c] + A[r, 2] * B[2, c];
                }
            }
            return C;
        }

        private ImageBrush LoadTextureFromPart(PartObj part, string filepathBase)
        {
            if (!part.Properties.TryGetValue("TextureName", out string texName) || string.IsNullOrEmpty(texName))
                return null;

            string objDir = Path.GetDirectoryName(filepathBase);
            string themeName = Path.GetFileName(objDir).Split('_')[0];
            string themeDir = Path.Combine(objDir, "..", "..", "theme", themeName, "texture");
            string themeCommonDir = Path.Combine(objDir, "..", "..", "theme", "common", "texture");

            string foundPath = null;
            foreach (var dir in new[] { objDir, themeDir, themeCommonDir })
            {
                foreach (var ext in new[] { ".tga", ".png", ".dds" })
                {
                    string testPath = Path.Combine(dir, texName + ext);
                    if (File.Exists(testPath))
                    {
                        foundPath = testPath;
                        break;
                    }
                }
                if (foundPath != null) break;
            }

            if (foundPath == null)
            {
                // 尝试遍历所有 theme 子目录（简化版，可选）
                string themeRoot = Path.GetFullPath(Path.Combine(objDir, "..", "..", "theme"));
                if (Directory.Exists(themeRoot))
                {
                    foreach (var themeSubDir in Directory.GetDirectories(themeRoot))
                    {
                        string textureDir = Path.Combine(themeSubDir, "texture");
                        foreach (var ext in new[] { ".png", ".dds" })
                        {
                            string testPath = Path.Combine(textureDir, texName + ext);
                            if (File.Exists(testPath))
                            {
                                foundPath = testPath;
                                break;
                            }
                        }
                        if (foundPath != null) break;
                    }
                }
            }

            if (foundPath != null)
            {
                try
                {
                    var uri = new Uri(foundPath);
                    var bitmap = new BitmapImage(uri);
                    return new ImageBrush(bitmap);
                }
                catch
                {
                    // 忽略加载失败，回退到灰色
                }
            }

            return null;
        }
        private void LoadObj()
        {
            try
            {
                viewport.Children.Clear();
                viewport.Children.Add(new SunLight());

                var reader = new ObjReader();
                var model = reader.Read(@"C:\Users\Administrator\Desktop\1\1merge.obj");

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
