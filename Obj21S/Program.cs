using Aspose.ThreeD.Render;
using Aspose.ThreeD.Utilities;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace Obj21S
{
    public class Program
    {
        static void Main(string[] args)
        {
            Console.Title = "Obj21S By LuoHui v1.0.2";
            Console.OutputEncoding = Encoding.UTF8;

            string filepath = "", SavePath = "";
            if (args.Length > 0)
            {
                filepath = args[0];
                SavePath = args[1];
            }
            else
            {
                //filepath = @"C:\Users\Administrator\Desktop\1\1.obj";
                filepath = @"C:\Users\Administrator\Desktop\1\cottonXUN_model.fbx";
                filepath = @"C:\Users\Administrator\Desktop\1\1.fbx";
                SavePath = @"C:\Users\Administrator\Desktop\1\test.1s";
            }
            FbxParser.LoadFbxModels(filepath, SavePath);
            //var objs = ObjParser.LoadObjModels(filepath);
            //ConvertObjToTrack1S(objs, SavePath);
        }
        public static void WriteProperty(PropertyNode node, BinaryWriter writer)
        {
            // 写 Name：先写字符数（不是字节数！），再写 UTF-16 字节
            byte[] nameBytes = Encoding.Unicode.GetBytes(node.Name);
            writer.Write(nameBytes.Length / 2); // Unicode 每个字符 2 字节
            writer.Write(nameBytes);

            // 写 Desc：注意你 Parse 时是原始字符串，所以这里也写原始值（不要加引号）
            byte[] descBytes = Encoding.Unicode.GetBytes(node.Value ?? "");
            writer.Write(descBytes.Length / 2);
            writer.Write(descBytes);

            // 写 Attributes 数量
            writer.Write(node.Attributes?.Count ?? 0);
            if (node.Attributes != null)
            {
                foreach (var kvp in node.Attributes)
                {
                    // Key
                    byte[] keyBytes = Encoding.Unicode.GetBytes(kvp.Key ?? "");
                    writer.Write(keyBytes.Length / 2);
                    writer.Write(keyBytes);

                    // Value
                    byte[] valueBytes = Encoding.Unicode.GetBytes(kvp.Value ?? "");
                    writer.Write(valueBytes.Length / 2);
                    writer.Write(valueBytes);
                }
            }

            // 写 Children 数量
            writer.Write(node.Children?.Count ?? 0);
            if (node.Children != null)
                foreach (var child in node.Children)
                    WriteProperty(child, writer); // 递归
        }
    }
    public class Vector3
    {
        public float X { get; set; }
        public float Y { get; set; }
        public float Z { get; set; }

        public Vector3(float x, float y, float z)
        {
            X = x;
            Y = y;
            Z = z;
        }
        public static Vector3 Cross(Vector3 a, Vector3 b)
        {
            return new Vector3(
                a.Y * b.Z - a.Z * b.Y,
                a.Z * b.X - a.X * b.Z,
                a.X * b.Y - a.Y * b.X
            );
        }
    }
    public class PropertyNode
    {
        public string Name { get; set; }
        public string Value { get; set; }
        public Dictionary<string, string> Attributes { get; set; }
        public List<PropertyNode> Children { get; set; } = new List<PropertyNode>();
    }
    public class KeyframeDataItem
    {
        public string Type { get; set; }
        public int Time { get; set; }
        public float Value1 { get; set; }
        public float Value2 { get; set; }
        public float Value3 { get; set; }
        public float Value4 { get; set; }
        public float Value5 { get; set; }
        public float Value6 { get; set; }

        public KeyframeDataItem(string type, int time, float v1, float v2, float v3, float v4, float v5, float v6)
        {
            Type = type;
            Time = time;
            Value1 = v1;
            Value2 = v2;
            Value3 = v3;
            Value4 = v4;
            Value5 = v5;
            Value6 = v6;
        }
        public override string ToString()
        {
            return $"{Type}~{Time}~{Value1}~{Value2}~{Value3}~{Value4}~{Value5}~{Value6}";
        }

        // 用于从一行字符串反序列化为 KeyframeDataItem 对象
        public static KeyframeDataItem FromString(string itemString)
        {
            if (string.IsNullOrEmpty(itemString)) return null;

            string[] parts = itemString.Split('~');
            if (parts.Length != 8) // 期望 8 个字段
            {
                Console.WriteLine($"Warning: Invalid KeyframeDataItem format: '{itemString}'. Expected 8 parts.");
                return null; // 或者抛出异常
            }

            try
            {
                string type = parts[0];
                int time = int.Parse(parts[1]);
                float v1 = float.Parse(parts[2]);
                float v2 = float.Parse(parts[3]);
                float v3 = float.Parse(parts[4]);
                float v4 = float.Parse(parts[5]);
                float v5 = float.Parse(parts[6]);
                float v6 = float.Parse(parts[7]);

                return new KeyframeDataItem(type, time, v1, v2, v3, v4, v5, v6);
            }
            catch (FormatException ex)
            {
                Console.WriteLine($"Error parsing KeyframeDataItem from string '{itemString}': {ex.Message}");
                return null; // 或者重新抛出异常
            }
        }
    }
    public class PartObj
    {
        public string Name { get; set; }
        public List<float[]> Vertices { get; set; }
        public List<float[]> Uvs { get; set; }
        public List<int[]> Uvindices { get; set; }
        public List<int[]> Indices { get; set; }
        public List<float[]> Tangent { get; set; }
        public List<int[]> NormalIndices { get; set; }
        public List<PartObj> Child { get; set; }
        public float[] Coord { get; set; }
        public Vector3[] ScaleBase { get; set; }
        public Matrix4 BindPoseMatrix { get; set; }
        public float[] Scale { get; set; }
        public float[] Bbmax { get; set; }
        public float[] Bbmin { get; set; }
        public Dictionary<string, string> Properties { get; set; }

        public List<KeyframeDataItem> keyframeDataList { get; set; } = new List<KeyframeDataItem>();
        public List<VertexWeight> Weights { get; set; }
        public BoneInfo Bones { get; set; }
        public AlphaProperty Alpha { get; set; }
        public class AlphaProperty
        {
            public int Id;
            public bool UseBlend;
            public BlendFactor SourceColorFactor;
            public BlendFactor DestinationColorFactor;
            public bool UseAlpha;
            public CompareFunction AlphaFunction;
            public int AlphaRef;
            public override string ToString()
            {
                return $"AlphaProperty:\r\n" +
                       $"  Id: {Id}\r\n" +
                       $"  UseBlend: {UseBlend}\r\n" +
                       $"  SourceColorFactor: {SourceColorFactor}\r\n" +
                       $"  DestinationColorFactor: {DestinationColorFactor}\r\n" +
                       $"  UseAlpha: {UseAlpha}\r\n" +
                       $"  AlphaFunction: {AlphaFunction}\r\n" +
                       $"  AlphaRef: {AlphaRef}";
            }
            public static AlphaProperty Parse(string text)
            {
                var alpha = new AlphaProperty();

                var lines = text.Split(new[] { '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);

                foreach (var rawLine in lines)
                {
                    var line = rawLine.Trim();

                    if (line.StartsWith("AlphaProperty"))
                        continue;

                    var parts = line.Split(new[] { ':' }, 2);
                    if (parts.Length != 2)
                        continue;

                    string key = parts[0].Trim();
                    string value = parts[1].Trim();

                    switch (key)
                    {
                        case "Id":
                            alpha.Id = int.Parse(value);
                            break;

                        case "UseBlend":
                            alpha.UseBlend = bool.Parse(value);
                            break;

                        case "SourceColorFactor":
                            alpha.SourceColorFactor =
                                (BlendFactor)Enum.Parse(typeof(BlendFactor), value);
                            break;

                        case "DestinationColorFactor":
                            alpha.DestinationColorFactor =
                                (BlendFactor)Enum.Parse(typeof(BlendFactor), value);
                            break;

                        case "UseAlpha":
                            alpha.UseAlpha = bool.Parse(value);
                            break;

                        case "AlphaFunction":
                            alpha.AlphaFunction =
                                (CompareFunction)Enum.Parse(typeof(CompareFunction), value);
                            break;

                        case "AlphaRef":
                            alpha.AlphaRef = int.Parse(value);
                            break;
                    }
                }

                return alpha;
            }
        }
        public class VertexWeight
        {
            public short BoneIndex1;
            public short BoneIndex2;
            public float Weight1;
            public float Weight2;
        }
        public class BoneInfo
        {
            public short FatherIndex;
            public bool unknow;
            public bool Add2Child;
        }
        public PartObj()
        {
            Name = "";
            Vertices = new List<float[]>(); //v
            Uvs = new List<float[]>(); //vt
            Uvindices = new List<int[]>(); //f vt
            Indices = new List<int[]>(); //f
            Tangent = new List<float[]>(); //vn
            NormalIndices = new List<int[]>();
            Child = new List<PartObj>();
            Coord = new float[3];
            ScaleBase = new Vector3[] { new Vector3(1, 0, 0), new Vector3(0, 1, 0), new Vector3(0, 0, 1) };
            Scale = new float[3] { 1, 1, 1 };

            Bbmax = new float[3];
            Bbmin = new float[3];

            Properties = new Dictionary<string, string>();
            keyframeDataList = new List<KeyframeDataItem>();
        }
        public override string ToString()
        {
            var sb = new System.Text.StringBuilder();

            sb.AppendLine("PartObj:");
            sb.AppendLine($"  Name: {Name}");
            sb.AppendLine($"  Vertices: {Vertices?.Count ?? 0}");
            sb.AppendLine($"  UVs: {Uvs?.Count ?? 0}");
            sb.AppendLine($"  Indices: {Indices?.Count ?? 0}");
            sb.AppendLine($"  UV Indices: {Uvindices?.Count ?? 0}");
            sb.AppendLine($"  Normals: {Tangent?.Count ?? 0}");
            sb.AppendLine($"  NormalIndices: {NormalIndices?.Count ?? 0}");
            sb.AppendLine($"  Child Count: {Child?.Count ?? 0}");

            sb.AppendLine($"  Coord: {Coord?[0]}, {Coord?[1]}, {Coord?[2]}");
            sb.AppendLine($"  Scale: {Scale?[0]}, {Scale?[1]}, {Scale?[2]}");

            sb.AppendLine("  ScaleBase:");
            sb.AppendLine($"    [{ScaleBase?[0].X}, {ScaleBase?[0].Y}, {ScaleBase?[0].Z}]");
            sb.AppendLine($"    [{ScaleBase?[1].X}, {ScaleBase?[1].Y}, {ScaleBase?[1].Z}]");
            sb.AppendLine($"    [{ScaleBase?[2].X}, {ScaleBase?[2].Y}, {ScaleBase?[2].Z}]");

            sb.AppendLine($"  BbMin: {Bbmin?[0]}, {Bbmin?[1]}, {Bbmin?[2]}");
            sb.AppendLine($"  BbMax: {Bbmax?[0]}, {Bbmax?[1]}, {Bbmax?[2]}");

            sb.AppendLine($"  Keyframes: {keyframeDataList?.Count ?? 0}");

            sb.AppendLine("  Properties:");
            if (Properties != null && Properties.Count > 0)
                foreach (var kv in Properties)
                    sb.AppendLine($"    {kv.Key}: {kv.Value}");
            else
                sb.AppendLine("    (none)");

            return sb.ToString();
        }
        public Matrix4 GetLocalMatrix()
        {
            // 局部矩陣 = ScaleBase * Scale + Coord
            Matrix4 localMatrix = new Matrix4(
                ScaleBase[0].X, ScaleBase[1].X, ScaleBase[2].X, 0,
                ScaleBase[0].Y, ScaleBase[1].Y, ScaleBase[2].Y, 0,
                ScaleBase[0].Z, ScaleBase[1].Z, ScaleBase[2].Z, 0,
                0, 0, 0, 1
            );

            Matrix4 scaleMatrix = Matrix4.Identity;
            scaleMatrix.m00 = Scale[0];
            scaleMatrix.m11 = Scale[1];
            scaleMatrix.m22 = Scale[2];

            localMatrix = localMatrix * scaleMatrix;

            localMatrix.m30 = Coord[0];
            localMatrix.m31 = Coord[1];
            localMatrix.m32 = Coord[2];

            return localMatrix;
        }
        public int GetMaxTimeRecursive()
        {
            int currentMax = 0;
            if (this.keyframeDataList != null && this.keyframeDataList.Any())
                currentMax = this.keyframeDataList.Max(item => item.Time);

            if (this.Child != null) // 檢查 Child 列表是否為 null
            {
                foreach (var child in this.Child)
                {
                    if (child != null) // 確保 child 物件本身不是 null
                    {
                        int childMaxTime = child.GetMaxTimeRecursive(); // 遞迴取得子樹的最大 Time
                        if (childMaxTime > currentMax)
                            currentMax = childMaxTime; // 更新最大值
                    }
                }
            }
            return currentMax;
        }
        public static PartObj MergeAnimationChildren(List<PartObj> animationParts)
        {
            var mergedAni = new PartObj { Name = "mergeAni" };
            if (animationParts == null || animationParts.Count == 0)
                return mergedAni;

            int childCount = animationParts[0].Child.Count;

            for (int i = 0; i < childCount; i++)
            {
                var mergedChild = new PartObj { Name = animationParts[0].Child[i].Name };

                int timeOffset = 0;
                foreach (var anim in animationParts)
                {
                    var srcChild = anim.Child[i];

                    if (srcChild.keyframeDataList != null && srcChild.keyframeDataList.Count > 0)
                    {
                        int maxTime = 0;
                        foreach (var kf in srcChild.keyframeDataList)
                        {
                            // 创建新 KeyframeDataItem，Time 加上偏移
                            var newKf = new KeyframeDataItem(kf.Type, kf.Time + timeOffset, kf.Value1, kf.Value2, kf.Value3, kf.Value4, kf.Value5, kf.Value6);

                            mergedChild.keyframeDataList.Add(newKf);

                            if (kf.Time > maxTime) maxTime = kf.Time;
                        }

                        // 下一个动画文件的偏移 = 当前最大 Time + 1
                        timeOffset += maxTime + 1;
                    }
                }

                // 添加合并后的子节点
                mergedAni.Child.Add(mergedChild);
            }

            return mergedAni;
        }
    }

}
