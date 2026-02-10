using Aspose.ThreeD;
using Aspose.ThreeD.Animation;
using Aspose.ThreeD.Entities;
using Aspose.ThreeD.Shading;
using Aspose.ThreeD.Utilities;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace _1S2Fbx
{
    class FbxExporter
    {
        public static string SavePath = @"C:\Users\Administrator\Desktop\1\";
        public static string _filepath = @"C:\Users\Administrator\Desktop\kart2\DataRaw\kart_\cotton1\model.1s";
        public static List<string> FileNotFoundList = new List<string>();
        public static void ExportToFbx(_1S2Obj.PartObj rootPartObj, string outputFile, string filepath = @"C:\Users\Administrator\Desktop\kart2\DataRaw\kart_\cotton1\model.1s")
        {
            //testfbx();
            _filepath = filepath;
            SavePath = Path.GetDirectoryName(outputFile);
            Scene scene = new Scene();
            ExportPartObjToNode(scene, scene.RootNode, rootPartObj, Matrix4.Identity, false);
            //scene.Save(outputFile, FileFormat.FBX7700Binary);
            scene.Save(outputFile, FileFormat.FBX7700ASCII);

            foreach (var texName in FileNotFoundList)
                Console.WriteLine($"[警告] 貼圖 {texName} 不存在");

            Console.WriteLine("FBX export success: " + outputFile);
        }
        static void ExportPartObjToNode(Scene scene, Node parentNode, _1S2Obj.PartObj partObj, Matrix4 currentAccumulatedMatrix, bool EmbedMaterial = false)
        {
            Node node = parentNode;

            // 从本地矩阵分解出缩放和旋转，用于正交对象
            Matrix4 localMatrix = partObj.GetLocalMatrix();
            localMatrix.Decompose(out _, out Vector3 scaling, out Quaternion rotation);
            Matrix4 worldMatrix = currentAccumulatedMatrix * localMatrix;
            Matrix4 parentWorldMatrix = currentAccumulatedMatrix;
            bool IsNonOrthogonal(_1S2Obj.Vector3[] ScaleBase, double epsilon = 1e-5)
            {
                var x = ScaleBase[0];
                var y = ScaleBase[1];
                var z = ScaleBase[2];

                double lenX = Math.Sqrt(_1S2Obj.Vector3.Dot(x, x));
                double lenY = Math.Sqrt(_1S2Obj.Vector3.Dot(y, y));
                double lenZ = Math.Sqrt(_1S2Obj.Vector3.Dot(z, z));

                return
                    Math.Abs(lenX - 1.0) > epsilon ||
                    Math.Abs(lenY - 1.0) > epsilon ||
                    Math.Abs(lenZ - 1.0) > epsilon;
            }

            //攝像機
            if (partObj.Properties.TryGetValue("ReCamera", out string camera))
            {
                var parts = camera.Split('/');
                if (float.TryParse(parts[4], System.Globalization.NumberStyles.Float,
                        System.Globalization.CultureInfo.InvariantCulture, out float 視野X角度) &&
                    float.TryParse(parts[6], System.Globalization.NumberStyles.Float,
                        System.Globalization.CultureInfo.InvariantCulture, out float 近距剪切) &&
                    float.TryParse(parts[8], System.Globalization.NumberStyles.Float,
                        System.Globalization.CultureInfo.InvariantCulture, out float 遠距剪切))
                {
                    var cam = new Camera(ProjectionType.Perspective);
                    cam.ApertureMode = ApertureMode.HorizAndVert;
                    cam.FieldOfViewX = 視野X角度;
                    cam.NearPlane = Math.Max(近距剪切 / 100, 0.01);
                    cam.FarPlane = Math.Max(遠距剪切 / 100, cam.NearPlane);
                    node = parentNode.CreateChildNode(partObj.Name, cam);

                    Vector3 eulerAnglesInRadians = rotation.EulerAngles();
                    double rx_deg = eulerAnglesInRadians.X * 180.0 / Math.PI;
                    double ry_deg = eulerAnglesInRadians.Y * 180.0 / Math.PI;
                    double rz_deg = eulerAnglesInRadians.Z * 180.0 / Math.PI;
                    node.Transform.SetEulerAngles(rx_deg, ry_deg - 270, rz_deg - 90);
                }
            }
            else
            {
                node = parentNode.CreateChildNode(partObj.Name);
                if (false || IsNonOrthogonal(partObj.ScaleBase))
                {
                    Matrix4 bakeToParent = localMatrix;
                    // 烘焙顶点到世界矩阵
                    for (int i = 0; i < partObj.Vertices.Count; i++)
                    {
                        var v = partObj.Vertices[i];
                        var transformed = bakeToParent * new Vector4(v[0], v[1], v[2], 1.0f);
                        v[0] = (float)transformed.X;
                        v[1] = (float)transformed.Y;
                        v[2] = (float)transformed.Z;
                    }

                    partObj.Coord = new float[3] { 0, 0, 0 };
                    partObj.ScaleBase = new _1S2Obj.Vector3[] { new _1S2Obj.Vector3(1, 0, 0), new _1S2Obj.Vector3(0, 1, 0), new _1S2Obj.Vector3(0, 0, 1) };
                    partObj.Scale = new float[3] { 1, 1, 1 };
                    node.Transform.SetEulerAngles(0, 0, 0);
                    node.Transform.SetTranslation(0, 0, 0);
                    node.Transform.SetScale(1, 1, 1);
                }
                else
                {
                    Vector3 eulerAnglesInRadians = rotation.EulerAngles();
                    double rx_deg = eulerAnglesInRadians.X * 180.0 / Math.PI;
                    double ry_deg = eulerAnglesInRadians.Y * 180.0 / Math.PI;
                    double rz_deg = eulerAnglesInRadians.Z * 180.0 / Math.PI;
                    node.Transform.SetEulerAngles(rx_deg, ry_deg, rz_deg);
                    node.Transform.SetScale(scaling.X, scaling.Y, scaling.Z);
                    node.Transform.SetTranslation(partObj.Coord[0], partObj.Coord[1], partObj.Coord[2]);
                }


                //根對象處理
                if (partObj.Name == "ObjByLuoHui")
                {
                    node.Transform.SetScale(scaling.X * 0.01f, scaling.Y * 0.01f, scaling.Z * 0.01f); // 整体缩放
                    float angleRad = -90.0f * (float)(Math.PI / 180.0); // 转为弧度
                    Quaternion rotX = Quaternion.FromAngleAxis(angleRad, Vector3.UnitX);
                    node.Transform.Rotation = rotX;

                    if (partObj.Properties.TryGetValue("maxscript", out string maxscript))
                        node.SetProperty("UDP3DSMAX", maxscript);
                }
            }

            //設定Property
            string propertyValue = partObj.Properties.Values.FirstOrDefault(v =>!string.IsNullOrEmpty(v) &&v.Contains("property"));
            if (propertyValue != null)
                node.SetProperty("UDP3DSMAX", propertyValue);

            //動畫
            if (partObj.keyframeDataList.Count > 0)
            {
                // --- 平移动画 ---
                var PositionList = partObj.keyframeDataList.Where(item => item.Type.Contains("PRSTontrollerPosition")).ToList();
                if (PositionList.Count >= 2)
                {
                    KeyframeSequence x = new KeyframeSequence();
                    KeyframeSequence y = new KeyframeSequence();
                    KeyframeSequence z = new KeyframeSequence();

                    Property translationProperty = node.Transform.FindProperty("Translation");
                    BindPoint bindPointTranslation = new BindPoint(scene, translationProperty);
                    foreach (var item in PositionList)
                    {
                        float currentTime = item.Time / 1000.0f;
                        var type = item.Type.Split('_')[1];
                        switch (type)
                        {
                            case "0":
                                x.Add(currentTime, item.Value1, Interpolation.Constant);
                                y.Add(currentTime, item.Value2, Interpolation.Constant);
                                z.Add(currentTime, item.Value3, Interpolation.Constant);
                                break;
                            case "1":
                                x.Add(currentTime, item.Value1, Interpolation.Linear);
                                y.Add(currentTime, item.Value2, Interpolation.Linear);
                                z.Add(currentTime, item.Value3, Interpolation.Linear);
                                break;
                            case "3":
                                x.Add(currentTime, item.Value1, Interpolation.BSpline);
                                y.Add(currentTime, item.Value2, Interpolation.BSpline);
                                z.Add(currentTime, item.Value3, Interpolation.BSpline);
                                break;
                            default:
                                Console.WriteLine($"{partObj.Name} type? {type}");
                                break;
                        }
                    }
                    bindPointTranslation.BindKeyframeSequence("X", x);
                    bindPointTranslation.BindKeyframeSequence("Y", y);
                    bindPointTranslation.BindKeyframeSequence("Z", z);
                }

                // --- 歐拉角旋轉动画 ---
                var AngleAxisList = partObj.keyframeDataList.Where(item => item.Type.Contains("PRSTontrollerAngleAxis")).ToList();
                if (AngleAxisList.Count >= 2)
                {
                    KeyframeSequence xSeq = new KeyframeSequence();
                    KeyframeSequence ySeq = new KeyframeSequence();
                    KeyframeSequence zSeq = new KeyframeSequence();
                    Property rotationProperty = node.Transform.FindProperty("EulerAngles");
                    BindPoint bindPointRotation = new BindPoint(scene, rotationProperty);

                    var xDataItems = AngleAxisList.Where(item => item.Type.StartsWith("PRSTontrollerAngleAxisX_")).OrderBy(item => item.Time).ToList();
                    var yDataItems = AngleAxisList.Where(item => item.Type.StartsWith("PRSTontrollerAngleAxisY_")).OrderBy(item => item.Time).ToList();
                    var zDataItems = AngleAxisList.Where(item => item.Type.StartsWith("PRSTontrollerAngleAxisZ_")).OrderBy(item => item.Time).ToList();

                    foreach (var item in xDataItems)
                    {
                        float timeInSec = item.Time / 1000.0f;
                        float xDegrees = (float)(item.Value1 * (180.0 / Math.PI));
                        xSeq.Add(timeInSec, xDegrees, Interpolation.Linear);
                        //Console.WriteLine($"X Axis - Time: {timeInSec}s, Value: {xDegrees:F2}°");
                    }
                    foreach (var item in yDataItems)
                    {
                        float timeInSec = item.Time / 1000.0f;
                        float yDegrees = (float)(item.Value1 * (180.0 / Math.PI));
                        ySeq.Add(timeInSec, yDegrees, Interpolation.Linear);
                        //Console.WriteLine($"Y Axis - Time: {timeInSec}s, Value: {yDegrees:F2}°");
                    }
                    foreach (var item in zDataItems)
                    {
                        float timeInSec = item.Time / 1000.0f;
                        float zDegrees = (float)(item.Value1 * (180.0 / Math.PI));
                        zSeq.Add(timeInSec, zDegrees, Interpolation.Linear);
                        //Console.WriteLine($"Z Axis - Time: {timeInSec}s, Value: {zDegrees:F2}°");
                    }

                    bindPointRotation.BindKeyframeSequence("X", xSeq);
                    bindPointRotation.BindKeyframeSequence("Y", ySeq);
                    bindPointRotation.BindKeyframeSequence("Z", zSeq);
                }

                // ---四元數旋轉动画 ---
                var AngleQuaternion = partObj.keyframeDataList.Where(item => item.Type.Contains("PRSTontrollerAngleQuaternion")).ToList();
                if (AngleQuaternion.Count >= 2)
                {
                    var rxSeq = new KeyframeSequence();
                    var rySeq = new KeyframeSequence();
                    var rzSeq = new KeyframeSequence();

                    var rProp = node.Transform.FindProperty("EulerAngles");
                    var bindR = new BindPoint(scene, rProp);

                    foreach (var item in AngleQuaternion)
                    {
                        float currentTime = item.Time / 1000.0f;
                        //#mo_Dummy021 4.933 0.8320421 -0.008255602 0.00550303 -0.5546238 0 0
                        Quaternion rot = new Quaternion
                        {
                            X = item.Value2,
                            Y = item.Value3,
                            Z = item.Value4,
                            W = item.Value1
                        }.Normalize();

                        Matrix4 m = Matrix4.Rotate(rot);

                        // 3) 分解矩阵
                        if (!m.Decompose(out Vector3 t, out Vector3 s, out Quaternion r))
                            continue;

                        Vector3 euler = r.EulerAngles(); // X=Pitch, Y=Yaw, Z=Roll（弧度）
                        rxSeq.Add(currentTime, (float)euler.X * 180f / (float)Math.PI, Interpolation.Linear);
                        rySeq.Add(currentTime, (float)euler.Y * 180f / (float)Math.PI, Interpolation.Linear);
                        rzSeq.Add(currentTime, (float)euler.Z * 180f / (float)Math.PI, Interpolation.Linear);
                    }
                    bindR.BindKeyframeSequence("X", rxSeq);
                    bindR.BindKeyframeSequence("Y", rySeq);
                    bindR.BindKeyframeSequence("Z", rzSeq);
                }

                // --- 縮放动画 ---
                var ScaleList = partObj.keyframeDataList.Where(item => item.Type.Contains("PRSTontrollerScale")).ToList();
                if (ScaleList.Count >= 2)
                {
                    KeyframeSequence x = new KeyframeSequence();
                    KeyframeSequence y = new KeyframeSequence();
                    KeyframeSequence z = new KeyframeSequence();

                    Property ScaleProperty = node.Transform.FindProperty("Scaling");
                    BindPoint bindPointScaleList = new BindPoint(scene, ScaleProperty);
                    foreach (var item in ScaleList)
                    {
                        float currentTime = item.Time / 1000.0f;
                        var type = item.Type.Split('_')[1];
                        switch (type)
                        {
                            case "0":
                                x.Add(currentTime, item.Value1, Interpolation.Linear);
                                y.Add(currentTime, item.Value2, Interpolation.Linear);
                                z.Add(currentTime, item.Value3, Interpolation.Linear);
                                break;
                            case "1":
                                x.Add(currentTime, item.Value1, Interpolation.Linear);
                                y.Add(currentTime, item.Value2, Interpolation.Linear);
                                z.Add(currentTime, item.Value3, Interpolation.Linear);
                                break;
                            default:
                                Console.WriteLine($"{partObj.Name} type? {type}");
                                break;
                        }
                    }
                    bindPointScaleList.BindKeyframeSequence("X", x);
                    bindPointScaleList.BindKeyframeSequence("Y", y);
                    bindPointScaleList.BindKeyframeSequence("Z", z);
                }

                //uv 動畫
                //var UvList = partObj.keyframeDataList.Where(item => item.Type.Contains("diffuseMap.coords.U_Offset")).ToList();

            }

            if (partObj.Vertices.Count != 0 && partObj.Indices.Count == 0)
            {
                //是樣條線
                Line line = new Line();

                HashSet<string> uniquePoints = new HashSet<string>();
                foreach (var v in partObj.Vertices)
                {
                    string pointKey = $"{v[0]},{v[1]},{v[2]}";
                    if (!uniquePoints.Contains(pointKey))
                    {
                        line.ControlPoints.Add(new Vector4(v[0], v[1], v[2], 1));
                        uniquePoints.Add(pointKey);
                    }
                    else
                    {
                        Console.WriteLine($"Duplicate point found and skipped: [{v[0]}, {v[1]}, {v[2]}]");
                    }
                }
                line.MakeDefaultIndices();
                //for (int i = 0; i < line.ControlPoints.Count; i++)
                //    line.Segments.Add(new int[] { i + 1, i + 2 });
                //for (int i = 0; i < line.ControlPoints.Count - 1; i++)
                //{
                //    line.Segments.Add(new int[] { i, i + 1 });
                //}

                node.Entity = line;
            }
            else if (partObj.Vertices != null && partObj.Vertices.Count > 0)
            {
                Mesh mesh = new Mesh();

                // ---- 顶点 ----
                foreach (var v in partObj.Vertices)
                    mesh.ControlPoints.Add(new Vector4(v[0], v[1], v[2], 1));

                // ---- Faces and Collect Fixed Faces for UVs (if needed) ----
                List<int[]> fixedFacesForUVs = new List<int[]>(); // 用於存儲修正後的面索引
                for (int i = 0; i < partObj.Indices.Count; i++)
                {
                    int[] face = partObj.Indices[i];
                    int[] fixedFace = new int[face.Length];
                    for (int j = 0; j < face.Length; j++)
                    {
                        fixedFace[j] = face[j] - 1; // OBJ 是 1-based，这里必须转成 0-based
                    }
                    mesh.CreatePolygon(fixedFace);
                    fixedFacesForUVs.Add(fixedFace); // 保存修正後的面索引
                }

                if (partObj.Uvs != null)
                {
                    var uvs = new FVector4[partObj.Uvs.Count];
                    for (int i = 0; i < partObj.Uvs.Count; i++)
                    {
                        var uvCoord = partObj.Uvs[i];
                        uvs[i] = new FVector4(uvCoord[0], uvCoord[1], 0f, 1f);
                    }
                    int[] uvsId = null;
                    if (partObj.Uvindices != null && partObj.Uvindices.Count > 0 && partObj.Uvindices.Count == partObj.Indices.Count)
                    {
                        uvsId = partObj.Uvindices.SelectMany(face => face).ToArray();
                    }
                    else
                    {
                        // 備用情況：沒有顯式的 UVindices，但頂點和 UV 一一對應
                        if (partObj.Vertices != null && partObj.Vertices.Count == partObj.Uvs.Count)
                        {
                            uvsId = fixedFacesForUVs.SelectMany(face => face).ToArray(); // 使用修正後的索引
                        }
                        else
                        {
                            uvsId = new int[0]; // 跳過 UV 設置
                        }
                    }

                    // 只有在 uvsId 有效且非空時才創建 UV 元素
                    if (uvsId != null && uvsId.Length > 0)
                    {
                        // 驗證索引是否有效 (可選，但建議)
                        bool indicesValid = true;
                        foreach (int idx in uvsId)
                        {
                            if (idx < 0 || idx >= uvs.Length) // uvs.Length 等於 partObj.Uvs.Count
                            {
                                indicesValid = false;
                                Console.WriteLine($"Warning: Invalid UV index {idx} found (>= {uvs.Length}), skipping UV element.");
                                break;
                            }
                        }

                        if (indicesValid)
                        {
                            VertexElementUV elementUV = mesh.CreateElementUV(TextureMapping.Diffuse, MappingMode.PolygonVertex, ReferenceMode.IndexToDirect);

                            elementUV.Data.AddRange(uvs);
                            elementUV.Indices.AddRange(uvsId);
                        }
                    }
                }

                //if (partObj.Normals != null && partObj.Normals.Count > 0)
                //{
                //    // --- 檢查法線索引 ---
                //    int[] normalsId = null;
                //    if (partObj.Normalindice != null && partObj.Normalindice.Count > 0 && partObj.Normalindice.Count == partObj.Indices.Count)
                //    {
                //        normalsId = partObj.Normalindice.ToArray(); // 直接轉換為數組
                //    }
                //    else
                //    {
                //        if (partObj.Vertices != null && partObj.Vertices.Count == partObj.Normals.Count)
                //        {
                //            VertexElementNormal elementNormal = (VertexElementNormal)mesh.CreateElement(VertexElementType.Normal, MappingMode.ControlPoint, ReferenceMode.Direct);
                //            var normals = new FVector4[partObj.Normals.Count];
                //            for (int i = 0; i < partObj.Normals.Count; i++)
                //            {
                //                var n = partObj.Normals[i];
                //                normals[i] = new FVector4(n[0], n[1], n[2], 0f); // W 分量通常為 0 表示向量
                //            }
                //            elementNormal.Data.AddRange(normals);
                //        }
                //        else
                //        {
                //            // 如果頂點數量不等於法線數量，則假設法線與頂點索引順序一一對應 (PolygonVertex 映射)
                //            Console.WriteLine($"{partObj.Name}: Normals count does not match Vertices count. Assuming 1:1 Normal/Vertex mapping based on vertex index order (PolygonVertex mapping).");
                //            // UV 索引列表 = 頂點索引列表 (展平) - 使用之前計算的 fixedFacesForUVs
                //            normalsId = fixedFacesForUVs.SelectMany(face => face).ToArray(); // 使用修正後的索引
                //        }
                //    }

                //    // 如果需要 PolygonVertex 映射 (normalsId 被賦值)
                //    if (normalsId != null && normalsId.Length > 0)
                //    {
                //        // --- 驗證法線索引是否有效 ---
                //        bool normalIndicesValid = true;
                //        int maxNormalIndex = partObj.Normals.Count - 1; // 最大有效索引
                //        foreach (int idx in normalsId)
                //        {
                //            if (idx < 0 || idx > maxNormalIndex) // 檢查是否在法線數組範圍內
                //            {
                //                normalIndicesValid = false;
                //                Console.WriteLine($"Warning: Invalid Normal index {idx} found (max valid index is {maxNormalIndex}), skipping Normal element for {partObj.Name}.");
                //                break; // 跳出循環，標記為無效
                //            }
                //        }

                //        if (normalIndicesValid)
                //        {
                //            // --- 再次確認長度 (對於 PolygonVertex) ---
                //            int polygonVertexCount = mesh.Polygons.Count;
                //            if (normalsId.Length != polygonVertexCount)
                //            {
                //                Console.WriteLine($"ERROR: Normal indices count ({normalsId.Length}) does not match Polygon vertex count ({polygonVertexCount}) for {partObj.Name}. Skipping Normal element.");
                //                // 跳過當前這個 mesh 的法線設置，繼續下一個
                //            }
                //            else
                //            {
                //                VertexElementNormal elementNormal = (VertexElementNormal)mesh.CreateElement(VertexElementType.Normal, MappingMode.PolygonVertex, ReferenceMode.IndexToDirect);
                //                var normals = new FVector4[partObj.Normals.Count];
                //                for (int i = 0; i < partObj.Normals.Count; i++)
                //                {
                //                    var n = partObj.Normals[i];
                //                    normals[i] = new FVector4(n[0], n[1], n[2], 0f);
                //                }

                //                elementNormal.Data.AddRange(normals);
                //                elementNormal.Indices.AddRange(normalsId);
                //            }
                //        }
                //    }
                //}

                node.Entity = mesh;
            }
            // ---- 材质 ----
            if (partObj.Properties != null && partObj.Properties.TryGetValue("TextureName", out var texName))
            {
                string objDir = Path.GetDirectoryName(_filepath); //先從根目錄尋找貼圖
                string themeName = Path.GetFileName(objDir).Split('_')[0]; //根據目錄獲得主題名字
                string themeDir = Path.Combine(objDir, "..", "..", "theme", themeName, "texture"); //去自己主題尋找貼圖
                string themeCommonDir = Path.Combine(objDir, "..", "..", "theme", "common", "texture"); //最後去theme\common\texture
                string themeDir2 = Path.Combine(objDir, "..", "..", "theme_", themeName, "texture"); //去自己主題尋找貼圖
                string themeCommonDir2 = Path.Combine(objDir, "..", "..", "theme_", "common", "texture"); //最後去theme\common\texture
                string ad = Path.Combine(objDir, "..", "..", "zeta_"); //最終廣告牌貼圖
                string stuff = Path.Combine(objDir, "..", "..", "stuff");//動畫模型的貼圖
                string foundPath = null;

                foreach (var dir in new[] { objDir, themeDir2, themeCommonDir2, themeDir, themeCommonDir, ad, stuff })
                {
                    if (!Directory.Exists(dir)) continue;

                    bool isRecursive = (dir == stuff || dir == ad); // 只有 stuff、ad 遞迴搜尋
                    foreach (var ext in new[] { ".png", ".dds", ".tga" })
                    {
                        if (isRecursive)
                        {
                            try
                            {
                                // 🔁 遞迴搜尋所有子資料夾
                                var matches = Directory.EnumerateFiles(dir, texName + ext, SearchOption.AllDirectories);
                                string match = matches.FirstOrDefault();
                                if (match != null)
                                {
                                    foundPath = match;
                                    break;
                                }
                            }
                            catch (Exception e)
                            {
                                Console.WriteLine($"ERROR(Texture): {e.Message}");
                            }
                        }
                        else
                        {
                            // 🔹 僅搜尋當前資料夾
                            string testPath = Path.Combine(dir, texName + ext);
                            if (File.Exists(testPath))
                            {
                                foundPath = testPath;
                                break;
                            }
                        }
                    }

                    if (foundPath != null) break;
                }

                if (foundPath != null)
                {
                    var matName = "";
                    if (partObj.Properties.TryGetValue("ModelID", out string id))
                        matName = $"{partObj.Name}_{id}_mat";
                    else
                        matName = $"{partObj.Name}_mat";

                    var mat = new LambertMaterial(matName);
                    var diffuse = new Texture { FileName = foundPath };

                    if (partObj.Properties.TryGetValue("TextureMode", out string TextureMode))
                    {
                        var TextureModeID = TextureMode.Split('/');
                        diffuse.WrapModeU = (WrapMode)int.Parse(TextureModeID[0]);
                        diffuse.WrapModeV = (WrapMode)int.Parse(TextureModeID[1]);
                    }

                    if (EmbedMaterial)
                        diffuse.Content = File.ReadAllBytes(foundPath); // 直接嵌入貼圖數據

                    mat.SetTexture("DiffuseColor", diffuse);
                    node.Material = mat;

                }
                else
                {
                    //Console.WriteLine($"[警告] 貼圖 {texName} 不存在");
                    //Console.WriteLine();
                    if (!FileNotFoundList.Contains(texName)) FileNotFoundList.Add($"{partObj.Name}:{texName}");
                }
            }
            else
            {
                //如果沒有TextureName
                if (Path.GetFileNameWithoutExtension(_filepath) == "model")
                {
                    var mat = new LambertMaterial($"{partObj.Name}_mat");
                    if (partObj.Name == "face")
                        mat.SetTexture("DiffuseColor", new Texture { FileName = $"{Path.GetDirectoryName(_filepath)}\\f00_1.png" });
                    else
                        mat.SetTexture("DiffuseColor", new Texture { FileName = $"{Path.GetDirectoryName(_filepath)}\\1.png" });
                    node.Material = mat;
                }
            }

            // =========================
            // 递归子节点
            // =========================
            foreach (var child in partObj.Child)
            {
                if (partObj.Name == "skydome" && child.Name == "")
                    child.Properties = partObj.Properties;

                Matrix4 nextAccumulated = IsNonOrthogonal(partObj.ScaleBase)
                    ? parentWorldMatrix   // 🔥 關鍵：被烘焙節點不再貢獻 Transform
                    : currentAccumulatedMatrix * localMatrix;
                ExportPartObjToNode(scene, node, child, nextAccumulated, EmbedMaterial);
            }
        }
        private static void testfbx()
        {
            Scene scene = new Scene();
            var node = scene.RootNode.CreateChildNode("Test_Matrix_Node");
            Matrix4 M = new Matrix4(
        0.9999996f, -0.0000006f, -0.0000019f, -0.172365f,
       -0.0000004f, 0.8130127f, -0.8577289f, -6.060380f,
        0.0000010f, 0.3952425f, 0.8130124f, -6.940460f,
        0, 0, 0, 1
    );

            // 直接寫入矩陣
            node.Transform.TransformMatrix = M;
            node.Entity = new Box().ToMesh();

            scene.Save(@"C:\Users\Administrator\Desktop\1\testfbx.fbx", FileFormat.FBX7700ASCII);
            Console.ReadLine();
        }
        public Dictionary<string, string> ToExtraMap(_1S2Obj.PropertyNode bml)
        {
            string prefix = "$";
            var map = new Dictionary<string, string>();

            if (!string.IsNullOrEmpty(bml.Name))
                map.Add(prefix + ".name", bml.Name);

            if (!string.IsNullOrEmpty(bml.Value))
                map.Add(prefix + ".value", bml.Value);

            if (bml.Attributes != null)
                foreach (var kvp in bml.Attributes)
                    map.Add(prefix + "." + kvp.Key, kvp.Value);

            if (bml.Children != null && bml.Children.Count > 0)
            {
                for (int i = 0; i < bml.Children.Count; i++)
                {
                    _1S2Obj.PropertyNode childNode = bml.Children[i];
                    var childMap = ToExtraMap(childNode); // 假设这个方法能处理单个 PropertyNode

                    foreach (var entry in childMap)
                    {
                        string newKey = prefix + "[" + i + "]" + entry.Key.Substring(1);
                        map.Add(newKey, entry.Value);
                    }
                }
            }

            return map;
        }

    }
}
