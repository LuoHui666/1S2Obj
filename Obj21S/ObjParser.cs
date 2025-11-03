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
        public List<float[]> Vertices { get; set; } = new List<float[]>();
        public List<float[]> UVs { get; set; } = new List<float[]>();
        public List<(int, int, int)> Faces { get; set; } = new List<(int, int, int)>();
        internal Dictionary<(int vIndex, int vtIndex), int> IndexMap { get; } = new Dictionary<(int, int), int>();
    }

    public static class ObjParser
    {
        public static List<ObjModel> LoadObjModels(string objPath)
        {
            var lines = File.ReadAllLines(objPath);
            var models = new List<ObjModel>();
            var globalVertices = new List<float[]>();
            var globalUVs = new List<float[]>();
            ObjModel current = null;

            foreach (var raw in lines)
            {
                var line = raw.Trim();
                if (string.IsNullOrEmpty(line) || line.StartsWith("#")) continue;

                if (line.StartsWith("g "))
                {
                    var name = line.Length > 2 ? line.Substring(2).Trim() : "unnamed";
                    current = new ObjModel { Name = name };
                    models.Add(current);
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
                        var split = part.Split('/');
                        int vIndex = int.Parse(split[0]) - 1;
                        int vtIndex = (split.Length > 1 && !string.IsNullOrEmpty(split[1])) ? int.Parse(split[1]) - 1 : -1;

                        var key = (vIndex, vtIndex);
                        if (!current.IndexMap.TryGetValue(key, out int localIndex))
                        {
                            current.Vertices.Add(globalVertices[vIndex]);
                            current.UVs.Add(vtIndex >= 0 && vtIndex < globalUVs.Count
                                ? globalUVs[vtIndex]
                                : new float[] { 0f, 0f });
                            localIndex = current.Vertices.Count - 1;
                            current.IndexMap[key] = localIndex;
                        }

                        indices.Add(localIndex);
                    }

                    // 三角化
                    for (int i = 1; i < indices.Count - 1; i++)
                        current.Faces.Add((indices[0], indices[i], indices[i + 1]));
                }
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
