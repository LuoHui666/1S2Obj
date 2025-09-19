using _1S2Obj;
using System;
using System.IO;
using System.Text;

namespace Trv2Obj
{
    internal class OBJExporter
    {
        /// <summary>
        /// 导出整个 PartObj 树，每个最终子对象单独 OBJ
        /// </summary>
        /// <param name="root">根对象</param>
        /// <param name="savePath">保存路径</param>
        /// <param name="type">类型，可自定义</param>
        public static void ExportEachChildObj(PartObj root, string savePath, string type = "default")
        {
            if (!Directory.Exists(savePath)) Directory.CreateDirectory(savePath);

            ExportChildObjRecursive(root, savePath, type, new TransformStack());
        }

        private static void ExportChildObjRecursive(PartObj obj, string savePath, string type, TransformStack parentTransform)
        {
            // 累积变换
            TransformStack currentTransform = TransformStack.Combine(parentTransform, obj);

            // 如果有顶点，导出为单独 OBJ
            if (obj.Vertices != null && obj.Vertices.Count > 0)
            {
                string objFile = Path.Combine(savePath, $"{type}_{obj.Name.Replace(" ", "_")}.obj");
                string mtlFile = Path.Combine(savePath, $"{type}_{obj.Name.Replace(" ", "_")}.mtl");

                using (StreamWriter writer = new StreamWriter(objFile, false, Encoding.UTF8))
                {
                    writer.WriteLine($"# OBJ for {obj.Name}");
                    writer.WriteLine($"mtllib {Path.GetFileName(mtlFile)}");

                    // 写顶点
                    foreach (var v in obj.Vertices)
                    {
                        float[] tv = currentTransform.ApplyToVertex(v);
                        writer.WriteLine($"v {tv[0]:F6} {tv[1]:F6} {tv[2]:F6}");
                    }

                    // 写UV
                    if (obj.Uvs != null)
                    {
                        foreach (var uv in obj.Uvs)
                            writer.WriteLine($"vt {uv[0]:F6} {uv[1]:F6}");
                    }

                    // 写法线
                    if (obj.Normals != null)
                    {
                        foreach (var n in obj.Normals)
                        {
                            float[] tn = currentTransform.ApplyToNormal(n);
                            writer.WriteLine($"vn {tn[0]:F6} {tn[1]:F6} {tn[2]:F6}");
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
                            int vi = f[j] + 1; // OBJ 1基
                            int uvi = uvf != null ? uvf[j] + 1 : 0;
                            int ni = f[j] + 1;

                            if (uvf != null)
                                writer.Write($" {vi}/{uvi}/{ni}");
                            else
                                writer.Write($" {vi}//{ni}");
                        }
                        writer.WriteLine();
                    }
                }

                // 简单 MTL 文件
                using (StreamWriter mtlWriter = new StreamWriter(mtlFile, false, Encoding.UTF8))
                {
                    mtlWriter.WriteLine($"newmtl material_{obj.Name}");
                    mtlWriter.WriteLine("Ka 1.0 1.0 1.0");
                    mtlWriter.WriteLine("Kd 1.0 1.0 1.0");
                    mtlWriter.WriteLine("Ks 0.0 0.0 0.0");
                    mtlWriter.WriteLine("d 1.0");
                    mtlWriter.WriteLine("illum 2");
                }

                Console.WriteLine($"Exported OBJ: {objFile}");
            }

            // 递归导出子对象
            foreach (var child in obj.Child)
                ExportChildObjRecursive(child, savePath, type, currentTransform);
        }

        #region TransformStack

        /// <summary>
        /// 用于累积父子对象的变换
        /// </summary>
        private class TransformStack
        {
            public float[] Scale { get; set; }
            public float[] Coord { get; set; }

            public TransformStack()
            {
                Scale = new float[] { 1f, 1f, 1f };
                Coord = new float[] { 0f, 0f, 0f };
            }

            public static TransformStack Combine(TransformStack parent, PartObj obj)
            {
                TransformStack t = new TransformStack();
                t.Scale[0] = parent.Scale[0] * obj.Scale[0];
                t.Scale[1] = parent.Scale[1] * obj.Scale[1];
                t.Scale[2] = parent.Scale[2] * obj.Scale[2];

                t.Coord[0] = parent.Coord[0] + obj.Coord[0] * parent.Scale[0];
                t.Coord[1] = parent.Coord[1] + obj.Coord[1] * parent.Scale[1];
                t.Coord[2] = parent.Coord[2] + obj.Coord[2] * parent.Scale[2];

                return t;
            }

            public float[] ApplyToVertex(float[] vertex)
            {
                return new float[]
                {
                    vertex[0] * Scale[0] + Coord[0],
                    vertex[1] * Scale[1] + Coord[1],
                    vertex[2] * Scale[2] + Coord[2]
                };
            }

            public float[] ApplyToNormal(float[] normal)
            {
                // 法线只应用缩放
                float[] n = new float[]
                {
                    normal[0] * Scale[0],
                    normal[1] * Scale[1],
                    normal[2] * Scale[2]
                };
                // 归一化
                float len = (float)Math.Sqrt(n[0] * n[0] + n[1] * n[1] + n[2] * n[2]);
                if (len > 0)
                {
                    n[0] /= len;
                    n[1] /= len;
                    n[2] /= len;
                }
                return n;
            }
        }

        #endregion
    }
}
