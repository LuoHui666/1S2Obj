﻿using Aspose.ThreeD;
using Aspose.ThreeD.Animation;
using Aspose.ThreeD.Deformers;
using Aspose.ThreeD.Entities;
using Aspose.ThreeD.Formats;
using Aspose.ThreeD.Shading;
using Aspose.ThreeD.Utilities;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using static _1S2Obj.OBJExporter;

namespace _1S2Fbx
{
    class FbxExporter
    {
        public static string SavePath = @"C:\Users\Administrator\Desktop\1\";
        public static string _filepath = @"C:\Users\Administrator\Desktop\kart2\DataRaw\kart_\cotton1\model.1s";
        public static List<string> FileNotFoundList = new List<string>();
        public static void ExportToFbx(_1S2Obj.PartObj rootPartObj, string outputFile, string filepath = @"C:\Users\Administrator\Desktop\kart2\DataRaw\kart_\cotton1\model.1s")
        {
            //BakePartObjRecursive(rootPartObj, new TransformStack()); //走烘焙但動畫有問題
            //testfbx();
            _filepath = filepath;
            SavePath = Path.GetDirectoryName(outputFile);
            Scene scene = new Scene();
            scene.AssetInfo.AxisSystem = new AxisSystem(
                CoordinateSystem.RightHanded, // CoordAxis = 0
                Axis.YAxis,   // UpAxis = 1
                Axis.ZAxis   // FrontAxis = 2
            );
            scene.AssetInfo.Title = "1S2Fbx By LuoHui";
            scene.AssetInfo.Author = $"LuoHui";
            scene.AssetInfo.UnitScaleFactor = 2.54; //同步max單位
            ExportPartObjToNode(scene, scene.RootNode, rootPartObj, Matrix4.Identity);

            FbxSaveOptions options = new FbxSaveOptions(FileFormat.FBX7700Binary);
            //options = new FbxSaveOptions(FileFormat.FBX7700ASCII);
            options.EmbedTextures = true;               // 嵌入貼圖
            //options.ExportLegacyMaterialProperties = false; // 兼容舊版材質屬性
            scene.Save(outputFile, options);

            foreach (var texName in FileNotFoundList)
                Console.WriteLine($"[警告] 貼圖 {texName} 不存在");

            Console.WriteLine("FBX export success: " + outputFile);
        }
        static void ExportPartObjToNode(Scene scene, Node parentNode, _1S2Obj.PartObj partObj, Matrix4 parentMatrix)
        {
            Node node = parentNode;
            Matrix4 localMatrix = partObj.GetLocalMatrix();
            localMatrix.Decompose(out _, out Vector3 scaling, out Quaternion rotation);

            //攝像機
            if (partObj.Properties.TryGetValue("ReCamera", out string camera))
            {
                var parts = camera.Split('/');
                if (float.TryParse(parts[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float fovX) &&
                    float.TryParse(parts[3], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float 近距剪切) &&
                    float.TryParse(parts[5], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float 遠距剪切))
                {
                    var cam = new Camera(ProjectionType.Perspective);
                    cam.ApertureMode = ApertureMode.HorizAndVert;
                    cam.FieldOfViewX = fovX;
                    cam.NearPlane = Math.Max(近距剪切 / 100, 0.01);
                    cam.FarPlane = Math.Max(遠距剪切 / 100, cam.NearPlane);

                    node = parentNode.CreateChildNode(partObj.Name, cam);
                    Vector3 eulerAnglesInRadians = rotation.EulerAngles();
                    double rx_deg = eulerAnglesInRadians.X * 180.0 / Math.PI;
                    double ry_deg = eulerAnglesInRadians.Y * 180.0 / Math.PI;
                    double rz_deg = eulerAnglesInRadians.Z * 180.0 / Math.PI;
                    node.Transform.SetEulerAngles(rx_deg, ry_deg - 270, rz_deg - 90);
                }
            }
            else
            {
                node = parentNode.CreateChildNode(partObj.Name);
                node.Transform.TransformMatrix = localMatrix;

                //ToMovableObject 容器：.1s 裡「容器自身的 Coord」與嵌套 occurrence（#mo_*）各自存
                //一份世界變換（不開動畫時兩者相等；開動畫時 occurrence 的關鍵幀是世界座標、首幀
                //等於容器 Coord），兩者不是父子疊乘關係，但 FBX 只能用父子節點疊乘表達層級。
                //若把容器矩陣原樣掛上去，FBX 會把容器再乘一次 → 世界變換被二次施加、動畫位置全跑掉。
                //因此容器節點固定為單位矩陣（只當結構佔位），真正的世界變換與世界空間動畫都留在
                //子節點上；而容器「自身」的那份世界變換改用 UDP 屬性 side-channel 帶出，
                //匯入端再還原（見 FbxParser.TryWriteContainerTransform）——否則回寫 1s 時
                //容器的 Coord 只會被子節點覆蓋成 0，等於把碰撞體的位置弄丟。
                if (partObj.Name != null && partObj.Child.Count > 0
                    && partObj.Name.StartsWith("ToMovableObject_", StringComparison.Ordinal))
                {
                    node.Transform.TransformMatrix = Matrix4.Identity;

                    if (partObj.ScaleBase != null && partObj.ScaleBase.Length == 3
                        && partObj.Coord != null && partObj.Coord.Length == 3
                        && partObj.Scale != null && partObj.Scale.Length == 3)
                    {
                        var ci = System.Globalization.CultureInfo.InvariantCulture;
                        var sb = partObj.ScaleBase;
                        partObj.Properties["ToMovableObjectTransformProperty"] = string.Join(" ",
                            new[]
                            {
                                sb[0].X, sb[0].Y, sb[0].Z,
                                sb[1].X, sb[1].Y, sb[1].Z,
                                sb[2].X, sb[2].Y, sb[2].Z,
                                partObj.Coord[0], partObj.Coord[1], partObj.Coord[2],
                                partObj.Scale[0], partObj.Scale[1], partObj.Scale[2],
                            }.Select(v => v.ToString("R", ci)));
                    }
                }
                //Console.WriteLine(partObj.Name);
                //Console.WriteLine(localMatrix.ToString());

                //指定對象特殊處理
                if (partObj.Name == "ObjByLuoHui")
                {
                    node.Transform.SetScale(scaling.X * 0.01f, scaling.Y * 0.01f, scaling.Z * 0.01f); // 整体缩放
                    float angleRad = -90.0f * (float)(Math.PI / 180.0); // 转为弧度
                    Quaternion rotX = Quaternion.FromAngleAxis(angleRad, Vector3.UnitX);
                    node.Transform.Rotation = rotX;
                }
                else if (partObj.Name == "face" && partObj.keyframeDataList?.Count == 0)
                {
                    var toDummy = parentNode.GetChild("body")?.GetChild(0)?.GetChild(0)?.GetChild(0)?.GetChild(0)?.GetChild(0)?.GetChild("5_Head");
                    if (toDummy != null)
                        toDummy.AddChildNode(node);
                }
                else if (partObj.Name == "eyebrow" && partObj.keyframeDataList?.Count == 0)
                {
                    var headDummy = parentNode.GetChild("body")?.GetChild(0)?.GetChild(0)?.GetChild(0)?.GetChild(0)?.GetChild(0)?.GetChild("5_Head");
                    if (headDummy != null)
                        headDummy.AddChildNode(node);
                }
            }

            //設定Property
            var propertyValue = string.Join("\r\n",
                partObj.Properties
                    .Where(kv => kv.Key.IndexOf("Property", StringComparison.OrdinalIgnoreCase) >= 0)
                    .Select(kv => $"{kv.Key}={kv.Value}")
            );

            if (partObj.Properties.TryGetValue("maxscript", out string maxscript))
                propertyValue += $"\r\n{maxscript}";

            if (!string.IsNullOrEmpty(propertyValue))
                node.SetProperty("UDP3DSMAX", propertyValue);

            AddAnimation(partObj,node,scene);
            
            if (partObj.Vertices.Count != 0 && partObj.Indices.Count == 0)
            {
                //是樣條線
                Line line = new Line();
                HashSet<string> uniquePoints = new HashSet<string>();

                //修改成中心軸
                var ObjCenter = GetObjCenter(partObj);
                foreach (var v in partObj.Vertices)
                {
                    float x = v[0] - (float)ObjCenter.X;
                    float y = v[1] - (float)ObjCenter.Y;
                    float z = v[2] - (float)ObjCenter.Z;

                    string pointKey = $"{x},{y},{z}";

                    if (!uniquePoints.Contains(pointKey))
                    {
                        line.ControlPoints.Add(new Vector4(x, y, z, 1));
                        uniquePoints.Add(pointKey);
                    }
                }

                line.MakeDefaultIndices();
                node.Entity = line;
                node.Transform.Translation = ObjCenter;
            }
            else if (partObj.Vertices != null && partObj.Vertices.Count > 0)
            {
                Mesh mesh = new Mesh();

                //檢查點需要把軸移動到中心
                if (partObj.Name.IndexOf("CheckPoint", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    var objCenter = GetObjCenter(partObj);
                    for (int i = 0; i < partObj.Vertices.Count; i++)
                    {
                        var v = partObj.Vertices[i];

                        v[0] -= (float)objCenter.X;
                        v[1] -= (float)objCenter.Y;
                        v[2] -= (float)objCenter.Z;
                    }
                    node.Transform.Translation = objCenter;
                }

                // ---- 顶点 ----
                foreach (var v in partObj.Vertices)
                    mesh.ControlPoints.Add(new Vector4(v[0], v[1], v[2], 1));

                //法線
                if (partObj.Normal.Count != 0)
                {
                    VertexElementNormal normalElement = (VertexElementNormal)mesh.CreateElement(VertexElementType.Normal, MappingMode.AllSame, ReferenceMode.Direct);
                    for (int i = 0; i < partObj.Vertices.Count; i++)
                    {
                        normalElement.Data.Add(new FVector4(partObj.Normal[0][0], partObj.Normal[0][1], partObj.Normal[0][2]));
                    }
                    mesh.VertexElements.Add(normalElement);
                }

                //非正交修复
                if (!IsOrthogonal(partObj.ScaleBase))
                {
                    Console.WriteLine($"FixNotOrthogonal: {partObj.Name}");
                    for (int i = 0; i < mesh.ControlPoints.Count; i++)
                        mesh.ControlPoints[i] = localMatrix * mesh.ControlPoints[i];

                    node.Transform.TransformMatrix = Matrix4.Identity; // 重置节点变换，因为顶点已经被预变换了
                }
                //權重表
                if (partObj.Weights != null)
                {
                    SkinDeformer skin = new SkinDeformer();
                    mesh.Deformers.Add(skin);

                    Dictionary<int, Bone> boneDict = new Dictionary<int, Bone>();
                    foreach (var childBone in partObj.Child)
                        AddBoneHierarchy(childBone, node, scene, boneDict, skin);
                    partObj.Child = new List<_1S2Obj.PartObj>();

                    //設置控制點權重
                    for (int vertexIndex = 0; vertexIndex < partObj.Weights.Count; vertexIndex++)
                    {
                        var w = partObj.Weights[vertexIndex];

                        if (w.BoneIndex1 != 255 && w.Weight1 > 0)
                            boneDict[w.BoneIndex1].SetWeight(vertexIndex, w.Weight1);

                        if (w.BoneIndex2 != 255 && w.Weight2 > 0)
                            boneDict[w.BoneIndex2].SetWeight(vertexIndex, w.Weight2);
                    }

                    //設定bindpose
                    Pose bindPose = new Pose("BindPose");
                    bindPose.PoseType = PoseType.BindPose;
                    AddNodeAndChildrenToBindPose(bindPose, scene.RootNode);
                    void AddNodeAndChildrenToBindPose(Pose pose, Node node2)
                    {
                        pose.AddBonePose(node2, partObj.BindPoseMatrix, true);
                        foreach (var child in node2.ChildNodes)
                            AddNodeAndChildrenToBindPose(pose, child);
                    }
                    scene.Poses.Add(bindPose);
                }

                // ---- Faces and Collect Fixed Faces for UVs (if needed) ----
                List<int[]> fixedFacesForUVs = new List<int[]>(); // 用於存儲修正後的面索引
                for (int i = 0; i < partObj.Indices.Count; i++)
                {
                    int[] face = partObj.Indices[i];
                    int[] fixedFace = new int[face.Length];
                    for (int j = 0; j < face.Length; j++)
                        fixedFace[j] = face[j] - 1; // OBJ 是 1-based，这里必须转成 0-based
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
                            uvsId = fixedFacesForUVs.SelectMany(face => face).ToArray(); // 使用修正後的索引
                        else
                            uvsId = new int[0]; // 跳過 UV 設置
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
                node.Entity = mesh;
            }
            else
            {
                //dummy對象處理
                //非正交修复
                if (!IsOrthogonal(partObj.ScaleBase))
                {
                    Console.WriteLine($"NotOrthogonal_Dummy: {partObj.Name}");
                    // 无法完美转换的根本原因是：非正交矩阵所代表的变换（可能包含剪切）超出了 PRS 分解所能表达的变换类型的范围。
                    // Decompose() 是一个“最佳拟合”过程，它会丢失那些 PRS 模型无法表示的信息（如剪切），并尽可能地用旋转和缩放来近似原始变换，但这必然导致误差。
                }
            }

            // ---- 材质 ----
            if (partObj.Properties != null && partObj.Vertices.Count != 0 && partObj.Properties.TryGetValue("TextureName", out var texNameValue))
            {
                var texName = texNameValue?.Split(',')[0];
                string objDir = Path.GetDirectoryName(_filepath); //先從根目錄尋找貼圖
                string themeName = Path.GetFileName(objDir).Split('_')[0]; //根據目錄獲得主題名字
                string themeDir = Path.Combine(objDir, "..", "..", "theme", themeName, "texture"); //去自己主題尋找貼圖
                string themeCommonDir = Path.Combine(objDir, "..", "..", "theme", "common", "texture"); //最後去theme\common\texture
                string themeDir2 = Path.Combine(objDir, "..", "..", "theme_", themeName, "texture"); //去自己主題尋找貼圖
                string themeCommonDir2 = Path.Combine(objDir, "..", "..", "theme_", "common", "texture"); //最後去theme\common\texture
                string theme = Path.Combine(objDir, "..", "..", "theme_"); //還有高手兜底
                string ad = Path.Combine(objDir, "..", "..", "zeta_"); //最終廣告牌貼圖
                string stuff = Path.Combine(objDir, "..", "..", "stuff");//動畫模型的貼圖
                string item = Path.Combine(objDir, "..", "common");
                var oldDir = Path.Combine(objDir, "..", "..","..","..", "DataRaw");//舊版貼圖目錄
                string foundPath = null;

                foreach (var dir in new[] { objDir, themeDir2, themeCommonDir2, theme, themeDir, themeCommonDir, ad, stuff, item, oldDir })
                {
                    if (!Directory.Exists(dir)) continue;

                    bool isRecursive = (dir == theme || dir == stuff || dir == ad || dir == oldDir); // 只有 theme,stuff、ad 遞迴搜尋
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
                                Console.WriteLine($"ERROR(Texture) {ext}: {e.Message}");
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

                //找不到則尋找上一層
                if (foundPath == null)
                    if (File.Exists(Path.Combine(Path.GetDirectoryName(Path.GetDirectoryName(_filepath)), $"{texName}.png")))
                        foundPath = Path.Combine(Path.GetDirectoryName(Path.GetDirectoryName(_filepath)), $"{texName}.png");

                //face材質名處理
                if (foundPath == null)
                    if (File.Exists($"{Path.GetDirectoryName(_filepath)}\\f00.png"))
                        foundPath = $"{Path.GetDirectoryName(_filepath)}\\f00.png";

                if (foundPath == null)
                {
                    //Console.WriteLine($"[警告] 貼圖 {texName} 不存在");
                    if (!FileNotFoundList.Contains(texName)) FileNotFoundList.Add($"{partObj.Name}:{texName}");
                    foundPath = $"{texName}.png";
                }

                var matName = "";
                if (partObj.Properties.TryGetValue("TextureID", out string id))
                    matName = $"{partObj.Name}_{id}_mat";
                else
                    matName = $"{partObj.Name}_mat";

                var mat = new PhongMaterial { Name = matName };
                var diffuse = new Texture(texName) { FileName = foundPath };

                if (partObj.Properties.TryGetValue("TextureMode", out string TextureMode))
                {
                    var TextureModeID = TextureMode.Split('/');
                    diffuse.WrapModeU = (WrapMode)int.Parse(TextureModeID[0]);
                    diffuse.WrapModeV = (WrapMode)int.Parse(TextureModeID[1]);
                }

                mat.SetTexture("DiffuseColor", diffuse);
                if (partObj?.Alpha?.UseAlpha == true && partObj?.Alpha?.AlphaRef == 0)
                    mat.SetTexture("TransparentColor", diffuse);
                node.Material = mat;

            }
            else
            {
                //如果沒有TextureName
                if (Path.GetFileNameWithoutExtension(_filepath) == "model" && partObj.Vertices.Count != 0)
                {
                    var mat = new PhongMaterial { Name = $"{partObj.Name}_mat" };
                    if (partObj.Name == "face")
                        mat.SetTexture("DiffuseColor", new Texture { FileName = $"{Path.GetDirectoryName(_filepath)}\\f00_1.png" });
                    else
                        mat.SetTexture("DiffuseColor", new Texture { FileName = $"{Path.GetDirectoryName(_filepath)}\\1.png" });
                    node.Material = mat;
                }
                else if (_filepath.Contains("airMobile") && partObj.Vertices.Count != 0)
                {
                    var mat = new PhongMaterial { Name = $"{partObj.Name}_mat" };
                    mat.SetTexture("DiffuseColor", new Texture { FileName = $"{_filepath.Replace(".1s", "_1.png")}" });
                    node.Material = mat;
                }
                else
                {
                    //Console.WriteLine();
                }
            }

            // 递归子节点
            foreach (var child in partObj.Child)
                ExportPartObjToNode(scene, node, child, localMatrix);
        }
        static Vector3 GetObjCenter(_1S2Obj.PartObj partObj)
        {
            float minX = float.MaxValue;
            float minY = float.MaxValue;
            float minZ = float.MaxValue;

            float maxX = float.MinValue;
            float maxY = float.MinValue;
            float maxZ = float.MinValue;

            foreach (var v in partObj.Vertices)
            {
                if (v[0] < minX) minX = v[0];
                if (v[1] < minY) minY = v[1];
                if (v[2] < minZ) minZ = v[2];

                if (v[0] > maxX) maxX = v[0];
                if (v[1] > maxY) maxY = v[1];
                if (v[2] > maxZ) maxZ = v[2];
            }

            float centerX = (minX + maxX) * 0.5f;
            float centerY = (minY + maxY) * 0.5f;
            float centerZ = (minZ + maxZ) * 0.5f;
            return new Vector3(centerX, centerY, centerZ);
        }
        static bool IsOrthogonal(_1S2Obj.Vector3[] basis, float epsilon = 1e-4f)
        {
            float d01 = Math.Abs(_1S2Obj.Vector3.Dot(basis[0], basis[1]));
            float d02 = Math.Abs(_1S2Obj.Vector3.Dot(basis[0], basis[2]));
            float d12 = Math.Abs(_1S2Obj.Vector3.Dot(basis[1], basis[2]));

            return d01 < epsilon && d02 < epsilon && d12 < epsilon;
        }
        public static void BakePartObjRecursive(_1S2Obj.PartObj obj, TransformStack parentTransform)
        {
            // 累积 transform
            TransformStack currentTransform = TransformStack.Combine(parentTransform, obj);
            // bake 当前节点 mesh
            for (int i = 0; i < obj.Vertices.Count; i++)
                obj.Vertices[i] = currentTransform.ApplyToVertex(obj.Vertices[i]);

            // transform 清零
            obj.Coord = new float[] { 0, 0, 0 };
            obj.Scale = new float[] { 1, 1, 1 };
            obj.ScaleBase = new _1S2Obj.Vector3[]
            {
                new _1S2Obj.Vector3(1,0,0),
                new _1S2Obj.Vector3(0,1,0),
                new _1S2Obj.Vector3(0,0,1)
            };
            obj.keyframeDataList = new List<_1S2Obj.KeyframeDataItem>();

            // 递归子节点
            foreach (var child in obj.Child)
                BakePartObjRecursive(child, currentTransform);
        }
        private static void AddAnimation(_1S2Obj.PartObj partObj, Node node ,Scene scene)
        {
            //動畫
            if (partObj.keyframeDataList.Count > 0)
            {
                // --- 平移动画 ---
                var PositionList = partObj.keyframeDataList.Where(item => item.Type.Contains("PRSTontrollerPosition")).ToList();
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

                // --- 歐拉角旋轉动画 ---
                var AngleAxisList = partObj.keyframeDataList.Where(item => item.Type.Contains("PRSTontrollerAngleAxis")).ToList();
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

                // ---四元數旋轉动画 ---
                var AngleQuaternion = partObj.keyframeDataList.Where(item => item.Type.Contains("PRSTontrollerAngleQuaternion")).ToList();
                if (AngleQuaternion.Count >= 2)
                {
                    var rxSeq = new KeyframeSequence();
                    var rySeq = new KeyframeSequence();
                    var rzSeq = new KeyframeSequence();

                    var rProp = node.Transform.FindProperty("EulerAngles");
                    var bindR = new BindPoint(scene, rProp);

                    Vector3 lastEuler = Vector3.Zero; // 记录上一帧角度，初始为0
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
                        if (!m.Decompose(out _, out _, out Quaternion r))
                            continue;

                        Vector3 euler = r.EulerAngles(); // X=Pitch, Y=Yaw, Z=Roll（弧度）
                        //rxSeq.Add(currentTime, (float)euler.X * 180f / (float)Math.PI, Interpolation.Linear);
                        //rySeq.Add(currentTime, (float)euler.Y * 180f / (float)Math.PI, Interpolation.Linear);
                        //rzSeq.Add(currentTime, (float)euler.Z * 180f / (float)Math.PI, Interpolation.Linear);

                        // 转为度数
                        float ex = (float)(euler.X * 180.0 / Math.PI);
                        float ey = (float)(euler.Y * 180.0 / Math.PI);
                        float ez = (float)(euler.Z * 180.0 / Math.PI);

                        // 角度 unwrap，避免突然跳变（-180~180 之间连续）
                        ex = UnwrapAngle(ex, (float)lastEuler.X);
                        ey = UnwrapAngle(ey, (float)lastEuler.Y);
                        ez = UnwrapAngle(ez, (float)lastEuler.Z);

                        // 记录当前角度
                        lastEuler = new Vector3(ex, ey, ez);

                        // 添加关键帧
                        rxSeq.Add(currentTime, ex, Interpolation.Linear);
                        rySeq.Add(currentTime, ey, Interpolation.Linear);
                        rzSeq.Add(currentTime, ez, Interpolation.Linear);
                    }
                    float UnwrapAngle(float angle, float lastAngle)
                    {
                        while (angle - lastAngle > 180f) angle -= 360f;
                        while (angle - lastAngle < -180f) angle += 360f;
                        return angle;
                    }
                    bindR.BindKeyframeSequence("X", rxSeq);
                    bindR.BindKeyframeSequence("Y", rySeq);
                    bindR.BindKeyframeSequence("Z", rzSeq);
                }

                // --- 縮放动画 ---
                var ScaleList = partObj.keyframeDataList.Where(item => item.Type.Contains("PRSTontrollerScale")).ToList();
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
        }

        private static void testfbx()
        {
            Scene scene = new Scene();
            Node root = scene.RootNode.CreateChildNode("Root");
            var box = new Box().ToMesh();
            Node boxNode = root.CreateChildNode("Box", box);
            root.AddChildNode(boxNode);
            scene.Save(@"C:\Users\Administrator\Desktop\1\testfbx.fbx");
            Console.ReadLine();
        }
        public Dictionary<string, string> ToExtraMap(_1S2Obj.PropertyNode bml)
        {
            string prefix = "$";
            var map = new Dictionary<string, string>();

            if (!string.IsNullOrEmpty(bml.Name))
                map.Add(prefix + ".name", bml.Name);

            if (!string.IsNullOrEmpty(bml.Value))
                map.Add(prefix + ".value", bml.Value);

            if (bml.Attributes != null)
                foreach (var kvp in bml.Attributes)
                    map.Add(prefix + "." + kvp.Key, kvp.Value);

            if (bml.Children != null && bml.Children.Count > 0)
            {
                for (int i = 0; i < bml.Children.Count; i++)
                {
                    _1S2Obj.PropertyNode childNode = bml.Children[i];
                    var childMap = ToExtraMap(childNode); // 假设这个方法能处理单个 PropertyNode

                    foreach (var entry in childMap)
                    {
                        string newKey = prefix + "[" + i + "]" + entry.Key.Substring(1);
                        map.Add(newKey, entry.Value);
                    }
                }
            }

            return map;
        }
        static void AddBoneHierarchy(_1S2Obj.PartObj partObj, Node parentNode, Scene scene, Dictionary<int, Bone> boneDict, SkinDeformer skin)
        {
            Node bodyNode = new Node(partObj.Name);
            //Matrix4 localMatrix = partObj.GetLocalMatrix();
            //localMatrix.Decompose(out _, out Vector3 scaling, out Quaternion rotation);
            //Vector3 eulerAnglesInRadians = rotation.EulerAngles();
            //double rx_deg = eulerAnglesInRadians.X * 180.0 / Math.PI;
            //double ry_deg = eulerAnglesInRadians.Y * 180.0 / Math.PI;
            //double rz_deg = eulerAnglesInRadians.Z * 180.0 / Math.PI;
            //bodyNode.Transform.SetEulerAngles(rx_deg, ry_deg, rz_deg);
            //bodyNode.Transform.SetScale(scaling.X, scaling.Y, scaling.Z);
            //bodyNode.Transform.SetTranslation(partObj.Coord[0], partObj.Coord[1], partObj.Coord[2]);
            bodyNode.Transform.TransformMatrix = partObj.GetLocalMatrix(); //矩陣負縮放還沒修

            // 添加到父节点
            parentNode.AddChildNode(bodyNode);

            // 创建骨骼并记录
            Bone bone = new Bone();
            bone.Node = bodyNode;
            bone.Transform = partObj.BindPoseMatrix;

            skin.Bones.Add(bone);
            int index = boneDict.Count; // 当前 index
            boneDict.Add(index, bone);
            AddAnimation(partObj, bodyNode, scene); //應用動畫

            // 递归处理子骨骼
            foreach (var child in partObj.Child)
                AddBoneHierarchy(child, bodyNode, scene, boneDict, skin);
        }
    }
}
