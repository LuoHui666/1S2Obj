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

        internal Dictionary<VertexPosKey, int> VertexMap { get; } = new Dictionary<VertexPosKey, int>();
    }

    public readonly struct VertexPosKey : IEquatable<VertexPosKey>
    {
        public readonly float X, Y, Z;
        public VertexPosKey(float[] v) { X = v[0]; Y = v[1]; Z = v[2]; }

        public bool Equals(VertexPosKey other) =>
            Math.Abs(X - other.X) < 1e-6f &&
            Math.Abs(Y - other.Y) < 1e-6f &&
            Math.Abs(Z - other.Z) < 1e-6f;

        public override int GetHashCode() =>
            X.GetHashCode() ^ Y.GetHashCode() ^ Z.GetHashCode();
    }

    public static class ObjParser
    {
        public static List<ObjModel> LoadObjModelsCorrect(string objPath)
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
                    var parts = line.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                    string name = parts.Length > 1 ? parts[1] : "unnamed";
                    current = new ObjModel { Name = name };
                    models.Add(current);
                    current.VertexMap.Clear();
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

                    var faceParts = line.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries).Skip(1).ToArray();
                    var indices = new List<int>();

                    foreach (var part in faceParts)
                    {
                        var split = part.Split('/');
                        int vGlobal = int.Parse(split[0]) - 1;
                        int vtGlobal = split.Length > 1 && !string.IsNullOrEmpty(split[1]) ? int.Parse(split[1]) - 1 : -1;

                        var posKey = new VertexPosKey(globalVertices[vGlobal]);
                        if (!current.VertexMap.TryGetValue(posKey, out int localIndex))
                        {
                            current.Vertices.Add(globalVertices[vGlobal]);
                            current.UVs.Add(vtGlobal >= 0 ? globalUVs[vtGlobal] : new float[] { 0f, 0f });
                            localIndex = current.Vertices.Count - 1;
                            current.VertexMap[posKey] = localIndex;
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
            // 全局頂點索引偏移
            int vertexOffset = 0;
            int uvOffset = 0;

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
                        int v1 = f.Item1 + 1 + vertexOffset;
                        int v2 = f.Item2 + 1 + vertexOffset;
                        int v3 = f.Item3 + 1 + vertexOffset;

                        int vt1 = f.Item1 + 1 + uvOffset;
                        int vt2 = f.Item2 + 1 + uvOffset;
                        int vt3 = f.Item3 + 1 + uvOffset;

                        sw.WriteLine($"f {v1}/{vt1} {v2}/{vt2} {v3}/{vt3}");
                    }

                    vertexOffset += model.Vertices.Count;
                    uvOffset += model.UVs.Count;
                    vertexOffset = 0;
                    uvOffset = 0;
                }
                    
            }
        }
    }
}
