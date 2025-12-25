using Aspose.ThreeD;
using Aspose.ThreeD.Entities;
using Aspose.ThreeD.Shading;
using Aspose.ThreeD.Utilities;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace _1S2Fbx
{
    class FbxExporter
    {
        public static string SavePath = @"C:\Users\Administrator\Desktop\1\";
        public static List<string> FileNotFoundList = new List<string>();
        public static double GetElement(Matrix4 m, int row, int col)
        {
            double[] arr = m.ToArray();
            return arr[row * 4 + col];
        }
        public static Matrix4 SetElement(Matrix4 m, int row, int col, double value)
        {
            double[] arr = m.ToArray();
            arr[row * 4 + col] = value;
            return new Matrix4(arr);
        }
        static void ExportPartObjToNode(Scene scene, Node parentNode, _1S2Obj.PartObj partObj, string filepath = @"C:\Users\Administrator\Desktop\kart2\DataRaw\kart_\cotton1\model.1s")
        {
            Node node = parentNode.CreateChildNode(partObj.Name);

            if (partObj.ScaleBase != null && partObj.ScaleBase.Length == 3)
            {
                Matrix4 baseMatrix = Matrix4.Identity;
                for (int i = 0; i < 3; i++)
                {
                    baseMatrix = SetElement(baseMatrix, i, 0, partObj.ScaleBase[i].X);
                    baseMatrix = SetElement(baseMatrix, i, 1, partObj.ScaleBase[i].Y);
                    baseMatrix = SetElement(baseMatrix, i, 2, partObj.ScaleBase[i].Z);
                }

                baseMatrix.Decompose(
                    out Vector3 _,
                    out Vector3 _,
                    out Quaternion rotation);

                if (partObj.Name == "handle")
                {
                    //Console.WriteLine(  );
                    //rotation = new Quaternion(rotation.X, rotation.Y, rotation.Z, rotation.W);
                }
                node.Transform.Rotation = rotation;
            }

            if (partObj.Scale != null && partObj.Scale.Length == 3)
                node.Transform.SetScale(partObj.Scale[0], partObj.Scale[1], partObj.Scale[2]);

            if (partObj.Coord != null && partObj.Coord.Length == 3)
                node.Transform.SetTranslation(partObj.Coord[0], partObj.Coord[1], partObj.Coord[2]);

            if (partObj.Vertices != null && partObj.Vertices.Count > 0)
            {
                Mesh mesh = new Mesh();

                // ---- 顶点 ----
                foreach (var v in partObj.Vertices)
                    mesh.ControlPoints.Add(new Vector4(v[0], v[1], v[2], 1));

                // ---- UV ----
                VertexElementUV uvElem = null;
                bool hasUv =
                    partObj.Uvs != null &&
                    partObj.Uvindices != null &&
                    partObj.Uvs.Count > 0 &&
                    partObj.Uvindices.Count > 0;

                if (hasUv)
                {
                    uvElem = mesh.CreateElementUV(
                        TextureMapping.Diffuse,
                        MappingMode.PolygonVertex,
                        ReferenceMode.IndexToDirect);
                }

                // ---- Normal ----
                bool hasNormal =
                    partObj.Normals != null &&
                    partObj.Normals.Count > 0;

                bool hasNormalIndex =
                    hasNormal &&
                    partObj.Normalindice != null &&
                    partObj.Normalindice.Count > 0;

                VertexElementNormal normalElem = null;

                if (hasNormal)
                {
                    if (hasNormalIndex)
                    {
                        normalElem = mesh.CreateElement(
                            VertexElementType.Normal,
                            MappingMode.PolygonVertex,
                            ReferenceMode.IndexToDirect) as VertexElementNormal;
                    }
                    else
                    {
                        normalElem = mesh.CreateElement(
                            VertexElementType.Normal,
                            MappingMode.ControlPoint,
                            ReferenceMode.Direct) as VertexElementNormal;

                        foreach (var n in partObj.Normals)
                            normalElem.Data.Add(new Vector4(n[0], n[1], n[2], 0));
                    }
                }

                // ---- Faces ----
                int normalCursor = 0;

                for (int i = 0; i < partObj.Indices.Count; i++)
                {
                    int[] face = partObj.Indices[i];
                    int[] fixedFace = new int[face.Length];
                    for (int j = 0; j < face.Length; j++)
                    {
                        // OBJ 是 1-based，这里必须转成 0-based
                        fixedFace[j] = face[j] - 1;
                    }
                    mesh.CreatePolygon(fixedFace);

                    for (int j = 0; j < face.Length; j++)
                    {
                        if (hasUv)
                        {
                            int uvIdx = partObj.Uvindices[i][j];
                            var uv = partObj.Uvs[uvIdx];
                            uvElem.Data.Add(new Vector4(uv[0], uv[1], 0, 1));
                            uvElem.Indices.Add(uvElem.Data.Count - 1);
                        }

                        if (hasNormalIndex)
                        {
                            int nIdx = partObj.Normalindice[normalCursor++];
                            var n = partObj.Normals[nIdx];
                            normalElem.Data.Add(new Vector4(n[0], n[1], n[2], 0));
                            normalElem.Indices.Add(normalElem.Data.Count - 1);
                        }
                    }
                }

                node.Entity = mesh;

                // ---- 材质 ----
                //if (partObj.Properties != null &&partObj.Properties.TryGetValue("TextureName", out var texName))
                //{
                //    PhongMaterial mat = new PhongMaterial($"{partObj.Name}_mat");
                //    mat.SetTexture("DiffuseColor", new Texture { FileName = @"C:\Users\Administrator\Desktop\kart2\DataRaw\kart_\cotton1\1.png" });
                //    node.Material = mat;
                //}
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
                        if (Regex.IsMatch(foundPath, @"[\uAC00-\uD7A3]"))
                        {
                            string NewName = BitConverter.ToString(MD5.Create().ComputeHash(Encoding.UTF8.GetBytes(foundPath))).Replace("-", "");
                            string FileName = Path.GetFileName(foundPath).Replace(Path.GetFileNameWithoutExtension(foundPath), NewName);
                            File.Copy(foundPath, $"{SavePath}/{FileName}", true);
                            foundPath = $"{SavePath}/{FileName}";
                        }

                        PhongMaterial mat = new PhongMaterial($"{partObj.Name}_mat");
                        mat.SetTexture("DiffuseColor", new Texture { FileName = foundPath });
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
            }

            // =========================
            // 递归子节点
            // =========================
            foreach (var child in partObj.Child)
            {
                ExportPartObjToNode(scene, node, child);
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

            //ExportPartObjToNode(scene, scene.RootNode, rootPartObj);
            ExportPartObjToNode(scene, scaledRoot, rootPartObj, filepath);

            scene.Save(outputFile, FileFormat.FBX7700Binary);
            Console.WriteLine("FBX export success: " + outputFile);
        }

    }
}
