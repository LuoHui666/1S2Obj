using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace _1S2Obj
{
    internal class OBJExporter
    {
        public static List<string> FileNotFoundList = new List<string>();
        /// <summary>
        /// 导出整个 PartObj 树，每个最终子对象单独 OBJ
        /// </summary>
        /// <param name="root">根对象</param>
        /// <param name="savePath">保存路径</param>
        /// <param name="type">类型，可自定义</param>
        /// <param name="filepath">1s文件的位置,用來尋找貼圖</param>
        public static void ExportEachChildObj(PartObj root, string savePath, string type = "default", string filepath = @"C:\Users\Administrator\Desktop\kartrider\DataRaw\track_\village_R08\track.1s")
        {
            if (!Directory.Exists(savePath)) Directory.CreateDirectory(savePath);

            var nameCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            ExportChildObjRecursive(root, savePath, type, new TransformStack(), SanitizeName(root.Name), nameCounts, filepath);

            foreach (var texName in FileNotFoundList)
            {
                Console.WriteLine($"[警告] 貼圖 {texName} 不存在");
            }
        }

        private static void ExportChildObjRecursive(PartObj obj, string savePath, string type, TransformStack parentTransform, string hierarchyPath, Dictionary<string, int> nameCounts,string filepath)
        {
            // 累积变换
            TransformStack currentTransform = TransformStack.Combine(parentTransform, obj);

            // 只导出叶子节点（没有子集的对象）
            bool isLeaf = obj.Child == null || obj.Child.Count == 0;
            if (isLeaf && obj.Vertices != null && obj.Vertices.Count > 0)
            {
                string baseName = BuildExportBaseName(type, hierarchyPath);
                // 处理重名：第一次不加后缀，后续同名追加 __2, __3 ...
                string uniqueBase = baseName;
                if (nameCounts.TryGetValue(baseName, out int count))
                {
                    count++;
                    nameCounts[baseName] = count;
                    uniqueBase = $"{baseName}__{count}";
                }
                else
                {
                    nameCounts[baseName] = 1;
                }

                string objFile = Path.Combine(savePath, $"{uniqueBase}.obj");
                string mtlFile = Path.Combine(savePath, $"{uniqueBase}.mtl");

                // 预先计算变换后的顶点用于调试与写出
                int vCount = obj.Vertices.Count;
                var transformed = new float[vCount][];
                for (int i = 0; i < vCount; i++)
                {
                    float[] tv = currentTransform.ApplyToVertex(obj.Vertices[i]);
                    transformed[i] = tv;
                }

                // 如果路径太长，尝试缩短
                if (objFile.Length > 259)
                {
                    string shortName = "short_" + Guid.NewGuid().ToString("N").Substring(0, 8) + ".obj";
                    objFile = Path.Combine(savePath, shortName);
                    mtlFile = objFile.Replace(".obj", ".mtl");
                }
                //導出基礎模型
                using (StreamWriter writer = new StreamWriter(objFile, false, Encoding.UTF8))
                {
                    writer.WriteLine($"# OBJ for {obj.Name} By LuoHui");
                    writer.WriteLine($"g {obj.Name}");

                    string objName = obj.Name;
                    if (Regex.IsMatch(obj.Name, @"[\uAC00-\uD7A3]"))
                    {
                        objName = BitConverter.ToString(MD5.Create().ComputeHash(Encoding.UTF8.GetBytes(obj.Name))).Replace("-", "");
                    }

                    //判斷是模型還是線
                    if (obj.Vertices.Count != 0 && obj.Indices.Count == 0)
                    {
                        //是樣條線
                        // 写顶点（已应用世界变换）
                        for (int i = 0; i < transformed.Length; i++)
                        {
                            float[] tv = transformed[i];
                            writer.WriteLine($"v {tv[0]:R} {tv[1]:R} {tv[2]:R}");
                        }

                        // 写Line
                        writer.Write("l");
                        for (int i = 0; i < transformed.Length; i++)
                        {
                            writer.Write($" {i + 1}");
                        }

                    }
                    else
                    {
                        //是模型
                        if (obj.Name.IndexOf("CheckPoint", StringComparison.OrdinalIgnoreCase) == -1)
                        {
                            writer.WriteLine($"usemtl material_{objName}");
                            writer.WriteLine($"mtllib {Path.GetFileName(mtlFile)}");
                        }
                        // 写顶点
                        for (int i = 0; i < transformed.Length; i++)
                        {
                            float[] tv = transformed[i];
                            //writer.WriteLine($"v {tv[0]:R} {tv[1]:R} {tv[2]:R}");

                            // 卡丁車居然會有丟失頂點數據的情況，這裡做保底處理
                            float x = float.IsNaN(tv[0]) ? 0.0f : tv[0];
                            float y = float.IsNaN(tv[1]) ? 0.0f : tv[1];
                            float z = float.IsNaN(tv[2]) ? 0.0f : tv[2];

                            writer.WriteLine($"v {x:R} {y:R} {z:R}");
                        }

                        // 写UV
                        if (obj.Uvs != null)
                        {
                            foreach (var uv in obj.Uvs)
                                writer.WriteLine($"vt {uv[0]:R} {uv[1]:R}");
                        }

                        // 顶点切线（Tangent）
                        //if (obj.Tangent != null)
                        //{
                        //    foreach (var n in obj.Tangent)
                        //    {
                        //        float[] tn = currentTransform.ApplyToNormal(n);
                        //        writer.WriteLine($"vn {tn[0]:R} {tn[1]:R} {tn[2]:R}");
                        //    }
                        //}

                        // 写面
                        for (int i = 0; i < obj.Indices.Count; i++)
                        {
                            int[] f = obj.Indices[i];
                            int[] uvf = obj.Uvindices != null && obj.Uvindices.Count > i ? obj.Uvindices[i] : null;
                            // ★★★【新增：每个角点必须有独立法线索引】★★★
                            int[] ninf = (obj.NormalIndices != null && obj.NormalIndices.Count > i)
                                         ? obj.NormalIndices[i]
                                         : null;   // <--- 关键修复点

                            writer.Write("f");
                            for (int j = 0; j < f.Length; j++)
                            {
                                // 读取阶段已将索引转换为1基，这里不要再+1
                                int vi = f[j];
                                int uvi = uvf != null ? uvf[j] + 1 : 0; // vt 需要1基
                                int ni = (ninf != null) ? ninf[j] + 1 : 0; // ★★★ 这里必须来自「角点法线索引」★★★

                                if (uvi > 0 && ni > 0)
                                {
                                    writer.Write($" {vi}/{uvi}/{ni}");
                                }
                                else if (uvi > 0)
                                {
                                    writer.Write($" {vi}/{uvi}");
                                }
                                else if (ni > 0)
                                {
                                    writer.Write($" {vi}/{ni}");
                                }
                                else
                                {
                                    writer.Write($" {vi}/{vi}");
                                }
                            }
                            writer.WriteLine();
                        }
                    }
                }
                //導出包圍盒測試
                if (false)
                {
                    if (obj.Name.IndexOf("CheckPoint", StringComparison.OrdinalIgnoreCase) < 0)
                    {
                        using (StreamWriter writer = new StreamWriter(objFile.Insert(objFile.Length - 4, "_Box"), false, Encoding.UTF8))
                        {
                            // ====== 新增：導出包圍盒為可視化立方體 ======
                            writer.WriteLine($"# Bounding Box for {obj.Name} - Generated by LuoHui");
                            writer.WriteLine($"g {obj.Name}_BoundingBox");

                            // --- 使用 obj.Bbmin / obj.Bbmax 計算世界空間包圍盒 ---
                            float[] bbmin, bbmax;

                            if (obj.Bbmin != null && obj.Bbmax != null &&
                                obj.Bbmin.Length >= 3 && obj.Bbmax.Length >= 3)
                            {
                                // 構造局部空間的 8 個角落點
                                var localCorners = new float[][]
                                {
                                    new float[] { obj.Bbmin[0], obj.Bbmin[1], obj.Bbmin[2] }, // 0
                                    new float[] { obj.Bbmax[0], obj.Bbmin[1], obj.Bbmin[2] }, // 1
                                    new float[] { obj.Bbmax[0], obj.Bbmax[1], obj.Bbmin[2] }, // 2
                                    new float[] { obj.Bbmin[0], obj.Bbmax[1], obj.Bbmin[2] }, // 3
                                    new float[] { obj.Bbmin[0], obj.Bbmin[1], obj.Bbmax[2] }, // 4
                                    new float[] { obj.Bbmax[0], obj.Bbmin[1], obj.Bbmax[2] }, // 5
                                    new float[] { obj.Bbmax[0], obj.Bbmax[1], obj.Bbmax[2] }, // 6
                                    new float[] { obj.Bbmin[0], obj.Bbmax[1], obj.Bbmax[2] }  // 7
                                };

                                // 將 8 個角落點轉換到世界空間
                                var worldCorners = new float[8][];
                                for (int i = 0; i < 8; i++)
                                {
                                    worldCorners[i] = currentTransform.ApplyToVertex(localCorners[i]);
                                    // 同樣處理 NaN（極少發生，但防萬一）
                                    if (float.IsNaN(worldCorners[i][0]) || float.IsNaN(worldCorners[i][1]) || float.IsNaN(worldCorners[i][2]))
                                    {
                                        worldCorners[i] = new float[] { 0.0f, 0.0f, 0.0f };
                                    }
                                }

                                // 計算世界空間的 min / max
                                bbmin = new float[3]
                                {
                                    worldCorners.Min(p => p[0]),
                                    worldCorners.Min(p => p[1]),
                                    worldCorners.Min(p => p[2])
                                };

                                bbmax = new float[3]
                                {
                                    worldCorners.Max(p => p[0]),
                                    worldCorners.Max(p => p[1]),
                                    worldCorners.Max(p => p[2])
                                };
                            }
                            else
                            {
                                // fallback: 若沒有預存 Bbmin/Bbmax，則從 transformed 頂點計算
                                var validVertices = transformed.Where(v => v.Length >= 3).ToArray();
                                bbmin = new float[3]
                                {
                                    validVertices.Min(v => v[0]),
                                    validVertices.Min(v => v[1]),
                                    validVertices.Min(v => v[2])
                                };

                                bbmax = new float[3]
                                {
                                    validVertices.Max(v => v[0]),
                                    validVertices.Max(v => v[1]),
                                    validVertices.Max(v => v[2])
                                };
                            }

                            // ====== 寫入 8 個頂點 ======
                            var corners = new float[][]
                            {
                                new float[] { bbmin[0], bbmin[1], bbmin[2] }, // 0
                                new float[] { bbmax[0], bbmin[1], bbmin[2] }, // 1
                                new float[] { bbmax[0], bbmax[1], bbmin[2] }, // 2
                                new float[] { bbmin[0], bbmax[1], bbmin[2] }, // 3
                                new float[] { bbmin[0], bbmin[1], bbmax[2] }, // 4
                                new float[] { bbmax[0], bbmin[1], bbmax[2] }, // 5
                                new float[] { bbmax[0], bbmax[1], bbmax[2] }, // 6
                                new float[] { bbmin[0], bbmax[1], bbmax[2] }  // 7
                            };

                            foreach (var c in corners)
                            {
                                writer.WriteLine($"v {c[0]:R} {c[1]:R} {c[2]:R}");
                            }
                            // ====== 寫入 12 個三角形面（6個面 × 2三角）======
                            // 頂點索引從 1 開始（OBJ 規範）
                            var faces = new (int a, int b, int c)[]
                            {
                                // 底面 (Z = min)
                                (1, 2, 3), (1, 3, 4),
                                // 頂面 (Z = max)
                                (5, 7, 6), (5, 8, 7),
                                // 前面 (+Y)
                                (4, 3, 7), (4, 7, 8),
                                // 後面 (-Y)
                                (1, 5, 6), (1, 6, 2),
                                // 左面 (-X)
                                (1, 4, 8), (1, 8, 5),
                                // 右面 (+X)
                                (2, 6, 7), (2, 7, 3)
                            };

                            foreach (var (a, b, c) in faces)
                            {
                                writer.WriteLine($"f {a} {b} {c}");
                            }
                        }
                    }
                }

                // 写 MTL 文件
                if (obj.Vertices.Count != 0 && obj.Name.IndexOf("CheckPoint", StringComparison.OrdinalIgnoreCase) < 0)
                {
                    using (StreamWriter mtlWriter = new StreamWriter(mtlFile, false, Encoding.UTF8))
                    {
                        string objName = obj.Name;
                        if (Regex.IsMatch(obj.Name, @"[\uAC00-\uD7A3]"))
                        {
                            objName = BitConverter.ToString(MD5.Create().ComputeHash(Encoding.UTF8.GetBytes(obj.Name))).Replace("-", "");
                        }
                        mtlWriter.WriteLine($"# mtl for {obj.Name} By LuoHui");
                        mtlWriter.WriteLine($"newmtl material_{objName}");
                        //mtlWriter.WriteLine("Ns 30.0000");
                        //mtlWriter.WriteLine("Ni 1.5000");
                        //mtlWriter.WriteLine("d 1.0000");
                        //mtlWriter.WriteLine("Tr 0.0000");
                        //mtlWriter.WriteLine("Tf 1.0000 1.0000 1.0000");
                        //mtlWriter.WriteLine("illum 2");
                        //mtlWriter.WriteLine("Ka 0.5500 0.5500 0.5500");
                        //mtlWriter.WriteLine("Kd 0.5500 0.5500 0.5500");
                        //mtlWriter.WriteLine("Ks 0.0000 0.0000 0.0000");
                        //mtlWriter.WriteLine("Ke 0.0000 0.0000 0.0000");
                        if (obj.Name == "xt_minimap" || obj.Name == "CollisionBody")
                        {
                            //小地圖使用透明度
                            mtlWriter.WriteLine("d 0.3000");
                        }

                        if (obj.Properties.TryGetValue("TextureName", out var texName))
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

                            foreach (var dir in new[] { objDir, themeDir2, themeCommonDir2, themeDir,  themeCommonDir, ad, stuff })
                            {
                                if (!Directory.Exists(dir)) continue;

                                bool isRecursive = (dir == stuff || dir == ad); // 只有 stuff、ad 遞迴搜尋
                                foreach (var ext in new[] {  ".png", ".dds", ".tga" })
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
                                        catch(Exception e)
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
                                if (Regex.IsMatch(foundPath, @"[\uAC00-\uD7A3]"))
                                {
                                    string NewName = BitConverter.ToString(MD5.Create().ComputeHash(Encoding.UTF8.GetBytes(foundPath))).Replace("-", "");
                                    string FileName = Path.GetFileName(foundPath).Replace(Path.GetFileNameWithoutExtension(foundPath), NewName);
                                    File.Copy(foundPath, $"{savePath}/{FileName}", true);
                                    foundPath = $"{savePath}/{FileName}";
                                }
                                //mtlWriter.WriteLine($"map_Ka {foundPath}");
                                mtlWriter.WriteLine($"map_Kd \"{foundPath}\"");
                                //mtlWriter.WriteLine($"map_d {foundPath}");

                            }
                            else
                            {
                                //Console.WriteLine($"[警告] 貼圖 {texName} 不存在");
                                //Console.WriteLine();
                                if (!FileNotFoundList.Contains(texName)) FileNotFoundList.Add($"{obj.Name}:{texName}");
                            }
                        }
                        else
                        {
                            //如果沒有TextureName
                            if (Path.GetFileNameWithoutExtension(filepath) == "model")
                            {
                                if (obj.Name == "face")
                                {
                                    mtlWriter.WriteLine($"map_Kd {Path.GetDirectoryName(filepath)}\\f00_1.png");
                                }
                                else
                                {
                                    mtlWriter.WriteLine($"map_Kd {Path.GetDirectoryName(filepath)}\\1.png");
                                }
                            }
                        }

                    }
                }
            }
            // 递归导出子对象
            foreach (var child in obj.Child)
            {
                if (child.Name == "")
                {
                    child.Name = obj.Name; //如果子物件沒有名字就用父物件的名字
                    child.Properties = obj.Properties;
                }
                string childPath = hierarchyPath + "__" + SanitizeName(child.Name);
                ExportChildObjRecursive(child, savePath, type, currentTransform, childPath, nameCounts , filepath);
            }
        }
        public static void MergeExportedObjs(string objFolder = ".", string outputMtl = "", string ansiName = "", int objCount = 1)
        {
            var objFiles = Directory.GetFiles(objFolder, "*.obj");
            Array.Sort(objFiles);

            var allVertices = new List<string>();
            var allUVs = new List<string>();
            var allGroupInfo = new List<(string groupName, string usemtl, List<string> faces, List<string> lines, string sourceFile)>();

            int vOffset = 0, vtOffset = 0;

            // 第一步：收集所有顶点、UV和组信息
            foreach (var file in objFiles)
            {
                var lines = File.ReadAllLines(file, Encoding.UTF8);

                var vertices = new List<string>();
                var uvs = new List<string>();
                var normals = new List<string>();
                var faceLines = new List<string>();
                var lineLines = new List<string>();
                var groupName = "";
                var currentUsemtl = "";

                foreach (var line in lines)
                {
                    if (line.StartsWith("v "))
                    {
                        if (!line.Contains("NaN") && !line.Contains("Inf") && !line.Contains("nan"))
                        {
                            vertices.Add(line);
                        }
                        else
                        {
                            Console.WriteLine($"obj頂點數據異常: {line}");
                            Console.ReadLine();
                        }
                    }
                    else if (line.StartsWith("vt "))
                    {
                        uvs.Add(line);
                    }
                    else if (line.StartsWith("vn "))
                    {
                        normals.Add(line);
                    }
                    else if (line.StartsWith("g "))
                    {
                        // 保存前一个组的信息
                        if (faceLines.Count > 0 || lineLines.Count > 0)
                        {
                            allGroupInfo.Add((groupName, currentUsemtl, new List<string>(faceLines), new List<string>(lineLines), Path.GetFileName(file)));
                            faceLines.Clear();
                            lineLines.Clear();
                        }
                        groupName = line.Substring(2).Trim();
                    }
                    else if (line.StartsWith("usemtl "))
                    {
                        currentUsemtl = line;
                    }
                    else if (line.StartsWith("f "))
                    {
                        string adjustedFace = "f";
                        var parts = line.Substring(2).Trim().Split(' ');

                        foreach (var part in parts)
                        {
                            if (part.Contains("/"))
                            {
                                var sub = part.Split('/');
                                string vStr = sub[0];
                                string vtStr = sub.Length > 1 && sub[1] != "" ? sub[1] : null;

                                int v = int.Parse(vStr) + vOffset;
                                if (vtStr != null)
                                {
                                    int vt = int.Parse(vtStr) + vtOffset;
                                    adjustedFace += $" {v}/{vt}";
                                }
                                else
                                {
                                    adjustedFace += $" {v}";
                                }
                            }
                            else
                            {
                                int v = int.Parse(part) + vOffset;
                                adjustedFace += $" {v}";
                            }
                        }
                        faceLines.Add(adjustedFace);
                    }
                    else if (line.StartsWith("l "))
                    {
                        //Console.WriteLine(file);
                        string adjustedLine = Regex.Replace(line, @"\d+", match =>
                        {
                            int v = int.Parse(match.Value) + vOffset;
                            return v.ToString();
                        });
                        lineLines.Add(adjustedLine);
                    }
                }

                // 保存最后一个组的信息
                if (faceLines.Count > 0 || lineLines.Count > 0)
                {
                    allGroupInfo.Add((groupName, currentUsemtl, new List<string>(faceLines), new List<string>(lineLines), Path.GetFileName(file)));
                }

                allVertices.AddRange(vertices);
                allUVs.AddRange(uvs);
                vOffset = allVertices.Count;
                vtOffset = allUVs.Count;
            }

            // 第二步：解决 g 冲突，为每个组生成唯一名称
            var uniqueGroups = new List<(string uniqueGroupName, string usemtl, List<string> faces, List<string> lines)>();
            var groupNameCounter = new Dictionary<string, int>();

            foreach (var info in allGroupInfo)
            {
                string baseGroupName = info.groupName;
                string uniqueGroupName = baseGroupName;

                // 如果组名已存在，添加计数器后缀
                if (groupNameCounter.ContainsKey(baseGroupName))
                {
                    groupNameCounter[baseGroupName]++;
                    uniqueGroupName = $"{baseGroupName}_{groupNameCounter[baseGroupName]}";
                }
                else
                {
                    groupNameCounter[baseGroupName] = 0;
                }

                uniqueGroups.Add((uniqueGroupName, info.usemtl, info.faces, info.lines));
            }

            // 第三步：计算实际需要生成的文件数量
            int totalGroups = uniqueGroups.Count;
            int actualObjCount = Math.Min(objCount, totalGroups); // 确保不超过实际组数

            if (actualObjCount <= 0)
            {
                actualObjCount = 1; // 至少生成一个文件
            }

            int groupsPerFile = (int)Math.Ceiling((double)totalGroups / actualObjCount);

            //Console.WriteLine($"[INFO] 总共有 {totalGroups} 个独立组，将生成 {actualObjCount} 个 .obj 文件，每个文件约 {groupsPerFile} 个组");
            Console.WriteLine($"[INFO] ObjGroupCount : {totalGroups}");

            // 第四步：生成输出文件
            for (int i = 0; i < actualObjCount; i++)
            {
                string outputObj;
                if (actualObjCount == 1)
                {
                    outputObj = $"{objFolder}{ansiName}.obj";
                }
                else
                {
                    outputObj = $"{objFolder}{ansiName}_{i}.obj";
                }

                var mergedLines = new List<string>();
                mergedLines.Add($"mtllib {Path.GetFileName(outputMtl)}");

                // 添加所有顶点和UV（所有文件共享）
                mergedLines.AddRange(allVertices);
                mergedLines.AddRange(allUVs);

                // 计算当前文件应包含的组范围
                int start = i * groupsPerFile;
                int end = Math.Min((i + 1) * groupsPerFile, totalGroups);

                // 添加当前文件包含的组
                for (int g = start; g < end; g++)
                {
                    var info = uniqueGroups[g];
                    mergedLines.Add($"g {info.uniqueGroupName}");
                    if (!string.IsNullOrEmpty(info.usemtl))
                        mergedLines.Add(info.usemtl);
                    mergedLines.AddRange(info.faces);
                    mergedLines.AddRange(info.lines);
                }

                // 写入文件
                using (var writer = new StreamWriter(outputObj, false, Encoding.UTF8))
                {
                    writer.WriteLine("#Export kartrider.1s to obj By LuoHui");
                    foreach (var line in mergedLines)
                        writer.WriteLine(line);
                }

                Console.WriteLine($"[INFO] Saved {outputObj}");
            }

            // 第五步：合并 MTL 文件
            var mtlFiles = Directory.GetFiles(objFolder, "*.mtl");
            var mtlSet = new HashSet<string>();
            var mergedMtlLines = new List<string>();

            foreach (var mtlFile in mtlFiles)
            {
                var lines = File.ReadAllLines(mtlFile, Encoding.Default);
                var sb = new StringBuilder();

                foreach (var line in lines)
                {
                    if (line.StartsWith("newmtl "))
                    {
                        if (sb.Length > 0)
                        {
                            string blockStr = sb.ToString();
                            if (mtlSet.Add(blockStr))
                                mergedMtlLines.Add(blockStr.TrimEnd());
                            sb.Clear();
                        }
                    }
                    sb.AppendLine(line);
                }

                if (sb.Length > 0)
                {
                    string blockStr = sb.ToString();
                    if (mtlSet.Add(blockStr))
                        mergedMtlLines.Add(blockStr.TrimEnd());
                }
            }

            using (var writer = new StreamWriter(outputMtl, false, Encoding.UTF8))
            {
                writer.WriteLine("#Export kartrider.1s to obj By LuoHui");
                foreach (var line in mergedMtlLines)
                    writer.WriteLine(line);
            }

            //Console.WriteLine($"[INFO] 合并完成！总共生成了 {actualObjCount} 个 .obj 文件，包含 {totalGroups} 个独立组");
        }

        #region TransformStack
        /// <summary>
        /// 用于累积父子对象的变换（3x3 线性矩阵 + 平移）
        /// </summary>
        public class TransformStack
        {
            public float[,] M { get; set; } // 3x3 线性
            public float[] T { get; set; }  // 平移

            public TransformStack()
            {
                M = new float[3, 3]
                {
                    { 1f, 0f, 0f },
                    { 0f, 1f, 0f },
                    { 0f, 0f, 1f }
                };
                T = new float[] { 0f, 0f, 0f };
            }

            public static TransformStack Combine(TransformStack parent, PartObj obj)
            {
                TransformStack local = BuildLocalFromPart(obj);
                TransformStack combined = new TransformStack();
                combined.M = Multiply(parent.M, local.M);
                float[] Mt = Multiply(parent.M, local.T);
                combined.T[0] = Mt[0] + parent.T[0];
                combined.T[1] = Mt[1] + parent.T[1];
                combined.T[2] = Mt[2] + parent.T[2];
                return combined;
            }
            private static TransformStack BuildLocalFromPart(PartObj obj)
            {
                TransformStack result = new TransformStack();

                // 預設單位矩陣
                result.M = new float[3, 3]
                {
                    { 1f, 0f, 0f },
                    { 0f, 1f, 0f },
                    { 0f, 0f, 1f }
                };

                bool hasScaleBase = obj.ScaleBase != null && obj.ScaleBase.Length == 3;
                bool hasScale = obj.Scale != null && obj.Scale.Length == 3;

                if (hasScaleBase)
                {
                    // 用 Vector3.X/Y/Z 填充矩陣
                    result.M[0, 0] = obj.ScaleBase[0].X;
                    result.M[0, 1] = obj.ScaleBase[0].Y;
                    result.M[0, 2] = obj.ScaleBase[0].Z;

                    result.M[1, 0] = obj.ScaleBase[1].X;
                    result.M[1, 1] = obj.ScaleBase[1].Y;
                    result.M[1, 2] = obj.ScaleBase[1].Z;

                    result.M[2, 0] = obj.ScaleBase[2].X;
                    result.M[2, 1] = obj.ScaleBase[2].Y;
                    result.M[2, 2] = obj.ScaleBase[2].Z;

                    if (hasScale)
                    {
                        float[,] scaleM = new float[3, 3]
                        {
                            { obj.Scale[0], 0f, 0f },
                            { 0f, obj.Scale[1], 0f },
                            { 0f, 0f, obj.Scale[2] }
                        };
                        result.M = Multiply(result.M, scaleM);
                    }
                }
                else if (hasScale)
                {
                    // 只有 Scale 時直接縮放單位矩陣
                    for (int i = 0; i < 3; i++)
                        result.M[i, i] = obj.Scale[i];
                }

                // 平移
                if (obj.Coord != null && obj.Coord.Length == 3)
                {
                    result.T[0] = obj.Coord[0];
                    result.T[1] = obj.Coord[1];
                    result.T[2] = obj.Coord[2];
                }

                return result;
            }

            public float[] ApplyToVertex(float[] vertex)
            {
                float[] mv = Multiply(M, vertex);
                return new float[] { mv[0] + T[0], mv[1] + T[1], mv[2] + T[2] };
            }

            public float[] ApplyToNormal(float[] normal)
            {
                float[] n = Multiply(M, normal);
                float len = (float)Math.Sqrt(n[0] * n[0] + n[1] * n[1] + n[2] * n[2]);
                if (len > 0)
                {
                    n[0] /= len;
                    n[1] /= len;
                    n[2] /= len;
                }
                return n;
            }

            private static float[] Multiply(float[,] A, float[] v)
            {
                return new float[]
                {
                    A[0,0]*v[0] + A[0,1]*v[1] + A[0,2]*v[2],
                    A[1,0]*v[0] + A[1,1]*v[1] + A[1,2]*v[2],
                    A[2,0]*v[0] + A[2,1]*v[1] + A[2,2]*v[2]
                };
            }

            private static float[,] Multiply(float[,] A, float[,] B)
            {
                float[,] C = new float[3, 3];
                for (int r = 0; r < 3; r++)
                    for (int c = 0; c < 3; c++)
                        C[r, c] = A[r, 0] * B[0, c] + A[r, 1] * B[1, c] + A[r, 2] * B[2, c];

                return C;
            }
            public static float Determinant(float[,] m)
            {
                float a = m[0,0], b = m[0,1], c = m[0,2];
                float d = m[1,0], e = m[1,1], f = m[1,2];
                float g = m[2,0], h = m[2,1], i = m[2,2];
                return a*(e*i - f*h) - b*(d*i - f*g) + c*(d*h - e*g);
            }
        }
        #endregion
        private static string SanitizeName(string name)
        {
            if (string.IsNullOrEmpty(name)) return "unnamed";
            string replaced = name.Replace(" ", "_");
            foreach (char c in Path.GetInvalidFileNameChars())
                replaced = replaced.Replace(c.ToString(), "_");
            return replaced;
        }

        private static string BuildExportBaseName(string type, string hierarchyPath)
        {
            // 根据层级路径构建导出名：
            // - 对于 track：去掉前两级（如 rootRelement、Scene_Root），其余保持
            // - 其他类型：不做处理
            string[] parts = hierarchyPath.Split(new string[] { "__" }, StringSplitOptions.RemoveEmptyEntries);

            if (!string.IsNullOrEmpty(type) && type.Equals("track", StringComparison.OrdinalIgnoreCase))
            {
                if (parts.Length >= 3)
                    parts = SubArray(parts, 2, parts.Length - 2);
                else if (parts.Length > 0)
                    parts = new string[] { parts[parts.Length - 1] };
            }

            string tail = parts.Length > 0 ? string.Join("__", parts) : hierarchyPath;
            return string.IsNullOrEmpty(type) ? tail : ($"{type}_{tail}");
        }

        private static T[] SubArray<T>(T[] data, int index, int length)
        {
            T[] result = new T[length];
            Array.Copy(data, index, result, 0, length);
            return result;
        }
    }
}
