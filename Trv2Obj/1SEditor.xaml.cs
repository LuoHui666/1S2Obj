using _1S2Obj;
using HelixToolkit.Wpf;
using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Diagnostics;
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
        private string _filepath;
        private Dictionary<PartObj, ModelVisual3D> _partToVisual = new Dictionary<PartObj, ModelVisual3D>();
        private Dictionary<ModelVisual3D, Material> _originalMaterials = new Dictionary<ModelVisual3D, Material>();
        private ModelVisual3D _highlightedVisual = null;
        private BoundingBoxVisual3D _highlightBox = null;

        private Point _lastMousePos;
        private bool _isDragging = false;
        private PartObj _selectedPart = null;

        private ModelVisual3D _sceneRoot = new ModelVisual3D();

        public MainWindow(PartObj obj, string filepath = null)
        {
            InitializeComponent();
            _filepath = filepath;
            Loaded += (s, e) => Load1S(obj);

            this.KeyDown += MainWindow_KeyDown;
            viewport.Children.Add(_sceneRoot);

            viewport.MouseLeftButtonDown += Viewport_MouseLeftButtonDown;
            viewport.MouseMove += Viewport_MouseMove;
            viewport.MouseLeftButtonUp += Viewport_MouseLeftButtonUp;


        }

        private void Load1S(PartObj obj)
        {
            viewport.Children.Clear();
            viewport.Children.Add(new SunLight());
            viewport.Children.Add(_sceneRoot);

            _sceneRoot.Children.Clear();
            _partToVisual.Clear();

            var group = BuildModelRecursive(obj , new TransformStack());
            _sceneRoot.Children.Add(group);

            treeParts.ItemsSource = new List<PartObj> { obj };
            viewport.ZoomExtents();
        }

        private ModelVisual3D BuildModelRecursive(PartObj part, TransformStack parentTransform = null)
        {
            var visual = new ModelVisual3D();
            var currentTransform = TransformStack.Combine(parentTransform, part);

            if (part.Vertices?.Count > 0 && part.Indices?.Count > 0)
            {
                var geom = CreateGeometry(part);
                geom.Transform = CreateTransformFromStack(currentTransform);
                visual.Content = geom;
                _partToVisual[part] = visual;
            }

            if (part.Child != null)
            {
                foreach (var child in part.Child)
                {
                    if (child != null)
                        visual.Children.Add(BuildModelRecursive(child, currentTransform));
                }
            }

            return visual;
        }

        private GeometryModel3D CreateGeometry(PartObj part)
        {
            var mesh = new MeshGeometry3D();
            foreach (var v in part.Vertices)
                mesh.Positions.Add(new Point3D(v[0], v[1], v[2]));

            if (part.Uvs != null)
                foreach (var uv in part.Uvs)
                    mesh.TextureCoordinates.Add(new System.Windows.Point(uv[0], uv[1]));

            if (part.Normals != null)
                foreach (var n in part.Normals)
                    mesh.Normals.Add(new Vector3D(n[0], n[1], n[2]));

            foreach (var face in part.Indices)
            {
                if (face.Length == 3)
                {
                    mesh.TriangleIndices.Add(face[0] - 1);
                    mesh.TriangleIndices.Add(face[1] - 1);
                    mesh.TriangleIndices.Add(face[2] - 1);
                }
                else if (face.Length == 4)
                {
                    mesh.TriangleIndices.Add(face[0] - 1);
                    mesh.TriangleIndices.Add(face[1] - 1);
                    mesh.TriangleIndices.Add(face[2] - 1);
                    mesh.TriangleIndices.Add(face[0] - 1);
                    mesh.TriangleIndices.Add(face[2] - 1);
                    mesh.TriangleIndices.Add(face[3] - 1);
                }
            }

            var brush = LoadTextureFromPart(part);
            Material material = brush != null ? new DiffuseMaterial(brush) : new DiffuseMaterial(new SolidColorBrush(Colors.LightGray));
            return new GeometryModel3D(mesh, material);
        }

        private Transform3D CreateTransformFromStack(TransformStack transform)
        {
            var M = transform.M;
            var T = transform.T;
            var matrix = new Matrix3D(
                M[0, 0], M[1, 0], M[2, 0], 0,
                M[0, 1], M[1, 1], M[2, 1], 0,
                M[0, 2], M[1, 2], M[2, 2], 0,
                T[0], T[1], T[2], 1
            );
            return new MatrixTransform3D(matrix);
        }

        private ImageBrush LoadTextureFromPart(PartObj part)
        {
            if (!part.Properties.TryGetValue("TextureName", out string texName) || string.IsNullOrEmpty(texName))
                return null;

            string objDir = Path.GetDirectoryName(_filepath);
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

        private void treeParts_SelectedItemChanged(object sender, RoutedPropertyChangedEventArgs<object> e)
        {
            if (e.NewValue is PartObj part)
                HighlightPart(part);
        }

        private void HighlightPart(PartObj part)
        {
            ClearHighlight();

            if (!_partToVisual.TryGetValue(part, out var visual)) return;

            if (visual.Content is GeometryModel3D geom)
            {
                _originalMaterials[visual] = geom.Material;
                geom.Material = new DiffuseMaterial(new SolidColorBrush(Colors.Gold));
                geom.BackMaterial = geom.Material;
            }

            _highlightedVisual = visual;

            _highlightBox = new BoundingBoxVisual3D
            {
                BoundingBox = visual.Content.Bounds,
                Diameter = visual.Content.Bounds.SizeX / 20
            };
            viewport.Children.Add(_highlightBox);

            _selectedPart = part;
        }

        private void ClearHighlight()
        {
            if (_highlightedVisual != null && _highlightedVisual.Content is GeometryModel3D geom)
            {
                if (_originalMaterials.TryGetValue(_highlightedVisual, out var orig))
                    geom.Material = geom.BackMaterial = orig;
            }

            if (_highlightBox != null)
            {
                viewport.Children.Remove(_highlightBox);
                _highlightBox = null;
            }

            _highlightedVisual = null;
            _selectedPart = null;
        }

        private void MainWindow_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Z && _highlightedVisual != null)
            {
                viewport.ZoomExtents(_highlightedVisual.Content.Bounds);
            }
        }

        #region 拖曳事件
        private void Viewport_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (_selectedPart == null) return;
            _isDragging = true;
            _lastMousePos = e.GetPosition(viewport);
            viewport.CaptureMouse();
        }

        private void Viewport_MouseMove(object sender, MouseEventArgs e)
        {
            if (_isDragging && _selectedPart != null)
            {
                Point cur = e.GetPosition(viewport);
                Vector delta = cur - _lastMousePos;
                // 简单示例：x 方向移动
                ChangeTransform(_selectedPart, new Vector3D(delta.X / 10, delta.Y / 10, 0), new Vector3D(1, 1, 1), new Vector3D(0, 0, 0));
                _lastMousePos = cur;
            }
        }
        public void ChangeTransform(PartObj part, Vector3D pos, Vector3D scale, Vector3D rot)
        {
            if (!_partToVisual.ContainsKey(part)) return;

            var visual = _partToVisual[part];
            var tGroup = new Transform3DGroup();
            tGroup.Children.Add(new RotateTransform3D(new AxisAngleRotation3D(new Vector3D(1,0,0), rot.X)));
            tGroup.Children.Add(new RotateTransform3D(new AxisAngleRotation3D(new Vector3D(0,1,0), rot.Y)));
            tGroup.Children.Add(new RotateTransform3D(new AxisAngleRotation3D(new Vector3D(0,0,1), rot.Z)));
            tGroup.Children.Add(new ScaleTransform3D(scale));
            tGroup.Children.Add(new TranslateTransform3D(pos));

            visual.Transform = tGroup;
        }

        private void Viewport_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            _isDragging = false;
            viewport.ReleaseMouseCapture();
        }
        #endregion
    }
}
