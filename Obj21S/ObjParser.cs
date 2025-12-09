using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace Obj21S
{
    public class ObjModel
    {
        public string Name { get; set; } = "";
        public string MaterialName { get; set; } = "";
        public string TexturePath { get; set; } = "";
        public List<float[]> Vertices { get; set; } = new List<float[]>();
        public List<float[]> UVs { get; set; } = new List<float[]>();
        public List<float[]> Normals { get; set; } = new List<float[]>(); // ✅ 法線資料
        public List<(int, int, int)> Faces { get; set; } = new List<(int, int, int)>();
        public List<int[]> Lines { get; set; } = new List<int[]>();
        internal Dictionary<(int vIndex, int vtIndex, int vnIndex), int> IndexMap { get; } = new Dictionary<(int, int, int), int>();
        public List<uint> Indices { get; set; } = new List<uint>();
    }

    public static class ObjParser
    {
        public static List<ObjModel> LoadObjModels(string objPath)
        {
            var lines = File.ReadAllLines(objPath);
            var models = new List<ObjModel>();
            var globalVertices = new List<float[]>();
            var globalUVs = new List<float[]>();
            var globalNormals = new List<float[]>();
            ObjModel current = null;
            string currentMtlLib = "";

            // 先掃描 mtllib 行，記錄 MTL 檔案名稱
            foreach (var raw in lines)
            {
                var line = raw.Trim();
                if (line.StartsWith("mtllib "))
                {
                    currentMtlLib = line.Substring(7).Trim();
                    break;
                }
            }

            // ✅ 預先讀取 MTL 文件，建立材質對應表
            var materialMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (!string.IsNullOrEmpty(currentMtlLib))
            {
                var mtlPath = Path.Combine(Path.GetDirectoryName(objPath) ?? ".", currentMtlLib);
                if (File.Exists(mtlPath))
                {
                    string currentMat = null;
                    foreach (var raw in File.ReadAllLines(mtlPath))
                    {
                        var line = raw.Trim();
                        if (string.IsNullOrEmpty(line) || line.StartsWith("#")) continue;

                        if (line.StartsWith("newmtl "))
                            currentMat = line.Substring(7).Trim();
                        else if (line.StartsWith("map_Kd ") && currentMat != null)
                            materialMap[currentMat] = line.Substring(7).Trim();
                    }
                }
            }

            foreach (var raw in lines)
            {
                var line = raw.Trim();
                if (string.IsNullOrEmpty(line) || line.StartsWith("#")) continue;

                if (line.StartsWith("mtllib "))
                {
                    // ✅ 記錄整個 OBJ 使用的材質庫
                    currentMtlLib = line.Substring(7).Trim();
                }
                else if(line.StartsWith("g "))
                {
                    var name = line.Length > 2 ? line.Substring(2).Trim() : "unnamed";
                    current = new ObjModel { Name = name };
                    models.Add(current);
                }
                else if (line.StartsWith("usemtl "))
                {
                    if (current == null)
                    {
                        current = new ObjModel { Name = "unnamed" };
                        models.Add(current);
                    }

                    var mtlName = line.Substring(7).Trim();
                    current.MaterialName = mtlName;

                    // ✅ 若在 mtl 表裡找到 map_Kd，存入材質貼圖路徑
                    if (materialMap.TryGetValue(mtlName, out string mapKd))
                        current.TexturePath = mapKd;
                }
                else if (line.StartsWith("v "))
                {
                    var p = line.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                    globalVertices.Add(new float[]
                    {
                        float.Parse(p[1], CultureInfo.InvariantCulture),
                        float.Parse(p[2], CultureInfo.InvariantCulture),
                        float.Parse(p[3], CultureInfo.InvariantCulture)
                    });
                }
                else if (line.StartsWith("vt "))
                {
                    var p = line.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                    globalUVs.Add(new float[]
                    {
                        float.Parse(p[1], CultureInfo.InvariantCulture),
                        float.Parse(p[2], CultureInfo.InvariantCulture)
                    });
                }
                else if (line.StartsWith("vn ")) // ✅ 新增：讀取法線
                {
                    var p = line.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                    globalNormals.Add(new float[]
                    {
                        float.Parse(p[1], CultureInfo.InvariantCulture),
                        float.Parse(p[2], CultureInfo.InvariantCulture),
                        float.Parse(p[3], CultureInfo.InvariantCulture)
                    });
                }
                else if (line.StartsWith("f "))
                {
                    if (current == null)
                    {
                        current = new ObjModel { Name = "unnamed" };
                        models.Add(current);
                    }

                    var faceParts = line.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries).Skip(1);
                    var indices = new List<int>();

                    foreach (var part in faceParts)
                    {
                        // 支援 f v/vt/vn 或 v//vn 格式
                        var split = part.Split('/');
                        int vIndex = int.Parse(split[0]) - 1;
                        int vtIndex = (split.Length > 1 && !string.IsNullOrEmpty(split[1])) ? int.Parse(split[1]) - 1 : -1;
                        int vnIndex = (split.Length > 2 && !string.IsNullOrEmpty(split[2])) ? int.Parse(split[2]) - 1 : -1;

                        var key = (vIndex, vtIndex, vnIndex);
                        if (!current.IndexMap.TryGetValue(key, out int localIndex))
                        {
                            current.Vertices.Add(globalVertices[vIndex]);
                            current.UVs.Add(vtIndex >= 0 && vtIndex < globalUVs.Count ? globalUVs[vtIndex] : new float[] { 0f, 0f });
                            current.Normals.Add(vnIndex >= 0 && vnIndex < globalNormals.Count ? globalNormals[vnIndex] : new float[] { 0f, 0f, 1f });
                            localIndex = current.Vertices.Count - 1;
                            current.IndexMap[key] = localIndex;
                        }

                        indices.Add(localIndex);
                        current.Indices.Add((uint)(localIndex + 1));
                    }

                    // 三角化
                    for (int i = 1; i < indices.Count - 1; i++)
                        current.Faces.Add((indices[0], indices[i], indices[i + 1]));
                }
                else if (line.StartsWith("l "))
                {
                    if (current == null)
                    {
                        current = new ObjModel { Name = "unnamed_line" };
                        models.Add(current);
                    }

                    var lineParts = line.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries).Skip(1).ToArray();
                    var indices = new List<int>();

                    foreach (var part in lineParts)
                    {
                        var split = part.Split('/');
                        if (int.TryParse(split[0], out int vIndex))
                        {
                            int vtIndex = (split.Length > 1 && !string.IsNullOrEmpty(split[1])) ? int.Parse(split[1]) - 1 : -1;
                            var key = (vIndex - 1, vtIndex, -1);

                            if (!current.IndexMap.TryGetValue(key, out int localIndex))
                            {
                                current.Vertices.Add(globalVertices[vIndex - 1]);
                                localIndex = current.Vertices.Count - 1;
                                current.IndexMap[key] = localIndex;
                            }
                            indices.Add(localIndex);
                        }
                    }

                    // 將多點 polyline 拆成線段存入 Lines
                    for (int i = 0; i < indices.Count - 1; i++)
                        current.Lines.Add(new int[] { indices[i], indices[i + 1] });
                }
            }

            //重名檢查
            var duplicates = models
                .GroupBy(m => m.Name)
                .Where(g => g.Count() > 1)
                .ToList();

            if (duplicates.Any())
            {
                Console.WriteLine("ObjName 出現重複:");
                foreach (var group in duplicates)
                {
                    Console.WriteLine($"- ObjName: \"{group.Key}\"  重複數: {group.Count()}");
                    // 可选：输出每个重复对象的详细信息（如 ID、ToString() 等）
                    foreach (var obj in group)
                    {
                        Console.WriteLine($"    ObjName: {obj.Name}");
                    }
                }
                throw new InvalidOperationException("存在重复的 Name，无法构建字典。");
            }

            return models;
        }

        public static void SaveObj(string filePath, List<ObjModel> models)
        {
            foreach (var model in models)
            {
                using (var sw = new StreamWriter($@"{filePath}/{model.Name}.obj"))
                {
                    sw.WriteLine("# Exported OBJ");
                    sw.WriteLine($"g {model.Name}");

                    // 寫入頂點
                    foreach (var v in model.Vertices)
                        sw.WriteLine($"v {v[0].ToString(CultureInfo.InvariantCulture)} {v[1].ToString(CultureInfo.InvariantCulture)} {v[2].ToString(CultureInfo.InvariantCulture)}");

                    // 寫入UV
                    foreach (var uv in model.UVs)
                        sw.WriteLine($"vt {uv[0].ToString(CultureInfo.InvariantCulture)} {uv[1].ToString(CultureInfo.InvariantCulture)}");

                    // 寫入面
                    foreach (var f in model.Faces)
                    {
                        // OBJ 索引從1開始
                        int v1 = f.Item1 + 1;
                        int v2 = f.Item2 + 1;
                        int v3 = f.Item3 + 1;

                        int vt1 = f.Item1 + 1;
                        int vt2 = f.Item2 + 1;
                        int vt3 = f.Item3 + 1;

                        sw.WriteLine($"f {v1}/{vt1} {v2}/{vt2} {v3}/{vt3}");
                    }

                }
                    
            }
        }
    }
}
