using EditorCore.Common;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace Trv2Obj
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

                //角色的face手動修正位置
                if (obj.Name == "face")
                {
                    currentTransform.M = new float[3, 3]
                    {
                        { 0f, 0f, -1f },   // X' = -Z
                        { 0f, -1f, 0f },   // Y' = -Y
                        { 1f, 0f, 0f }     // Z' = X
                    };
                    for (int i = 0; i < vCount; i++)
                    {
                        float[] tv = currentTransform.ApplyToVertex(obj.Vertices[i]);
                        transformed[i] = tv;
                    }
                    for (int i = 0; i < transformed.Length; i++)
                    {
                        // 取出原始頂點
                        float[] tv = transformed[i];

                        // ⭐ 直接在 transformed 中加上偏移
                        tv[0] += 0.74f;  // 修改 transformed[i] 的 x 坐標
                        tv[1] += 0.0618f;  // 修改 transformed[i] 的 y 坐標
                        tv[2] += 0f;  // 修改 transformed[i] 的 z 坐標
                    }
                }

                // 计算包围盒
                float[] bbmin = new float[] { float.PositiveInfinity, float.PositiveInfinity, float.PositiveInfinity };
                float[] bbmax = new float[] { float.NegativeInfinity, float.NegativeInfinity, float.NegativeInfinity };
                for (int i = 0; i < transformed.Length; i++)
                {
                    float[] tv = transformed[i];
                    if (tv[0] < bbmin[0]) bbmin[0] = tv[0];
                    if (tv[1] < bbmin[1]) bbmin[1] = tv[1];
                    if (tv[2] < bbmin[2]) bbmin[2] = tv[2];
                    if (tv[0] > bbmax[0]) bbmax[0] = tv[0];
                    if (tv[1] > bbmax[1]) bbmax[1] = tv[1];
                    if (tv[2] > bbmax[2]) bbmax[2] = tv[2];
                }

                float ex = bbmax[0] - bbmin[0];
                float ey = bbmax[1] - bbmin[1];
                float ez = bbmax[2] - bbmin[2];
                float maxE = Math.Max(ex, Math.Max(ey, ez));
                float minE = Math.Min(ex, Math.Min(ey, ez));
                float ratio = (minE > 0f) ? (maxE / minE) : float.PositiveInfinity;

                // 线性矩阵与行列式日志
                if (false)
                {
                    float det = TransformStack.Determinant(currentTransform.M);
                    Console.WriteLine($"[LEAF] path={hierarchyPath} name={uniqueBase} v={obj.Vertices.Count} uv={(obj.Uvs == null ? 0 : obj.Uvs.Count)} n={(obj.Normals == null ? 0 : obj.Normals.Count)} f={obj.Indices.Count}");
                    Console.WriteLine($"       M=[[{currentTransform.M[0, 0]:R},{currentTransform.M[0, 1]:R},{currentTransform.M[0, 2]:R}],[{currentTransform.M[1, 0]:R},{currentTransform.M[1, 1]:R},{currentTransform.M[1, 2]:R}],[{currentTransform.M[2, 0]:R},{currentTransform.M[2, 1]:R},{currentTransform.M[2, 2]:R}]] T=[{currentTransform.T[0]:R},{currentTransform.T[1]:R},{currentTransform.T[2]:R}] det={det:R}");
                    if (obj.Scale != null && obj.Scale.Length == 3)
                    {
                        Console.WriteLine($"       Scale=[{obj.Scale[0]:R},{obj.Scale[1]:R},{obj.Scale[2]:R}] Coord=[{(obj.Coord == null ? 0 : obj.Coord[0]):R},{(obj.Coord == null ? 0 : obj.Coord[1]):R},{(obj.Coord == null ? 0 : obj.Coord[2]):R}]");
                    }
                    if (obj.ScaleBase != null && obj.ScaleBase.Length == 3)
                    {
                        Console.WriteLine($"       ScaleBaseRows r0=[{obj.ScaleBase[0].X:R},{obj.ScaleBase[0].Y:R},{obj.ScaleBase[0].Z:R}] r1=[{obj.ScaleBase[1].X:R},{obj.ScaleBase[1].Y:R},{obj.ScaleBase[1].Z:R}] r2=[{obj.ScaleBase[2].X:R},{obj.ScaleBase[2].Y:R},{obj.ScaleBase[2].Z:R}]");
                    }
                    Console.WriteLine($"       BBmin=[{bbmin[0]:R},{bbmin[1]:R},{bbmin[2]:R}] BBmax=[{bbmax[0]:R},{bbmax[1]:R},{bbmax[2]:R}] extent=[{ex:R},{ey:R},{ez:R}] ratio={ratio:F2}");
                }

                using (StreamWriter writer = new StreamWriter(objFile, false, Encoding.UTF8))
                {
                    writer.WriteLine($"# OBJ for {obj.Name} By LuoHui");

                    string objName = obj.Name;
                    if (Regex.IsMatch(obj.Name, @"[\uAC00-\uD7A3]"))
                    {
                        objName = BitConverter.ToString(MD5.Create().ComputeHash(Encoding.UTF8.GetBytes(obj.Name))).Replace("-", "");
                    }

                    writer.WriteLine($"usemtl material_{objName}");
                    writer.WriteLine($"g {obj.Name}");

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
                        var L = 1;
                        for (int i = 0; i < transformed.Length; i++)
                        {
                            writer.Write($" {L++}");
                        }

                    }
                    else
                    {
                        //是模型
                        writer.WriteLine($"mtllib {Path.GetFileName(mtlFile)}");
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

                        // 写法线
                        if (obj.Normals != null)
                        {
                            foreach (var n in obj.Normals)
                            {
                                float[] tn = currentTransform.ApplyToNormal(n);
                                writer.WriteLine($"vn {tn[0]:R} {tn[1]:R} {tn[2]:R}");
                            }
                        }

                        // 写面
                        for (int i = 0; i < obj.Indices.Count; i++)
                        {
                            int[] f = obj.Indices[i];
                            int[] uvf = obj.Uvindices != null && obj.Uvindices.Count > i ? obj.Uvindices[i] : null;

                            writer.Write("f");
                            for (int j = 0; j < f.Length; j++)
                            {
                                // 读取阶段已将索引转换为1基，这里不要再+1
                                int vi = f[j];
                                int uvi = uvf != null ? uvf[j] + 1 : 0; // vt 需要1基
                                int ni = (obj.Normals != null && obj.Normals.Count > 0) ? Math.Min(vi, obj.Normals.Count) : 0;

                                if (uvf != null && uvi > 0)
                                {
                                    if (ni > 0)
                                        writer.Write($" {vi}/{uvi}/{ni}");
                                    else
                                        writer.Write($" {vi}/{uvi}");
                                }
                                else if (obj.Uvs.Count == 0)
                                {
                                    //Console.WriteLine(obj.Name);
                                    writer.Write($" {vi}");
                                }
                                else
                                {
                                    if (ni > 0)
                                        writer.Write($" {vi}/{ni}");
                                    else
                                        writer.Write($" {vi}/{vi}");
                                }
                            }
                            writer.WriteLine();
                        }
                    }
                    
                }

                // 简单 MTL 文件
                using (StreamWriter mtlWriter = new StreamWriter(mtlFile, false, Encoding.UTF8))
                {
                    string objName = obj.Name;
                    if (Regex.IsMatch(obj.Name, @"[\uAC00-\uD7A3]"))
                    {
                        objName = BitConverter.ToString(MD5.Create().ComputeHash(Encoding.UTF8.GetBytes(obj.Name))).Replace("-", "");
                    }
                    //mtlWriter.WriteLine($"# mtl for {obj.Name} By LuoHui");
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
                    if (obj.Properties.TryGetValue("TextureName", out var texName))
                    {
                        string objDir = Path.GetDirectoryName(filepath); //先從根目錄尋找貼圖
                        string themeName = Path.GetFileName(objDir).Split('_')[0]; //根據目錄獲得主題名字
                        string themeDir = Path.Combine(objDir, "..", "..", "theme", themeName, "texture"); //去自己主題尋找貼圖
                        string themeCommonDir = Path.Combine(objDir, "..", "..", "theme", "common", "texture"); //最後去theme\common\texture
                        string ad = Path.Combine(objDir, "..", "..", "zeta_"); //最終廣告牌貼圖
                        string stuff = Path.Combine(objDir, "..", "..", "stuff");//動畫模型的貼圖
                        string foundPath = null;

                        foreach (var dir in new[] { objDir, themeDir , themeCommonDir, ad,stuff })
                        {
                            if (!Directory.Exists(dir)) continue;

                            bool isRecursive = (dir == stuff || dir == ad); // 只有 stuff、ad 遞迴搜尋
                            foreach (var ext in new[] { ".tga", ".png", ".dds" })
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
                                    catch
                                    {
                                        // 忽略沒有權限或損壞的資料夾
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

                        if (foundPath == null)
                        {
                            // 通用貼圖: 遍歷所有主題資料夾尋找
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
                            //如果貼圖路徑有韓文
                            if (Regex.IsMatch(foundPath, @"[\uAC00-\uD7A3]"))
                            {
                                string NewName = BitConverter.ToString(MD5.Create().ComputeHash(Encoding.UTF8.GetBytes(foundPath))).Replace("-", "");
                                string FileName = Path.GetFileName(foundPath).Replace(Path.GetFileNameWithoutExtension(foundPath), NewName);
                                File.Copy(foundPath,$"{savePath}/{FileName}",true);
                                foundPath = $"{savePath}/{FileName}";
                            }
                            //mtlWriter.WriteLine($"map_Ka {foundPath}");
                            mtlWriter.WriteLine($"map_Kd {foundPath}");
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
                //Console.WriteLine($"Exported OBJ: {objFile}");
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
                {
                    for (int c = 0; c < 3; c++)
                    {
                        C[r, c] = A[r, 0] * B[0, c] + A[r, 1] * B[1, c] + A[r, 2] * B[2, c];
                    }
                }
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
            {
                replaced = replaced.Replace(c.ToString(), "_");
            }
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
                {
                    parts = SubArray(parts, 2, parts.Length - 2);
                }
                else if (parts.Length > 0)
                {
                    // 层级不足两级，尽量保留最后一段
                    parts = new string[] { parts[parts.Length - 1] };
                }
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
