using Aspose.ThreeD;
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
        public static List<string> FileNotFoundList = new List<string>();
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

            if (!true)
            {
                node.Transform.TransformMatrix = rotationMatrix;
                node.Transform.SetScale(partObj.Scale[0], partObj.Scale[1], partObj.Scale[2]); //這個方案scale負數會自動變正 已反餽
                node.Transform.SetTranslation(partObj.Coord[0], partObj.Coord[1], partObj.Coord[2]);
            }
            else
            {
                rotationMatrix.Decompose(out Vector3 translation, out Vector3 scaling, out Quaternion rotation);
                Vector3 eulerAnglesInRadians = rotation.EulerAngles(); // Returns (pitch, yaw, roll) in radians
                double rx_deg = eulerAnglesInRadians.X * 180.0 / Math.PI; // Convert to degrees if necessary
                double ry_deg = eulerAnglesInRadians.Y * 180.0 / Math.PI;
                double rz_deg = eulerAnglesInRadians.Z * 180.0 / Math.PI;
                //Console.WriteLine(partObj.Name);
                //Console.WriteLine($"{rotation.X} / {rotation.Y} / {rotation.Z}");
                //Console.WriteLine($"{rx_deg} / {ry_deg} / {rz_deg}");
                //if (rx_deg == 180 && rz_deg < -170) //歐拉角計算不一定準確 要處理一下
                //    rx_deg = 0;
                //node.Transform.SetEulerAngles(rx_deg, ry_deg, rz_deg);
                QuaternionToEulerZYX(rotation, out double rz_deg_custom, out double ry_deg_custom, out double rx_deg_custom); // 注意顺序: Yaw -> Z, Pitch -> Y, Roll -> X
                node.Transform.SetEulerAngles(rx_deg_custom, ry_deg_custom, rz_deg_custom); 
                void QuaternionToEulerZYX(Quaternion q, out double yaw_deg, out double pitch_deg, out double roll_deg)
                {
                    double w = q.W;
                    double x = q.X;
                    double y = q.Y;
                    double z = q.Z;

                    // Pre-compute common terms for efficiency
                    double sinr_cosp = 2 * (w * x + y * z);
                    double cosr_cosp = 1 - 2 * (x * x + y * y);
                    roll_deg = Math.Atan2(sinr_cosp, cosr_cosp);

                    double sinp = 2 * (w * y - z * x);
                    // Check for gimbal lock (pitch near ±90 degrees)
                    if (Math.Abs(sinp) >= 1)
                    {
                        // Use 90 degrees if out of range, avoid asin domain error
                        pitch_deg = Math.Sign(sinp) * Math.PI / 2;
                    }
                    else
                    {
                        pitch_deg = Math.Asin(sinp);
                    }

                    double siny_cosp = 2 * (w * z + x * y);
                    double cosy_cosp = 1 - 2 * (y * y + z * z);
                    yaw_deg = Math.Atan2(siny_cosp, cosy_cosp);

                    // Convert from radians to degrees
                    yaw_deg *= 180.0 / Math.PI;
                    pitch_deg *= 180.0 / Math.PI;
                    roll_deg *= 180.0 / Math.PI;
                }

                var finalScaling = new Vector3(
                    scaling.X * partObj.Scale[0],
                    scaling.Y * partObj.Scale[1],
                    scaling.Z * partObj.Scale[2]
                );
                node.Transform.SetScale(finalScaling.X, finalScaling.Y, finalScaling.Z);
                node.Transform.SetTranslation(partObj.Coord[0], partObj.Coord[1], partObj.Coord[2]);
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
                        // --- 驗證結束 ---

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
                    //如果貼圖路徑有韓文
                    //if (Regex.IsMatch(foundPath, @"[\uAC00-\uD7A3]"))
                    //{
                    //    string NewName = BitConverter.ToString(MD5.Create().ComputeHash(Encoding.UTF8.GetBytes(foundPath))).Replace("-", "");
                    //    string FileName = Path.GetFileName(foundPath).Replace(Path.GetFileNameWithoutExtension(foundPath), NewName);
                    //    File.Copy(foundPath, $"{SavePath}/{FileName}", true);
                    //    foundPath = $"{SavePath}/{FileName}";
                    //}

                    var matName = "";
                    if (partObj.Properties.TryGetValue("ModelID", out string id))
                        matName = $"{partObj.Name}_{id}_mat";
                    else
                        matName = $"{partObj.Name}_mat";
                    PhongMaterial mat = new PhongMaterial(matName);
                    var diffuse = new Texture { FileName = foundPath };
                    if (EmbedMaterial)
                    {
                        diffuse.Content = File.ReadAllBytes(foundPath); // 直接嵌入貼圖數據
                    }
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
                    {
                        mat.SetTexture("DiffuseColor", new Texture { FileName = $"{Path.GetDirectoryName(filepath)}\\f00_1.png" });
                    }
                    else
                    {
                        mat.SetTexture("DiffuseColor", new Texture { FileName = $"{Path.GetDirectoryName(filepath)}\\1.png" });
                    }
                    node.Material = mat;
                }
            }

            // =========================
            // 递归子节点
            // =========================
            foreach (var child in partObj.Child)
            {
                if (partObj.Name == "skydome" && child.Name == "")
                {
                    child.Properties = partObj.Properties;
                }
                ExportPartObjToNode(scene, node, child, filepath, EmbedMaterial);
            }
        }
        public static void ExportToFbx(_1S2Obj.PartObj rootPartObj, string outputFile, string filepath = @"C:\Users\Administrator\Desktop\kart2\DataRaw\kart_\cotton1\model.1s")
        {
            SavePath = Path.GetDirectoryName(outputFile);
            Scene scene = new Scene();
            Node scaledRoot = scene.RootNode.CreateChildNode("FbxByLuoHui");
            scaledRoot.Transform.SetScale(0.01f, 0.01f, 0.01f); // 整体缩放
            float angleRad = -90.0f * (float)(Math.PI / 180.0); // 转为弧度
            Quaternion rotX = Quaternion.FromAngleAxis(angleRad, Vector3.UnitX);
            scaledRoot.Transform.Rotation = rotX;
            scaledRoot.SetProperty("UDP3DSMAX", "666666");

            //ExportPartObjToNode(scene, scene.RootNode, rootPartObj);
            ExportPartObjToNode(scene, scaledRoot, rootPartObj, filepath, false);
            //scene.Save(outputFile, FileFormat.FBX7700Binary);
            scene.Save(outputFile, FileFormat.FBX7700ASCII);

            foreach (var texName in FileNotFoundList)
                Console.WriteLine($"[警告] 貼圖 {texName} 不存在");

            Console.WriteLine("FBX export success: " + outputFile);
        }
    }
}
