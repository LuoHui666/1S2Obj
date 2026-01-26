using Aspose.ThreeD;
using Aspose.ThreeD.Animation;
using Aspose.ThreeD.Entities;
using Aspose.ThreeD.Shading;
using Aspose.ThreeD.Utilities;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace _1S2Fbx
{
    class FbxExporter
    {
        public static string SavePath = @"C:\Users\Administrator\Desktop\1\";
        public static List<string> FileNotFoundList = new List<string>();
        public static void ExportToFbx(_1S2Obj.PartObj rootPartObj, string outputFile, string filepath = @"C:\Users\Administrator\Desktop\kart2\DataRaw\kart_\cotton1\model.1s")
        {
            //testfbx();
            SavePath = Path.GetDirectoryName(outputFile);
            Scene scene = new Scene();
            ExportPartObjToNode(scene, scene.RootNode, rootPartObj, filepath, false);
            scene.Save(outputFile, FileFormat.FBX7700Binary);
            //scene.Save(outputFile, FileFormat.FBX7700ASCII);

            foreach (var texName in FileNotFoundList)
                Console.WriteLine($"[警告] 貼圖 {texName} 不存在");

            Console.WriteLine("FBX export success: " + outputFile);
        }

        static void ExportPartObjToNode(Scene scene, Node parentNode, _1S2Obj.PartObj partObj, string filepath = @"C:\Users\Administrator\Desktop\kart2\DataRaw\kart_\cotton1\model.1s", bool EmbedMaterial = false)
        {
            Node node = parentNode.CreateChildNode(partObj.Name);

            Matrix4 rotationMatrix = new Matrix4
            (
                partObj.ScaleBase[0].X, partObj.ScaleBase[1].X, partObj.ScaleBase[2].X, 0,
                partObj.ScaleBase[0].Y, partObj.ScaleBase[1].Y, partObj.ScaleBase[2].Y, 0,
                partObj.ScaleBase[0].Z, partObj.ScaleBase[1].Z, partObj.ScaleBase[2].Z, 0,
                0, 0, 0, 1
            );

            rotationMatrix.Decompose(out Vector3 translation, out Vector3 scaling, out Quaternion rotation);
            if (!true)
            {
                node.Transform.TransformMatrix = rotationMatrix;//這個方案scale負數會自動變正 已反餽
            }
            else
            {
                Vector3 eulerAnglesInRadians = rotation.EulerAngles();
                double rx_deg = eulerAnglesInRadians.X * 180.0 / Math.PI;
                double ry_deg = eulerAnglesInRadians.Y * 180.0 / Math.PI;
                double rz_deg = eulerAnglesInRadians.Z * 180.0 / Math.PI;
                //node.Transform.SetEulerAngles(rx_deg, ry_deg, rz_deg);//他的歐拉角計算不一定準確 自己寫一個
                void QuaternionToEulerZYX(Quaternion q, out double yaw_deg, out double pitch_deg, out double roll_deg)
                {
                    double w = q.W;
                    double x = q.X;
                    double y = q.Y;
                    double z = q.Z;

                    double sinr_cosp = 2 * (w * x + y * z);
                    double cosr_cosp = 1 - 2 * (x * x + y * y);
                    roll_deg = Math.Atan2(sinr_cosp, cosr_cosp);

                    double sinp = 2 * (w * y - z * x);
                    if (Math.Abs(sinp) >= 1)
                        pitch_deg = Math.Sign(sinp) * Math.PI / 2;
                    else
                        pitch_deg = Math.Asin(sinp);

                    double siny_cosp = 2 * (w * z + x * y);
                    double cosy_cosp = 1 - 2 * (y * y + z * z);
                    yaw_deg = Math.Atan2(siny_cosp, cosy_cosp);

                    yaw_deg *= 180.0 / Math.PI;
                    pitch_deg *= 180.0 / Math.PI;
                    roll_deg *= 180.0 / Math.PI;
                }
                QuaternionToEulerZYX(rotation, out double rz_deg_custom, out double ry_deg_custom, out double rx_deg_custom);
                node.Transform.SetEulerAngles(rx_deg_custom, ry_deg_custom, rz_deg_custom); 
            }

            var finalScaling = new Vector3(
                scaling.X * partObj.Scale[0],
                scaling.Y * partObj.Scale[1],
                scaling.Z * partObj.Scale[2]
            );
            node.Transform.SetScale(finalScaling.X, finalScaling.Y, finalScaling.Z);
            node.Transform.SetTranslation(partObj.Coord[0], partObj.Coord[1], partObj.Coord[2]);

            //設定Property
            string propertyValue = partObj.Properties.Values.FirstOrDefault(
                v =>
                !string.IsNullOrEmpty(v) &&
                v.Contains("property")
            );
            if (propertyValue != null)
            {
                //node.SetProperty("UDP3DSMAX", "$.name=property\r\n$[0].name=road\r\n$[0].surface=DF1.0");
                string udp = ConvertPropertyDslToUdp3dsmax(propertyValue);
                if (!string.IsNullOrEmpty(udp))
                {
                    node.SetProperty("UDP3DSMAX", udp);
                }
            }
            string ConvertPropertyDslToUdp3dsmax(string text)
            {
                if (string.IsNullOrWhiteSpace(text))
                    return null;

                var lines = text
                    .Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);

                var sb = new StringBuilder();

                int currentIndex = -1;
                bool rootWritten = false;

                foreach (var raw in lines)
                {
                    var line = raw.Trim();

                    // ---------- 根节点 ----------
                    if (line.StartsWith("- property"))
                    {
                        sb.AppendLine("$.name=property");
                        rootWritten = true;
                        continue;
                    }

                    // ---------- 子对象 ----------
                    if (line.StartsWith("-"))
                    {
                        currentIndex++;

                        string name = ExtractBetween(line, "-", ":").Trim();
                        sb.AppendLine($"$[{currentIndex}].name={name}");
                        continue;
                    }

                    // ---------- 属性 ----------
                    if (line.StartsWith("[") && currentIndex >= 0)
                    {
                        var (key, value) = ParseBracket(line);
                        if (key != null)
                        {
                            sb.AppendLine($"$[{currentIndex}].{key}={value}");
                        }
                    }
                }

                return sb.ToString().TrimEnd();
            }
            string ExtractBetween(string text, string left, string right)
            {
                int l = text.IndexOf(left);
                int r = text.IndexOf(right, l + left.Length);
                if (l < 0 || r < 0) return null;
                return text.Substring(l + left.Length, r - l - left.Length);
            }

            (string key, string value) ParseBracket(string line)
            {
                int eq = line.IndexOf('=');
                if (eq < 0) return (null, null);

                string key = line.Substring(1, eq - 1).Trim();
                string value = line.Substring(eq + 1).Trim().Trim('"', ']');

                return (key, value);
            }



            //根對象處理
            if (partObj.Name == "ObjByLuoHui")
            {
                node.Transform.SetScale(finalScaling.X * 0.01f, finalScaling.Y * 0.01f, finalScaling.Z * 0.01f); // 整体缩放
                float angleRad = -90.0f * (float)(Math.PI / 180.0); // 转为弧度
                Quaternion rotX = Quaternion.FromAngleAxis(angleRad, Vector3.UnitX);
                node.Transform.Rotation = rotX;
            }

            //動畫
            if (partObj.keyframeDataList.Count > 0)
            {
                var PositionList = partObj.keyframeDataList.Where(item => item.Type.Contains("PRSTontrollerPosition")).ToList();
                // --- 平移动画 ---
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

                var AngleAxisList = partObj.keyframeDataList.Where(item => item.Type.Contains("PRSTontrollerAngleAxis")).ToList();
                // --- 歐拉角旋轉动画 ---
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
                        var type = item.Type.Split('_')[1];
                        switch (type)
                        {
                            case "0":
                                //xSeq.Add(timeInSec, xDegrees, Interpolation.Constant);
                                break;
                            case "1":
                                break;
                            case "4":
                                break;
                            default:
                                break;
                        }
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

                var AngleQuaternion = partObj.keyframeDataList.Where(item => item.Type.Contains("PRSTontrollerAngleQuaternion")).ToList();
                // ---四元數旋轉动画 ---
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

                var ScaleList = partObj.keyframeDataList.Where(item => item.Type.Contains("PRSTontrollerScale")).ToList();
                // --- 縮放动画 ---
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

                if (partObj.Normals != null && partObj.Normals.Count > 0)
                {
                    // --- 檢查法線索引 ---
                    int[] normalsId = null;
                    if (partObj.Normalindice != null && partObj.Normalindice.Count > 0 && partObj.Normalindice.Count == partObj.Indices.Count)
                    {
                        normalsId = partObj.Normalindice.ToArray(); // 直接轉換為數組
                    }
                    else
                    {
                        if (partObj.Vertices != null && partObj.Vertices.Count == partObj.Normals.Count)
                        {
                            VertexElementNormal elementNormal = (VertexElementNormal)mesh.CreateElement(VertexElementType.Normal, MappingMode.ControlPoint, ReferenceMode.Direct);
                            var normals = new FVector4[partObj.Normals.Count];
                            for (int i = 0; i < partObj.Normals.Count; i++)
                            {
                                var n = partObj.Normals[i];
                                normals[i] = new FVector4(n[0], n[1], n[2], 0f); // W 分量通常為 0 表示向量
                            }
                            elementNormal.Data.AddRange(normals);
                        }
                        else
                        {
                            // 如果頂點數量不等於法線數量，則假設法線與頂點索引順序一一對應 (PolygonVertex 映射)
                            Console.WriteLine($"{partObj.Name}: Normals count does not match Vertices count. Assuming 1:1 Normal/Vertex mapping based on vertex index order (PolygonVertex mapping).");
                            // UV 索引列表 = 頂點索引列表 (展平) - 使用之前計算的 fixedFacesForUVs
                            normalsId = fixedFacesForUVs.SelectMany(face => face).ToArray(); // 使用修正後的索引
                        }
                    }

                    // 如果需要 PolygonVertex 映射 (normalsId 被賦值)
                    if (normalsId != null && normalsId.Length > 0)
                    {
                        // --- 驗證法線索引是否有效 ---
                        bool normalIndicesValid = true;
                        int maxNormalIndex = partObj.Normals.Count - 1; // 最大有效索引
                        foreach (int idx in normalsId)
                        {
                            if (idx < 0 || idx > maxNormalIndex) // 檢查是否在法線數組範圍內
                            {
                                normalIndicesValid = false;
                                Console.WriteLine($"Warning: Invalid Normal index {idx} found (max valid index is {maxNormalIndex}), skipping Normal element for {partObj.Name}.");
                                break; // 跳出循環，標記為無效
                            }
                        }

                        if (normalIndicesValid)
                        {
                            // --- 再次確認長度 (對於 PolygonVertex) ---
                            int polygonVertexCount = mesh.Polygons.Count;
                            if (normalsId.Length != polygonVertexCount)
                            {
                                Console.WriteLine($"ERROR: Normal indices count ({normalsId.Length}) does not match Polygon vertex count ({polygonVertexCount}) for {partObj.Name}. Skipping Normal element.");
                                // 跳過當前這個 mesh 的法線設置，繼續下一個
                            }
                            else
                            {
                                VertexElementNormal elementNormal = (VertexElementNormal)mesh.CreateElement(VertexElementType.Normal, MappingMode.PolygonVertex, ReferenceMode.IndexToDirect);
                                var normals = new FVector4[partObj.Normals.Count];
                                for (int i = 0; i < partObj.Normals.Count; i++)
                                {
                                    var n = partObj.Normals[i];
                                    normals[i] = new FVector4(n[0], n[1], n[2], 0f);
                                }

                                elementNormal.Data.AddRange(normals);
                                elementNormal.Indices.AddRange(normalsId);
                            }
                        }
                    }
                }

                node.Entity = mesh;
            }
            // ---- 材质 ----
            if (partObj.Properties != null && partObj.Properties.TryGetValue("TextureName", out var texName))
            {
                string objDir = Path.GetDirectoryName(filepath); //先從根目錄尋找貼圖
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
                    PhongMaterial mat = new PhongMaterial(matName);
                    var diffuse = new Texture { FileName = foundPath };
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
                if (Path.GetFileNameWithoutExtension(filepath) == "model")
                {
                    PhongMaterial mat = new PhongMaterial($"{partObj.Name}_mat");
                    if (partObj.Name == "face")
                        mat.SetTexture("DiffuseColor", new Texture { FileName = $"{Path.GetDirectoryName(filepath)}\\f00_1.png" });
                    else
                        mat.SetTexture("DiffuseColor", new Texture { FileName = $"{Path.GetDirectoryName(filepath)}\\1.png" });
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
                ExportPartObjToNode(scene, node, child, filepath, EmbedMaterial);
            }
        }
        private static void testfbx()
        {
            Scene scene = new Scene();
            Node cube1 = scene.RootNode.CreateChildNode("cube1", new Box());
            Property Rotation = cube1.Transform.FindProperty("EulerAngles");
            BindPoint bindPoint = new BindPoint(scene, Rotation);
            bindPoint.BindKeyframeSequence("X", new KeyframeSequence()
            {
                { 0, 0.0f, Interpolation.Linear }, // 使用 Linear 替换 BSpline
                { 0.333, 360.0f, Interpolation.Linear }
            });
            scene.Save(@"C:\Users\Administrator\Desktop\1\testfbx.fbx", FileFormat.FBX7700ASCII);
            Console.ReadLine();
        }
    }
    public class QuaternionToEulerConverter
    {
        // 手动实现 CopySign 逻辑
        private static double CopySign(double value, double sign)
        {
            double magnitude = Math.Abs(value);
            double signMultiplier = Math.Sign(sign);
            return magnitude * signMultiplier;
        }

        public static (float roll, float pitch, float yaw) ConvertFromFloat_ZYX(float qw, float qx, float qy, float qz)
        {
            double qw_d = qw, qx_d = qx, qy_d = qy, qz_d = qz;

            // 确保四元数是单位四元数（可选，但推荐）
            // double norm = Math.Sqrt(qw_d * qw_d + qx_d * qx_d + qy_d * qy_d + qz_d * qz_d);
            // if (Math.Abs(norm - 1.0) > 1e-6) { /* 归一化逻辑 */ }

            double sinr_cosp = 2 * (qw_d * qx_d + qy_d * qz_d);
            double cosr_cosp = 1 - 2 * (qx_d * qx_d + qy_d * qy_d);
            double roll = Math.Atan2(sinr_cosp, cosr_cosp);

            double sinp = 2 * (qw_d * qy_d - qz_d * qx_d);
            double pitch;
            if (Math.Abs(sinp) >= 1)
            {
                // 处理俯仰角为 ±90 度的奇点情况
                // 使用手动实现的 CopySign
                pitch = CopySign(Math.PI / 2, sinp);
            }
            else
            {
                pitch = Math.Asin(sinp);
            }

            double siny_cosp = 2 * (qw_d * qz_d + qx_d * qy_d);
            double cosy_cosp = 1 - 2 * (qy_d * qy_d + qz_d * qz_d);
            double yaw = Math.Atan2(siny_cosp, cosy_cosp);
            return ((float)roll, (float)pitch, (float)yaw);
        }
        public static (float yaw, float pitch, float roll) ConvertFromFloat_YXZ2(float qw, float qx, float qy, float qz)
        {
            double qw_d = qw, qx_d = qx, qy_d = qy, qz_d = qz;

            // 计算中间值
            double m11 = qw_d * qw_d + qx_d * qx_d - qy_d * qy_d - qz_d * qz_d;
            double m21 = 2 * (qw_d * qy_d + qx_d * qz_d);
            double m31 = 2 * (qx_d * qy_d - qw_d * qz_d);
            double m32 = 2 * (qw_d * qx_d + qy_d * qz_d);
            double m33 = qw_d * qw_d - qx_d * qx_d - qy_d * qy_d + qz_d * qz_d;

            // YXZ 顺序公式
            double yaw = Math.Atan2(-m21, m11); // Yaw (heading) around Y axis
            double pitch;
            double abs_sin_pitch = Math.Abs(m31);
            if (abs_sin_pitch >= 1.0)
            {
                // 处理俯仰角为 ±90 度的奇点情况 (Gimbal Lock)
                pitch = CopySign(Math.PI / 2, m31); // 使用手动实现的 CopySign
            }
            else
            {
                pitch = Math.Asin(m31); // Pitch (attitude) around X axis
            }
            double roll = Math.Atan2(-m32, m33); // Roll (bank) around Z axis

            // 转换为 float 返回 (注意这里的顺序是 yaw, pitch, roll 对应 YXZ)
            return ((float)yaw, (float)pitch, (float)roll);
        }

        /// <summary>
        /// Quaternion (x,y,z,w) → Euler YXZ（度）
        /// Y = Yaw
        /// X = Pitch
        /// Z = Roll
        /// </summary>
        public static (float yaw, float pitch, float roll) ConvertFromFloat_YXZ(float x, float y, float z, float w, float time, string name)
        {
            // ---- Yaw (Y) ----
            double siny = 2.0 * (w * y + x * z);
            double cosy = 1.0 - 2.0 * (y * y + z * z);
            double yaw = Math.Atan2(siny, cosy);

            // ---- Pitch (X) ----
            double sinp = 2.0 * (w * x - y * z);
            sinp = Math.Max(-1.0, Math.Min(1.0, sinp)); // clamp
            double pitch = Math.Abs(sinp) >= 1.0
            ? (sinp >= 0 ? Math.PI / 2.0 : -Math.PI / 2.0)
            : Math.Asin(sinp);

            // ---- Roll (Z) ----
            double sinr = 2.0 * (w * z + x * y);
            double cosr = 1.0 - 2.0 * (x * x + z * z);
            double roll = Math.Atan2(sinr, cosr);

            const double Rad2Deg = 180.0 / Math.PI;

            float yawDeg = (float)(yaw * Rad2Deg);
            float pitchDeg = (float)(pitch * Rad2Deg);
            float rollDeg = (float)(roll * Rad2Deg);

            Console.WriteLine($"Quaternion -> Euler(YXZ): {name} Time={time:F3} Yaw(Y)={yawDeg:F6}, Pitch(X)={pitchDeg:F6}, Roll(Z)={rollDeg:F6}");

            return (yawDeg, pitchDeg, rollDeg);
        }
        public static (float roll, float pitch, float yaw) ConvertFromFloat_XYZ(float qw, float qx, float qy, float qz)
        {
            double qw_d = qw, qx_d = qx, qy_d = qy, qz_d = qz;

            // 计算中间值
            // 这些中间值是通过展开旋转矩阵 R = Rz*Ry*Rx (XYZ intrinsic) 或 Rx*Ry*Rz (XYZ extrinsic) 得到的
            // 但通常直接使用标准导出的公式
            double m11 = qw_d * qw_d + qx_d * qx_d - qy_d * qy_d - qz_d * qz_d;
            double m21 = 2 * (qw_d * qy_d + qx_d * qz_d);
            double m31 = 2 * (qx_d * qy_d - qw_d * qz_d);
            double m32 = 2 * (qw_d * qx_d + qy_d * qz_d);
            double m33 = qw_d * qw_d - qx_d * qx_d - qy_d * qy_d + qz_d * qz_d;

            // XYZ 顺序公式
            double roll = Math.Atan2(2 * (qw_d * qx_d - qy_d * qz_d), m11); // Roll around X axis
            double pitch;
            double abs_sin_pitch = Math.Abs(m21);
            if (abs_sin_pitch >= 1.0)
            {
                // 处理俯仰角为 ±90 度的奇点情况 (Gimbal Lock)
                pitch = CopySign(Math.PI / 2, m21); // 使用手动实现的 CopySign
            }
            else
            {
                pitch = Math.Asin(m21); // Pitch around Y axis
            }
            double yaw = Math.Atan2(2 * (qw_d * qz_d - qx_d * qy_d), m33); // Yaw around Z axis

            // 转换为 float 返回 (注意这里的顺序是 roll, pitch, yaw 对应 XYZ)
            return ((float)roll, (float)pitch, (float)yaw);
        }
    }

    struct EulerState
    {
        public float X; // Pitch
        public float Y; // Yaw
        public float Z; // Roll

        public EulerState(float x, float y, float z)
        {
            X = x; Y = y; Z = z;
        }
        static float UnwrapAngle(float prev, float cur)
        {
            float delta = cur - prev;
            if (delta > 180f) cur -= 360f;
            if (delta < -180f) cur += 360f;
            return cur;
        }

        static EulerState UnwrapEuler(EulerState prev, EulerState cur)
        {
            return new EulerState(
                UnwrapAngle(prev.X, cur.X),
                UnwrapAngle(prev.Y, cur.Y),
                UnwrapAngle(prev.Z, cur.Z)
            );
        }
        static float SmoothAngle(float prev, float cur, float alpha)
        {
            float delta = cur - prev;
            if (delta > 180f) delta -= 360f;
            if (delta < -180f) delta += 360f;
            return prev + delta * alpha;
        }

        static EulerState SmoothEuler(EulerState prev, EulerState cur, float alpha)
        {
            return new EulerState(
                SmoothAngle(prev.X, cur.X, alpha),
                SmoothAngle(prev.Y, cur.Y, alpha),
                SmoothAngle(prev.Z, cur.Z, alpha)
            );
        }
        static EulerState FixGimbalYXZ(EulerState e)
        {
            const float limit = 89.0f;

            if (e.X > limit)
            {
                e.X = 180f - e.X;
                e.Y += 180f;
                e.Z += 180f;
            }
            else if (e.X < -limit)
            {
                e.X = -180f - e.X;
                e.Y += 180f;
                e.Z += 180f;
            }

            return e;
        }
        public static EulerState StabilizeEulerYXZ(
        EulerState prev,
        EulerState raw,
        float smoothAlpha = 0.25f)
        {
            var e = UnwrapEuler(prev, raw);
            e = FixGimbalYXZ(e);
            e = SmoothEuler(prev, e, smoothAlpha);
            return e;
        }
    }
}
