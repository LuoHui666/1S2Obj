using Aspose.ThreeD.Entities;
using Aspose.ThreeD.Render;
using Aspose.ThreeD.Utilities;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using static _1S2Obj.PartObj;

namespace _1S2Obj
{
    public class Import1S
    {
        public static Dictionary<int, (string, string)> CopyList = new Dictionary<int, (string, string)>(); //BB47
        public static Dictionary<int, (string, string)> CopyChildList = new Dictionary<int, (string, string)>(); //BB27
        public static Dictionary<int, (List<float[]> Vertices, List<float[]> Normals, List<float[]> Uvs, List<int[]> Indices)> ModelList = new Dictionary<int, (List<float[]>, List<float[]>, List<float[]>, List<int[]>)>();
        public static int id = 0;
        public static StringBuilder _sb = new StringBuilder();
        static string[] CharAniTable = new string[]
        {
            "0_CharAni",
            "1_Root",
            "2_Hips",
            "3_Spine",
            "4_Spine1",
            "5_Head",
            "6_LeftShoulder",
            "7_LeftArm",
            "8_LeftForeArm",
            "9_LeftHand",
            "10_LeftFinger",
            "11_RightShoulder",
            "12_RightArm",
            "13_RightForeArm",
            "14_RightHand",
            "15_RightFinger",
            "16_LeftUpLeg",
            "17_LeftLeg",
            "18_LeftFoot",
            "19_LeftToe",
            "20_RightUpLeg",
            "21_RightLeg",
            "22_RightFoot",
            "23_RightToe",
            "24_??",   // Bone_?
            "25_??",   // Bone_?
            "26_Tail01",   // Bone_?
            "27_Tail02",   // Bone_?
            "28_Tail03",   // Bone_?
            "29_Tail04",   // Bone_?
        };
        public static void Main(string[] args)
        {
            Console.Title = "1S to Obj By LuoHui v1.4.0";
            Console.OutputEncoding = Encoding.UTF8;

            //string[] other = { "Relement", "ReBillboard", "ReTriList", "ReTriStrip", "ReCamera", "ReParticleEmitter", "ReToonRigid", "ReToonSkinned", "ReAura", "ReEnchant" };
            //PrintAdler32Results(other);
            //string[] Tontrolle = { "FloatTontroller", "ColorTontroller", "PRSTontroller", "VisTontroller", "MorphTontroller", "IntTontroller", "ParticleTontrolle", "TontrollerGroup" };
            //PrintAdler32Results(Tontrolle);
            //string[] Property = { "AlphaProperty", "BackFaceProperty", "FogProperty", "MtlProperty", "TexProperty", "ToonProperty", "ZBufProperty", "WireProperty" };
            //PrintAdler32Results(Property);
            //string[] TrackObject = { "TrackObject", "ToDummy", "ToBlackPlane", "ToMesh", "ToEventMesh", "ToRoad", "ToMinimap", "ToItemCube", "ToLucci", "ToMovableObject", "TrackContainer" };
            //PrintAdler32Results(TrackObject);
            //string[] test = { "GaugeContainer", "Container", "ReBoss", "ReLampFlare", "ReBalloon", "RePet2", "ReKart", "ReCharacter", "ToLucci", "ToMovableObject", "TrackContainer" };
            //PrintAdler32Results(test);
            //string[] test2 = { "ReCameraman", "ToActionCamera", "ToEventMesh", "ToRailZone" };
            //PrintAdler32Results(test2);
            /*
            ReAirMobile = 2B 04 20 18
            ToItemCubeEx = 8E 04 5A 1D
            ToActionCamera = 6A 05 DA 27
            ToRailZone = E7 03 EE 14
            ToSoundDummy = D8 04 9E 1E
            ReSimpleShadow = 87 05 58 28
            ChromeProperty = C3 05 91 29
            GlossyProperty = E6 05 F5 2A
            NtTexProperty = 58 05 DF 23
            PropertyCache = 39 05 DD 24
            RenderProperty = C5 05 B8 29
            ShaderProperty = BC 05 51 29
            ShadowProperty = CB 05 E2 29
            ToonFloatProperty = FB 06 FD 3C
            ReCameraman = 3C 04 69 18
            ToActionCamera = 6A 05 DA 27
            ToEventMesh = 52 04 5B 19
            ToRailZone = E7 03 EE 14
            */
            //3dmax腳本命令
            //newPoint = point pos:[-0.7400464,-0.06691573,-1.399701E-07]
            /*下雨
             * - attributes:
                rainVolume: '1.0'
                uvRect: 0 0 64 64
              name: LightningEffect
             * */


            string filepath = "", SavePath = "";
            if (args.Length > 0)
            {
                filepath = args[0];
                SavePath = args[1];
            }
            else
            {
                filepath = @"C:\Users\Administrator\Desktop\kart2\DataRaw\track_\village_R022\track.1s";
                filepath = @"C:\Users\Administrator\Desktop\kart2\DataRaw\track_\pirate_R05\track.1s"; //bug
                filepath = @"C:\Users\Administrator\Desktop\kart2\DataRaw\track_\korea_R02\track.1s";
                filepath = @"C:\Users\Administrator\Desktop\kart2\DataRaw\track_\northeu_R01\track.1s";
                filepath = @"C:\Users\Administrator\Desktop\AirRider\DataRaw\track\sky\고속터널\track.1s";
                filepath = @"C:\Users\Administrator\Desktop\AirRider\DataRaw\airMobile\ellaE2_ip\0\default.1s";
                //filepath = @"C:\Users\Administrator\Desktop\1\test.1s";
                //filepath = @"C:\Users\Administrator\Desktop\1\test2.1s";
                //filepath = @"C:\Users\Administrator\Desktop\kart2\DataRaw\effect\enchant\enchant.1s";
                //filepath = @"C:\Users\Administrator\Desktop\kart2\DataRaw\kart_\whiteKnight1\model.1s";
                //filepath = @"C:\Users\Administrator\Desktop\kart2\DataRaw\kart_\cottonX\model.1s";
                //filepath = @"C:\Users\Administrator\Desktop\kart2\DataRaw\boss\titanLoader\02\body\model.1s";
                //filepath = @"C:\Users\Administrator\Desktop\kart2\DataRaw\character\dizni - 副本\model.1s";
                //filepath = @"C:\Users\Administrator\Desktop\kart2\DataRaw\character\dao\model.1s";
                //filepath = @"C:\Users\Administrator\Desktop\kart2\DataRaw\flyingPet\pinkCandy\model.1s";
                //filepath = @"C:\Users\Administrator\Desktop\kart2\DataRaw\flyingPet\flyingDevil\model.1s";
                //filepath = @"C:\Users\Administrator\Desktop\kart2\DataRaw\pet\pig1\model.1s";
                //filepath = @"C:\Users\Administrator\Desktop\kart2\DataRaw\effect\enchant\에띠의칩셋_강화3~4단계.1s";
                //filepath = @"C:\Users\Administrator\Desktop\kart2\DataRaw\item\angel\fired01.1s";
                //filepath = @"C:\Users\Administrator\Desktop\kart2\DataRaw\stuff\headBand\3주년밴드_0.1s";
                //filepath = @"C:\Users\Administrator\Desktop\kart2\DataRaw\stuff/lottery/보급상자.1s";
                //filepath = @"C:\Users\Administrator\Desktop\kart2\DataRaw\kart_\dummyBox\model.jfp";
                SavePath = @"C:\Users\Administrator\Desktop\1\";
            }

            if (string.IsNullOrEmpty(filepath) || !File.Exists(filepath))
            {
                Console.WriteLine("请提供有效的文件路径作为参数");
                Console.ReadLine();
            }

            //var partObj2 = ReadJfp(filepath);
            var partObj = Read1S(filepath);
            //繼承部分屬性
            InheritedAttributes(partObj);
            void InheritedAttributes(PartObj node)
            {
                if (node == null)
                    return;

                node.Properties.TryGetValue("TextureName", out var texName);
                node.Properties.TryGetValue("TextureID", out var texID);

                bool hasMaterial = texName != null && texID != null;

                foreach (var child in node.Child)
                {
                    if (child.Properties == null)
                        child.Properties = new Dictionary<string, string>();
                    // 如果父节点有材质
                    if (hasMaterial)
                    {
                        bool childHasTexName = child.Properties.ContainsKey("TextureName");
                        bool childHasTexID = child.Properties.ContainsKey("TextureID");

                        // 子节点缺失才继承
                        if (!childHasTexName && !childHasTexID)
                        {
                            child.Properties["TextureName"] = texName;
                            child.Properties["TextureID"] = texID;
                        }
                        //名字空也繼承
                        if (child.Name == "")
                            child.Name = node.Name;
                    }
                    InheritedAttributes(child);
                }
            }
            //輸出3dmax腳本
            if (partObj.GetMaxTimeRecursive() > 0)
            {
                _sb.Insert(0, $"animationRange = interval 0f {(int)Math.Round((float)partObj.GetMaxTimeRecursive() / 1000 * 30, MidpointRounding.AwayFromZero)}f\r\n");
                foreach (var mainObj in partObj.Child)
                    ProcessVisRecursive(mainObj);
                void ProcessVisRecursive(PartObj node)
                {
                    var sb = new StringBuilder();
                    if (node == null)
                        return;

                    // VisTontrollerUV動畫
                    var visList = node.keyframeDataList?.Where(x => x.Type == "VisTontroller").ToList();
                    if (visList != null && visList.Count > 0 && node.Child.Count > 0)
                    {
                        foreach (var child in node.Child)
                        {
                            child.Properties.TryGetValue("TextureID", out var TexID);
                            sb.AppendLine($"meditMaterials[1] = sceneMaterials[\"{child.Name}_{TexID}_mat\"]\r\nset animate on");
                            sb.AppendLine("meditMaterials[1].opacity.controller = Linear_Float()");
                            foreach (var vis in visList)
                            {
                                int frame = (int)Math.Round(
                                    vis.Time / 1000f * 30f,
                                    MidpointRounding.AwayFromZero);

                                sb.AppendLine($"sliderTime = {frame}f;meditMaterials[1].opacity = {vis.Value1 * 100};");
                            }
                            sb.AppendLine("set animate off");
                            //Console.WriteLine($"---- 3dmax 腳本動畫 -----\r\n{sb}");
                            _sb.AppendLine(sb.ToString());
                        }
                    }
                    // PrsTontrollerUV動畫
                    if (node.keyframeDataList.Count > 1 && node.Vertices.Count != 0)
                    {
                        node.Properties.TryGetValue("TextureID", out var TexID);
                        sb.AppendLine($"meditMaterials[1] = sceneMaterials[\"{node.Name}_{TexID}_mat\"]\r\nset animate on");
                        //分類
                        Dictionary<string, List<KeyframeDataItem>> groupedByKeyType = node.keyframeDataList
                            .GroupBy(item => item.Type) // 以 item.Type 作為分組鍵
                            .ToDictionary(group => group.Key, group => group.ToList()); // 轉換為 Dictionary
                        foreach (var keyframeGroup in groupedByKeyType)
                        {
                            if (keyframeGroup.Value.Count > 1)
                            {
                                sb.AppendLine($"meditMaterials[1].{keyframeGroup.Key}.controller = {(keyframeGroup.Value[1].Value6 == 3 ? "Bezier" : "Linear")}_Float()");
                                if (keyframeGroup.Value[0].ToString() != keyframeGroup.Value[1].ToString())
                                    foreach (var keyframe in keyframeGroup.Value)
                                        sb.AppendLine($"sliderTime = {(int)Math.Round((float)keyframe.Time / 1000 * 30, MidpointRounding.AwayFromZero)}f;meditMaterials[1].{keyframe.Type} = {keyframe.Value1};");
                                else
                                    sb.AppendLine($"sliderTime = {(int)Math.Round((float)keyframeGroup.Value[0].Time / 1000 * 30, MidpointRounding.AwayFromZero)}f;meditMaterials[1].{keyframeGroup.Value[0].Type} = {keyframeGroup.Value[0].Value1};");
                            }

                        }
                        sb.AppendLine($"set animate off");
                        //Console.WriteLine($"---- 3dmax 腳本動畫 -----\r\n{sb.ToString()}");
                        _sb.AppendLine(sb.ToString());
                    }

                    // 递归处理子节点
                    foreach (var child in node.Child)
                        ProcessVisRecursive(child);
                }
                Console.WriteLine("\r\n" + _sb.ToString());
                partObj.Properties.Add("maxscript", _sb.ToString());
            }

            _1S2Fbx.FbxExporter.ExportToFbx(partObj, Path.Combine(SavePath, $"{Path.GetFileName(Path.GetDirectoryName(filepath))}_{Path.GetFileNameWithoutExtension(filepath)}.fbx"), filepath);
            Console.ReadLine();

            //打印樹
            if (true)
            {
                Console.WriteLine($"--------PrintTree--------");
                ObjPrinter.PrintObjTree(partObj.Child);
                Console.ReadLine();
            }
            foreach (var obj in partObj.Child)
                OBJExporter.ExportEachChildObj(obj, SavePath, Path.GetFileNameWithoutExtension(filepath), filepath);
            Console.WriteLine($"OBJ: 导出完成！{SavePath}");

            string saveName = "1merge";
            OBJExporter.MergeExportedObjs(SavePath, Path.Combine(SavePath, $"{saveName}.mtl"), saveName, 1);
        }

        // 給dll用的
        public static PartObj Convert1SToObj(string filepath)
        {
            Console.OutputEncoding = Encoding.UTF8;
            var partObj = Read1S(filepath);
            return partObj;
        }
        private static PartObj ReadJfp(string filepath)
        {
            Console.WriteLine($"------------ {filepath} ------------");
            var partObj = new PartObj();
            partObj.Name = "ObjByLuoHui";
            using (FileStream fs = new FileStream(filepath, FileMode.Open, FileAccess.Read, FileShare.Read))
            using (BinaryReader f = new BinaryReader(fs))
            {
                //4A 46 50 30 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00
                f.ReadBytes(0x40);
                var count = f.ReadInt32();
                for (int i = 0; i < count; i++)
                {
                    var obj = new PartObj { Name = $"obj_{i}"};
                    var aa = f.ReadBytes(0x4);
                    Console.WriteLine(BitConverter.ToString(aa));

                    Vector3 scaleX = new Vector3(f.ReadSingle(), f.ReadSingle(), f.ReadSingle());
                    Vector3 scaleY = new Vector3(f.ReadSingle(), f.ReadSingle(), f.ReadSingle());
                    Vector3 scaleZ = new Vector3(f.ReadSingle(), f.ReadSingle(), f.ReadSingle());
                    obj.ScaleBase = new Vector3[] { scaleX, scaleY, scaleZ };
                    obj.Coord = new float[] { f.ReadSingle(), f.ReadSingle(), f.ReadSingle() };
                    var scale = f.ReadSingle();
                    var u1 = f.ReadSingle();
                    var u2 = f.ReadSingle();
                    var u3 = f.ReadSingle();
                    var u4 = f.ReadSingle();

                    //直接頂點
                    List<float[]> vertices = new List<float[]>();
                    for (int j = 0; j < 102; j++)
                        vertices.Add(new float[] { f.ReadSingle(), f.ReadSingle(), f.ReadSingle() });
                }
            }
            return partObj;
        }
        public static PartObj Read1S(string filepath, bool IncludeSkydome = false)
        {
            Console.WriteLine($"------------ {filepath} ------------");
            var partObj = new PartObj();
            partObj.Name = "ObjByLuoHui";

            if (!File.Exists(filepath))
            {
                Console.WriteLine($"File not found: {filepath}");
                Console.ReadLine();
            }
            using (FileStream fs = new FileStream(filepath, FileMode.Open, FileAccess.Read, FileShare.Read))
            using (BinaryReader f = new BinaryReader(fs))
            {
                List<PartObj> objs = new List<PartObj>();
                if (Path.GetFileNameWithoutExtension(filepath).Contains("track"))
                {
                    var Container = AA47Select(f, "", new PartObj());
                    //track.xml 存在TrackContainer處理
                    /*
                     * <track filename='track'>
                            <warp
                                inType='fairy'
                                outType='fairy' outTime='1500' outFovAdjust='true' outFovBase='1500.0'/>
                            <rainEffect
                                enable='true'
                                onStart='false'/>
                        </track>
                     * */

                    var maxscript = "";
                    var TrackBml = $"{Path.GetDirectoryName(filepath)}\\track.bml";
                    if (File.Exists(TrackBml))
                        maxscript += $"{PrintPropertyTree(ParseProperty(new BinaryReader(new FileStream(TrackBml, FileMode.Open, FileAccess.Read, FileShare.Read))))}\r\n";

                    var TrackXml = $"{Path.GetDirectoryName(filepath)}\\track.xml";
                    if (File.Exists(TrackXml))
                        maxscript += $"{File.ReadAllText(TrackXml, Encoding.Unicode)}\r\n";

                    if (maxscript != "")
                        Container.Properties.Add("maxscript", maxscript);

                    objs.Add(Container);
                    if (f.BaseStream.Position < f.BaseStream.Length)
                    {
                        var 功能區數量 = f.ReadInt32();
                        for (int i = 0; i < 功能區數量; i++)
                        {
                            Console.WriteLine($"功能區 {i + 1}/{功能區數量}");
                            var 功能對象 = AA47Select(f, "", new PartObj());
                            objs.Add(功能對象);

                            //功能區包含 Relement的數量不能算在內?
                            if (功能對象.Properties.TryGetValue("RelementID", out string type))
                                功能區數量++;
                        }
                    }
                    partObj.Child = objs;
                }
                else if (Path.GetFileNameWithoutExtension(filepath).Contains("model"))
                {
                    //嵌入所有動畫
                    var mergeAni = new PartObj { Name = "mergeAni" };
                    //string[] AniPath = Enumerable.Range(0, 54)
                    //    .Select(i =>
                    //    {
                    //        var fileName = $"f{i:D2}.1s";
                    //        var path1 = Path.Combine(Path.GetDirectoryName(filepath), fileName);
                    //        if (File.Exists(path1))
                    //            return path1;

                    //        var path2 = Path.Combine(Path.GetFullPath(Path.Combine(Path.GetDirectoryName(filepath), "..", "common")), fileName);
                    //        if (File.Exists(path2))
                    //            return path2;

                    //        return null; // 两边都不存在
                    //    })
                    //    .Where(p => p != null)
                    //    .ToArray();
                    //foreach (var Path in AniPath)
                    //    using (BinaryReader ff = new BinaryReader(new FileStream(Path, FileMode.Open, FileAccess.Read, FileShare.Read)))
                    //        mergeAni.Child.Add(AA47Select(ff, System.IO.Path.GetFileNameWithoutExtension(Path), new PartObj()));
                    mergeAni = MergeAnimationChildren(mergeAni.Child);

                    //讀取模型並添加動畫
                    filepath = Path.Combine(Path.GetDirectoryName(((FileStream)f.BaseStream).Name), "model.1s");
                    using (BinaryReader f2 = new BinaryReader(new FileStream(filepath, FileMode.Open, FileAccess.Read, FileShare.Read)))
                    {
                        var CopyObj = AA47Select(f2, "", new PartObj());

                        // 1. 建立動畫 lookup（同名可能有PRS+VIS）
                        Dictionary<string, List<PartObj>> aniLookup = new Dictionary<string, List<PartObj>>();
                        foreach (var aniNode in mergeAni.Child)
                        {
                            if (!aniLookup.TryGetValue(aniNode.Name, out var list))
                            {
                                list = new List<PartObj>();
                                aniLookup.Add(aniNode.Name, list);
                            }
                            list.Add(aniNode);
                        }

                        // 2. 遍歷 KartObj，把動畫複製過去
                        Stack<PartObj> stack = new Stack<PartObj>();
                        stack.Push(CopyObj);

                        while (stack.Count > 0)
                        {
                            var node = stack.Pop();

                            if (aniLookup.TryGetValue(node.Name, out var aniList))
                            {
                                node.keyframeDataList = new List<KeyframeDataItem>();
                                foreach (var ani in aniList)
                                    if (ani.keyframeDataList != null)
                                        foreach (var k in ani.keyframeDataList)
                                            node.keyframeDataList.Add(k);
                            }

                            foreach (var child in node.Child)
                                stack.Push(child);
                        }

                        //配置文件
                        var maxscript = "";
                        var CharBml = $"{Path.GetDirectoryName(filepath)}\\parameter.bml";
                        if (File.Exists(CharBml))
                            maxscript += $"{PrintPropertyTree(ParseProperty(new BinaryReader(new FileStream(CharBml, FileMode.Open, FileAccess.Read, FileShare.Read))))}\r\n";

                        var CharXml = $"{Path.GetDirectoryName(filepath)}\\param.xml";
                        if (File.Exists(CharXml))
                            maxscript += $"{File.ReadAllText(CharXml, Encoding.Unicode)}\r\n";

                        if (maxscript != "")
                            CopyObj.Properties.Add("maxscript", maxscript);

                        partObj.Child.Add(CopyObj);
                    }
                }
                else
                {
                    partObj.Child.Add(AA47Select(f, "", new PartObj()));
                    var Bml = Directory.GetFiles(Path.GetDirectoryName(filepath), "*.bml");
                    if (Bml.Length > 0)
                        partObj.Properties.Add("maxscript", PrintPropertyTree(ParseProperty(new BinaryReader(new FileStream(Bml[0], FileMode.Open, FileAccess.Read, FileShare.Read)))));

                }
            }

            if (IncludeSkydome)
                partObj.Child.Add(Read1S(filepath.Replace(Path.GetFileNameWithoutExtension(filepath) + ".1s", "skydome.1s")));

            return partObj;
        }
        private static PartObj AA47Select(BinaryReader f, string valueName = "", PartObj Mainobj = null)
        {
            //var Mainobj = new PartObj();
            byte[] flag = f.ReadBytes(6);

            //01 00 00 00 AA 47 功能區未知多餘int案例
            if (flag[2] == 0x00 && flag[3] == 0x00 && flag[4] == 0xAA && flag[5] == 0x47)
            {
                Console.WriteLine($"Track未知对象类型: {flag[0]:X2} {flag[1]:X2} {flag[2]:X2} {flag[3]:X2} {flag[4]:X2} {flag[5]:X2} at position {f.BaseStream.Position - 6}");
                f.BaseStream.Seek(-0x2, SeekOrigin.Current);
                flag = f.ReadBytes(6);
            }

            //AA 47 98 05 F9 28 TrackContainer
            if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0x98 && flag[3] == 0x05 && flag[4] == 0xF9 && flag[5] == 0x28)
            {
                id = f.ReadInt16();
                Mainobj.Properties[$"TrackContainer"] = id.ToString();
                Mainobj.Name = Encoding.Unicode.GetString(f.ReadBytes(f.ReadInt32() * 2)).Replace("\0", "");
                Console.WriteLine($"TrackContainer: {Mainobj.Name} id: {id} Pos: {f.BaseStream.Position} ");
                Mainobj.Name = "TrackContainer";
                Mainobj.Child.Add(AA47Select(f, "", Mainobj));
            }
            //AA 47 3C 03 07 0E Relement
            else if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0x3C && flag[3] == 0x03 && flag[4] == 0x07 && flag[5] == 0x0E)
            {
                PartObj obj = new PartObj();
                id = f.ReadInt16();
                Mainobj.Properties[$"RelementID"] = id.ToString();
                Console.WriteLine($"Relement: id: {id} Pos: {f.BaseStream.Position}");

                obj = StructurePRS(f);
                obj = Modelattr(f, obj);
                Mainobj = obj;
            }
            //AA 47 F8 03 FC 14 ReTriStrip
            else if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0xF8 && flag[3] == 0x03 && flag[4] == 0xFC && flag[5] == 0x14)
            {
                Console.WriteLine($"ReTriStrip: {f.BaseStream.Position}");
                Mainobj = ReadTrackMesh(f, true); //使用 strip
            }
            //AA 47 82 03 D4 10 ReTriList
            else if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0x82 && flag[3] == 0x03 && flag[4] == 0xD4 && flag[5] == 0x10)
            {
                Console.WriteLine($"ReTriList: {f.BaseStream.Position}");
                Mainobj = ReadTrackMesh(f);
            }
            //AA 47 8E 03 40 11 ToMinimap
            else if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0x8E && flag[3] == 0x03 && flag[4] == 0x40 && flag[5] == 0x11) //ToMinimap
            {
                id = f.ReadInt16();
                Mainobj.Properties[$"ToMinimapID"] = id.ToString();
                //00 00 00 00 00 00 C0 3C 44 FA 3F 1C 44 FD F0 3E 3E 00 01 00 00 00 01 00 00 04 00 00 00
                //00 00 00 00 00 38 70 3B 44 07 5C 2F 44 38 F7 48 3E 00 01 00 00 00 01 00 00 04 00 00 00
                //00 00 00 00 00 32 F6 BD 43 35 F7 72 44 89 ED 3D 3E 00 01 00 00 00 01 00 00 04 00 00 00
                //00 00 00 00 00 97 F0 1D 44 6B 2E 3A 44 21 54 14 3E 00 01 00 00 00 01 00 00 04 00 00 00
                //00 00 00 00 00 42 72 80 44 34 FC 74 44 28 9A 04 3E 00 01 00 00 00 01 00 00 04 00 00 00
                //f.ReadBytes(0x1D);
                f.ReadBytes(0x5);

                //小地圖中心 偏移到遊戲地圖中心
                var x = f.ReadSingle(); //x
                var y = f.ReadSingle(); //y
                var Scale = f.ReadSingle(); // 縮放比
                Console.WriteLine($"ToMinimap: {x}/{y}/{Scale} id: {id} Pos: {f.BaseStream.Position} ");

                //計算原尺寸的中心
                float halfSize = 256.0f / Scale * 0.5f;

                // 先定義局部空間頂點（中心在 0,0）
                var localVertices = new List<float[]>
                {
                    new float[] { -halfSize, -halfSize, 0 },
                    new float[] {  halfSize, -halfSize, 0 },
                    new float[] {  halfSize,  halfSize, 0 },
                    new float[] { -halfSize,  halfSize, 0 }
                };

                // 平移到世界位置 (x, y)
                var vertices = new List<float[]>();
                foreach (var v in localVertices)
                {
                    vertices.Add(new float[] { v[0], v[1], v[2] });
                }

                // 對應 UV（假設完整貼圖 [0,1]）
                var uvs = new List<float[]>
                {
                    new float[] { 0, 0 }, // 左下
                    new float[] { 1, 0 }, // 右下
                    new float[] { 1, 1 }, // 右上
                    new float[] { 0, 1 }  // 左上
                };

                // ✅ 這裡直接存 1-based 索引（OBJ 格式）
                var indices = new List<int[]>
                {
                    new int[] { 1, 2, 3 }, // 第一個三角形（對應 v1, v2, v3）
                    new int[] { 1, 3, 4 }  // 第二個三角形（對應 v1, v3, v4）
                };

                var uvIndices = new List<int[]>
                {
                    new int[] { 0, 1, 2 },
                    new int[] { 0, 2, 3 }
                };

                //var normals = new List<float[]>
                //{
                //    new float[] { 0, 0, 1 },
                //    new float[] { 0, 0, 1 }
                //};

                //// 法線索引也用 1-based（只有一個法線，所以全是 1）
                //var normalIndices = new List<int>
                //{
                //    1, 1
                //};

                // 建立 PartObj
                var obj = new PartObj
                {
                    Name = $"xt_minimap",
                    Vertices = vertices,
                    Uvs = uvs,
                    Indices = indices,
                    Uvindices = uvIndices,
                    //Tangent = normals,
                    //Normalindice = normalIndices,
                    Coord = new float[] { x, y, 0 },
                };
                Mainobj = obj;
                Mainobj.Properties.Add("TextureName", "xt_minimap");
                Mainobj.Properties.Add("ID", id.ToString());
                Mainobj.Properties.Add("type", "ToMinimap");
                //00 01 00 00 00 01 00 00 04 00 00 00
                f.ReadBytes(0xC);
            }
            //AA 47 49 02 DE 07 ToRoad
            else if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0x49 && flag[3] == 0x02 && flag[4] == 0xDE && flag[5] == 0x07) //起點終點檢查點復活點 start / end / rail
            {
                //輸出起點復活點 obj
                id = f.ReadInt16();
                Mainobj.Properties[$"ToRoad"] = id.ToString();
                Mainobj.Name = Encoding.Unicode.GetString(f.ReadBytes(f.ReadInt32() * 2)).Replace("\0", "") + "_CheckPoint"; //RoadObj01
                string TypeName = "";
                PartObj lineObj = new PartObj();
                lineObj.Name = $"{Mainobj.Name}_TrackLine";
                Console.WriteLine($"ToRoad: {Mainobj.Name} id: {id} Pos: {f.BaseStream.Position} ");

                //f.ReadBoolean();
                //f.ReadBoolean(); //有傳送的時候是true
                Console.WriteLine($"ToRoad: {f.ReadBoolean()} {f.ReadBoolean()}");

                var count1 = f.ReadInt32();
                for (int j = 0; j < count1; j++)
                {
                    var obj = new PartObj();
                    List<float[]> vertices = new List<float[]>();
                    List<int[]> faces = new List<int[]>();

                    TypeName = Encoding.Unicode.GetString(f.ReadBytes(f.ReadInt32() * 2)).Replace("\0", ""); //end2 / ed02 / st02
                    if (TypeName == "") TypeName = j.ToString();
                    var PointZoneCountV = f.ReadInt32();
                    for (int l = 0; l < PointZoneCountV; l++)
                    {
                        //復活點起點區域的頂點座標
                        var x = f.ReadSingle();
                        var y = f.ReadSingle();
                        var z = f.ReadSingle();
                        vertices.Add(new float[] { x, y, z });
                        //Console.WriteLine($"\"{TypeName}\" = v {x} {y} {z}");
                    }

                    //02 00 00 00 00 00 01 00 03 00 00 00 03 00 02 00 00 00 00 00 00 00 00 00 02 00 00 00
                    //02 00 00 00 00 00 01 00 03 00 00 00 03 00 02 00 00 00 00 00 02 00 00 00 04 00 06 00 07 00 04 00 07 00 05 00
                    //02 00 00 00 00 00 01 00 03 00 00 00 03 00 02 00 00 00 00 00 04 00 00 00 04 00 06 00 07 00 04 00 07 00 05 00 08 00 0A 00 0B 00 08 00 0B 00 09 00
                    f.ReadBytes(0x10);
                    string EventName = Encoding.Unicode.GetString(f.ReadBytes(f.ReadInt32() * 2)).Replace("\0", ""); //event:devil / slowRight / slow / 機關
                    //face索引數量
                    var PointZoneCountF = f.ReadInt32();
                    if (PointZoneCountF != 0)
                    {
                        ushort[] indices = new ushort[PointZoneCountF * 3];
                        for (int m = 0; m < PointZoneCountF * 3; m++)
                            indices[m] = (ushort)(f.ReadUInt16() + 1);

                        // Triangle List 模式
                        for (int m = 0; m < indices.Length; m += 3)
                        {
                            ushort a = indices[m];
                            ushort b = indices[m + 1];
                            ushort c = indices[m + 2];

                            if (a != b && b != c && a != c) // 避免退化
                                faces.Add(new int[] { a, b, c });
                        }
                    }
                    else
                    {
                        faces.Add(new int[] { 1, 2, 3 });
                        faces.Add(new int[] { 2, 4, 3 });
                    }

                    Console.WriteLine($"檢查點: {obj.Name} => \"{TypeName}\" 機關: \"{EventName}\" id: {id} Value: {count1} Pos: {f.BaseStream.Position}");
                    var count3 = f.ReadInt32();
                    for (int m = 0; m < count3; m++)
                    {
                        //00 40 83 44 00 A0 8C 44 00 00 70 43 00 00 80 3F 28 19 C9 36 A2 90 4A B6 A2 90 4A 36 45 51 11 2D 00 00 80 3F
                        //F1 20 A3 43 00 01 16 43 F6 28 51 42 2B 51 64 3F 78 94 E7 3E 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F
                        //13 E0 A3 43 E4 C2 16 43 F6 28 51 42 2A 4E 64 3F 52 A0 E7 3E 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F
                        //f.ReadBytes(0x24); 
                        var LineX = f.ReadSingle();
                        var LineY = f.ReadSingle();
                        var LineZ = f.ReadSingle();
                        lineObj.Vertices.Add(new float[] { LineX, LineY, LineZ });

                        Vector3 bx = new Vector3(f.ReadSingle(), f.ReadSingle(), f.ReadSingle());
                        Vector3 by = new Vector3(f.ReadSingle(), f.ReadSingle(), f.ReadSingle());
                        Vector3 bz = Vector3.Cross(bx, by);   // Forward vector
                        double yaw = Math.Atan2(bz.Y, bz.X) * 180.0 / Math.PI;

                        Console.WriteLine($"Track Line Point:{m}: x:{LineX} y:{LineY} z:{LineZ} Yaw:{yaw:F6}°");
                    }
                    //檢查點模型
                    obj.Name = $"{Mainobj.Name}_{TypeName}";
                    if (EventName != "") obj.Name += $"_{EventName}";
                    obj.Vertices = vertices;
                    obj.Indices = faces;
                    obj.Properties.Add("TextureName", "elf_water06"); //手動選個材質方便看
                    Mainobj.Child.Add(obj);
                }
                Mainobj.Child.Add(lineObj);

            }
            //AA 47 CF 02 A8 0A ToDummy
            else if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0xCF && flag[3] == 0x02 && flag[4] == 0xA8 && flag[5] == 0x0A)
            {
                id = f.ReadInt16();
                Mainobj.Properties[$"ToDummyID"] = id.ToString();
                Mainobj.Name = "ToDummy_" + Encoding.Unicode.GetString(f.ReadBytes(f.ReadInt32() * 2)).Replace("\0", ""); //start
                Console.WriteLine($"ToDummy: \"{Mainobj.Name}\" id: {id} Pos: {f.BaseStream.Position}");

                if (f.ReadBoolean())
                {
                    //AA 27 / BB 27
                    var check = f.ReadBytes(0x2);
                    if (check[0] == 0xBB && check[1] == 0x27)
                    {
                        id = f.ReadInt16();
                        if (CopyChildList.TryGetValue(id, out var Copy))
                        {
                            Mainobj.Properties["ToDummyPropertyID"] = id.ToString();
                            Mainobj.Properties.Add(Copy.Item1, Copy.Item2);
                            CopyChildList[id] = (Copy.Item1, Copy.Item2);//複用也要成為模板
                            Console.WriteLine($"Copied ToDummyPropertyID: {id}");
                        }
                    }
                    else if (check[0] == 0xAA && check[1] == 0x27)
                    {
                        id = f.ReadInt16();
                        //00 00 00 00 00 00 00 00 F9 FF FF 3F FE 3F E8 BA 00 00 00 00 FE 3F E8 3A F9 FF FF 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 40 21 EE 98 44 53 B6 32 44 62 95 49 42 00 00 80 3F 00 00 80 3F 00 00 80 3F
                        var node = ParseProperty(f);
                        Console.WriteLine("ToDummy: \r\n" + PrintPropertyTree(node));
                        Mainobj.Properties["ToDummyPropertyID"] = id.ToString();
                        Mainobj.Properties["ToDummyProperty"] = PrintPropertyTree(node);
                        CopyChildList[id] = ("ToDummyProperty", PrintPropertyTree(node));//給BB 27 材質複用
                    }
                }

                //F9 FF FF 3F FE 3F E8 BA 00 00 00 00 FE 3F E8 3A F9 FF FF 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 40 21 EE 98 44 53 B6 32 44 62 95 49 42 00 00 80 3F 00 00 80 3F 00 00 80 3F
                //10 FC FF BF B6 96 B3 3C 00 00 00 00 B6 96 B3 BC 10 FC FF BF 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 40 2E D0 05 44 45 63 1F 44 CE 85 F9 41 00 00 80 3F 00 00 80 3F 00 00 80 3F
                //0A B2 1C 3D 07 D0 7F BF 00 00 00 00 07 D0 7F 3F 0A B2 1C 3D 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 46 F3 94 44 D0 8C CF 44 D5 0A FA 41 00 00 80 3F 00 00 80 3F 00 00 80 3F

                Vector3 scaleX = new Vector3(f.ReadSingle(), f.ReadSingle(), f.ReadSingle());
                Vector3 scaleY = new Vector3(f.ReadSingle(), f.ReadSingle(), f.ReadSingle());
                Vector3 scaleZ = new Vector3(f.ReadSingle(), f.ReadSingle(), f.ReadSingle());
                Mainobj.ScaleBase = new Vector3[] { scaleX, scaleY, scaleZ };
                Mainobj.Coord = new float[] { f.ReadSingle(), f.ReadSingle(), f.ReadSingle() };
                Mainobj.Scale = new float[] { f.ReadSingle(), f.ReadSingle(), f.ReadSingle() };

                //objs.Add(obj);
                Console.WriteLine($"Coordinates: X={Mainobj.Coord[0]}, Y={Mainobj.Coord[1]}, Z={Mainobj.Coord[2]}");
                Console.WriteLine($"Scales: X={Mainobj.Scale[0]}, Y={Mainobj.Scale[1]}, Z={Mainobj.Scale[2]}");
                Console.WriteLine();

            }
            //AA 47 00 03 F2 0C ReCamera
            else if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0x00 && flag[3] == 0x03 && flag[4] == 0xF2 && flag[5] == 0x0C)
            {
                id = f.ReadInt16();
                Mainobj.Properties[$"ReCameraID"] = id.ToString();
                Console.WriteLine($"ReCamera: id: {id} Pos: {f.BaseStream.Position} ");
                Mainobj = StructurePRS(f);
                //Mainobj.Name = "ReCamera_" + Mainobj.Name;
                //00 00 00 00 00 EE E3 6C 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00
                f.ReadBytes(0x21);
                var count = f.ReadInt32();
                for (int i = 0; i < count; i++)
                {
                    //00 00 00 00 00 00 00 00 00 00 03 00 34 42 00 00 00 80 3F 00 00 00 7A 44 00
                    //00 00 00 00 00 00 00 00 00 00 54 6A 8B 42 00 00 00 80 3F 00 00 00 7A 44 00
                    //f.ReadBytes(0x19);
                    var unknowf1 = f.ReadSingle();
                    var b1 = f.ReadBoolean();
                    var unknowf2 = f.ReadSingle();
                    var b2 = f.ReadBoolean();
                    var 視野X角度 = f.ReadSingle();
                    var b3 = f.ReadBoolean();
                    var 近距剪切 = f.ReadSingle();
                    var b4 = f.ReadBoolean();
                    var 遠距剪切 = f.ReadSingle();
                    var b5 = f.ReadBoolean();
                    Console.WriteLine($"{unknowf1}/{b1}/{unknowf2}/{b2}/{視野X角度}/{b3}/{近距剪切}/{b4}/{遠距剪切}/{b5}");
                    Mainobj.Properties.Add("ReCamera", $"{unknowf1}/{b1}/{unknowf2}/{b2}/{視野X角度}/{b3}/{近距剪切}/{b4}/{遠距剪切}/{b5}");
                }
            }
            //AA 47 4C 04 53 19 TrackObject
            else if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0x4C && flag[3] == 0x04 && flag[4] == 0x53 && flag[5] == 0x19)
            {
                id = f.ReadInt16();
                Mainobj.Properties[$"TrackObjectID"] = id.ToString();
                Mainobj.Name = "TrackObject_" + Encoding.Unicode.GetString(f.ReadBytes(f.ReadInt32() * 2)).Replace("\0", ""); //track
                Console.WriteLine($"TrackObject: \"{Mainobj.Name}\" id: {id} Pos: {f.BaseStream.Position}");

                if (f.ReadBoolean())
                {
                    //AA 27 / BB 27
                    var check = f.ReadBytes(0x2);
                    if (check[0] == 0xBB && check[1] == 0x27)
                    {
                        id = f.ReadInt16();
                        if (CopyChildList.TryGetValue(id, out var Copy))
                        {
                            Mainobj.Properties["TrackObjectID"] = id.ToString();
                            Mainobj.Properties.Add(Copy.Item1, Copy.Item2);
                            CopyChildList[id] = (Copy.Item1, Copy.Item2);//複用也要成為模板
                            Console.WriteLine($"Copied TrackObjectID: {id}");
                        }
                    }
                    else if (check[0] == 0xAA && check[1] == 0x27)
                    {
                        id = f.ReadInt16();
                        var PropertyList = ParseProperty(f);
                        Console.WriteLine("TrackObject: \r\n" + PrintPropertyTree(PropertyList));
                        Mainobj.Properties["TrackObjectID"] = id.ToString();
                        Mainobj.Properties["TrackObjectProperty"] = PrintPropertyTree(PropertyList);
                        CopyChildList[id] = ("TrackObjectProperty", PrintPropertyTree(PropertyList));//給BB 27 材質複用
                    }
                }
            }
            //AA 47 D1 03 B6 14 ToItemCube
            else if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0xD1 && flag[3] == 0x03 && flag[4] == 0xB6 && flag[5] == 0x14)
            {
                id = f.ReadInt16();
                Mainobj.Properties[$"ToItemCubeID"] = id.ToString();
                Mainobj.Name = "ToItemCube_" + Encoding.Unicode.GetString(f.ReadBytes(f.ReadInt32() * 2)).Replace("\0", ""); //ic57
                Console.WriteLine($"ToItemCube: \"{Mainobj.Name}\" id: {id} Pos: {f.BaseStream.Position}");

                if (f.ReadBoolean())
                {
                    //AA 27 / BB 27
                    var check = f.ReadBytes(0x2);
                    if (check[0] == 0xBB && check[1] == 0x27)
                    {
                        id = f.ReadInt16();
                        if (CopyChildList.TryGetValue(id, out var Copy))
                        {
                            Mainobj.Properties["ToItemCubePropertyID"] = id.ToString();
                            Mainobj.Properties.Add(Copy.Item1, Copy.Item2);
                            CopyChildList[id] = (Copy.Item1, Copy.Item2);//複用也要成為模板
                            Console.WriteLine($"Copied ToItemCubePropertyID: {id}");
                        }
                    }
                    else if (check[0] == 0xAA && check[1] == 0x27)
                    {
                        id = f.ReadInt16();
                        var node = ParseProperty(f);
                        Console.WriteLine("ToItemCube: \r\n" + PrintPropertyTree(node));
                        Mainobj.Properties["ToItemCubePropertyID"] = id.ToString();
                        Mainobj.Properties["ToItemCubeProperty"] = PrintPropertyTree(node);
                        CopyChildList[id] = ("ToItemCubeProperty", PrintPropertyTree(node));//給BB 27 材質複用
                    }
                }

                Vector3 scaleX = new Vector3(f.ReadSingle(), f.ReadSingle(), f.ReadSingle());
                Vector3 scaleY = new Vector3(f.ReadSingle(), f.ReadSingle(), f.ReadSingle());
                Vector3 scaleZ = new Vector3(f.ReadSingle(), f.ReadSingle(), f.ReadSingle());
                Mainobj.ScaleBase = new Vector3[] { scaleX, scaleY, scaleZ };
                Mainobj.Coord = new float[] { f.ReadSingle(), f.ReadSingle(), f.ReadSingle() };
                Mainobj.Scale = new float[] { f.ReadSingle(), f.ReadSingle(), f.ReadSingle() };
                int ItemIndex = f.ReadInt32();
                Mainobj.Properties[$"ItemIndex"] = ItemIndex.ToString();

                //objs.Add(obj);
                Console.WriteLine($"ToItemCube: {Mainobj.Name} ItemIndex: {ItemIndex}");
                Console.WriteLine($"Coordinates: X={Mainobj.Coord[0]}, Y={Mainobj.Coord[1]}, Z={Mainobj.Coord[2]}");
                Console.WriteLine($"Scales: X={Mainobj.Scale[0]}, Y={Mainobj.Scale[1]}, Z={Mainobj.Scale[2]}");
                Console.WriteLine();
            }
            //AA 47 8E 04 5A 1D ToItemCubeEx
            else if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0x8E && flag[3] == 0x04 && flag[4] == 0x5A && flag[5] == 0x1D)
            {
                id = f.ReadInt16();
                Mainobj.Properties[$"ToItemCubeExID"] = id.ToString();
                Mainobj.Name = "ToItemCubeEx_" + Encoding.Unicode.GetString(f.ReadBytes(f.ReadInt32() * 2)).Replace("\0", ""); //ic57
                Console.WriteLine($"ToItemCubeEx: \"{Mainobj.Name}\" id: {id} Pos: {f.BaseStream.Position}");

                if (f.ReadBoolean())
                {
                    //AA 27 / BB 27
                    var check = f.ReadBytes(0x2);
                    if (check[0] == 0xBB && check[1] == 0x27)
                    {
                        id = f.ReadInt16();
                        if (CopyChildList.TryGetValue(id, out var Copy))
                        {
                            Mainobj.Properties["ToItemCubeExPropertyID"] = id.ToString();
                            Mainobj.Properties.Add(Copy.Item1, Copy.Item2);
                            CopyChildList[id] = (Copy.Item1, Copy.Item2);//複用也要成為模板
                            Console.WriteLine($"Copied ToItemCubeExPropertyID: {id}");
                        }
                    }
                    else if (check[0] == 0xAA && check[1] == 0x27)
                    {
                        id = f.ReadInt16();
                        var node = ParseProperty(f);
                        Console.WriteLine("ToItemCubeEx: \r\n" + PrintPropertyTree(node));
                        Mainobj.Properties["ToItemCubeExPropertyID"] = id.ToString();
                        Mainobj.Properties["ToItemCubeExProperty"] = PrintPropertyTree(node);
                        CopyChildList[id] = ("ToItemCubeExProperty", PrintPropertyTree(node));//給BB 27 材質複用
                    }
                }

                Vector3 scaleX = new Vector3(f.ReadSingle(), f.ReadSingle(), f.ReadSingle());
                Vector3 scaleY = new Vector3(f.ReadSingle(), f.ReadSingle(), f.ReadSingle());
                Vector3 scaleZ = new Vector3(f.ReadSingle(), f.ReadSingle(), f.ReadSingle());
                Mainobj.ScaleBase = new Vector3[] { scaleX, scaleY, scaleZ };
                Mainobj.Coord = new float[] { f.ReadSingle(), f.ReadSingle(), f.ReadSingle() };
                Mainobj.Scale = new float[] { f.ReadSingle(), f.ReadSingle(), f.ReadSingle() };
                int ItemIndex = f.ReadInt32();
                Mainobj.Properties[$"ItemIndex"] = ItemIndex.ToString();

                //00 00 00 00 07 00 00 00 00 00 00 00
                f.ReadBytes(0xC);

                //objs.Add(obj);
                Console.WriteLine($"ToItemCubeEx: {Mainobj.Name} ItemIndex: {ItemIndex}");
                Console.WriteLine($"Coordinates: X={Mainobj.Coord[0]}, Y={Mainobj.Coord[1]}, Z={Mainobj.Coord[2]}");
                Console.WriteLine($"Scales: X={Mainobj.Scale[0]}, Y={Mainobj.Scale[1]}, Z={Mainobj.Scale[2]}");
                Console.WriteLine();
            }
            //AA 47 E0 05 61 2E ToMovableObject
            else if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0xE0 && flag[3] == 0x05 && flag[4] == 0x61 && flag[5] == 0x2E)
            {
                id = f.ReadInt16();
                Mainobj.Properties[$"ToMovableObjectID"] = id.ToString();
                Mainobj.Name = "ToMovableObject_" + Encoding.Unicode.GetString(f.ReadBytes(f.ReadInt32() * 2)).Replace("\0", ""); //mo_enemy11
                Console.WriteLine($"ToMovableObject: \"{Mainobj.Name}\" id: {id} Pos: {f.BaseStream.Position}");

                if (f.ReadBoolean())
                {
                    //AA 27 / BB 27
                    var check = f.ReadBytes(0x2);
                    if (check[0] == 0xBB && check[1] == 0x27)
                    {
                        id = f.ReadInt16();
                        if (CopyChildList.TryGetValue(id, out var Copy))
                        {
                            Mainobj.Properties["ToMovableObjectPropertyID"] = id.ToString();
                            Mainobj.Properties.Add(Copy.Item1, Copy.Item2);
                            CopyChildList[id] = (Copy.Item1, Copy.Item2);//複用也要成為模板
                            Console.WriteLine($"Copied ToMovableObjectPropertyID: {id}");
                        }
                    }
                    else if (check[0] == 0xAA && check[1] == 0x27)
                    {
                        id = f.ReadInt16();
                        var node = ParseProperty(f);
                        Console.WriteLine("ToMovableObject: \r\n" + PrintPropertyTree(node));
                        Mainobj.Properties["ToMovableObjectPropertyID"] = id.ToString();
                        Mainobj.Properties["ToMovableObjectProperty"] = PrintPropertyTree(node);
                        CopyChildList[id] = ("ToMovableObjectProperty", PrintPropertyTree(node));//給BB 27 材質複用
                    }
                }

                Vector3 scaleX = new Vector3(f.ReadSingle(), f.ReadSingle(), f.ReadSingle());
                Vector3 scaleY = new Vector3(f.ReadSingle(), f.ReadSingle(), f.ReadSingle());
                Vector3 scaleZ = new Vector3(f.ReadSingle(), f.ReadSingle(), f.ReadSingle());
                Mainobj.ScaleBase = new Vector3[] { scaleX, scaleY, scaleZ };
                Mainobj.Coord = new float[] { f.ReadSingle(), f.ReadSingle(), f.ReadSingle() };
                Mainobj.Scale = new float[] { f.ReadSingle(), f.ReadSingle(), f.ReadSingle() };

                //objs.Add(obj);
                Console.WriteLine($"ToMovableObject: {Mainobj.Name}");
                Console.WriteLine($"Coordinates: X={Mainobj.Coord[0]}, Y={Mainobj.Coord[1]}, Z={Mainobj.Coord[2]}");
                Console.WriteLine($"Scales: X={Mainobj.Scale[0]}, Y={Mainobj.Scale[1]}, Z={Mainobj.Scale[2]}");
                Console.WriteLine();

            }
            //AA 47 90 04 F8 1C ToBlackPlane 遮挡剔除 讓背後的東西不渲染
            else if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0x90 && flag[3] == 0x04 && flag[4] == 0xF8 && flag[5] == 0x1C)
            {
                id = f.ReadInt16();
                Mainobj.Name = "ToBlackPlane_" + Encoding.Unicode.GetString(f.ReadBytes(f.ReadInt32() * 2)).Replace("\0", "");
                Console.WriteLine($"ToBlackPlane: \"{Mainobj.Name}\" id: {id} Pos: {f.BaseStream.Position}");

                if (f.ReadBoolean())
                {
                    //AA 27 / BB 27
                    var check = f.ReadBytes(0x2);
                    if (check[0] == 0xBB && check[1] == 0x27)
                    {
                        id = f.ReadInt16();
                        if (CopyChildList.TryGetValue(id, out var Copy))
                        {
                            Mainobj.Properties["ToBlackPlanePropertyID"] = id.ToString();
                            Mainobj.Properties.Add(Copy.Item1, Copy.Item2);
                            CopyChildList[id] = (Copy.Item1, Copy.Item2);//複用也要成為模板
                            Console.WriteLine($"Copied ToBlackPlanePropertyID: {id}");
                        }
                    }
                    else if (check[0] == 0xAA && check[1] == 0x27)
                    {
                        id = f.ReadInt16();
                        var node = ParseProperty(f);
                        Console.WriteLine("ToBlackPlane: \r\n" + PrintPropertyTree(node));
                        Mainobj.Properties["ToBlackPlanePropertyID"] = id.ToString();
                        Mainobj.Properties["ToBlackPlaneProperty"] = PrintPropertyTree(node);
                        CopyChildList[id] = ("ToBlackPlaneProperty", PrintPropertyTree(node));//給BB 27 材質複用
                    }
                }

                Mainobj.Vertices = new List<float[]>
                {
                    new float[] { f.ReadSingle(),f.ReadSingle(),f.ReadSingle() },
                    new float[] { f.ReadSingle(),f.ReadSingle(),f.ReadSingle() },
                    new float[] { f.ReadSingle(),f.ReadSingle(),f.ReadSingle() },
                    new float[] { f.ReadSingle(),f.ReadSingle(),f.ReadSingle() }
                };
                Mainobj.Normal = new List<float[]>
                {
                    new float[] { f.ReadSingle(),f.ReadSingle(),f.ReadSingle() }
                };
                Mainobj.Indices = new List<int[]>
                {
                    new int[] { 1, 2, 3 },
                    new int[] { 1, 3, 4 }
                };

                //剔除方式參數
                var uuu1 = f.ReadByte();
                var uuu2 = f.ReadByte();
                var uuu3 = f.ReadByte();
                var uuu4 = f.ReadByte();
                Mainobj.Properties["ToBlackPlaneProperty2"] = $"{uuu1}/{uuu2}/{uuu3}/{uuu4}";
                Console.WriteLine($"ToBlackPlane: {uuu1}/{uuu2}/{uuu3}/{uuu4} ");

            }
            //AA 47 B3 02 8E 0A ToLucci
            else if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0xB3 && flag[3] == 0x02 && flag[4] == 0x8E && flag[5] == 0x0A)
            {
                id = f.ReadInt16();
                Mainobj.Properties[$"ToLucciID"] = id.ToString();
                Mainobj.Name = "ToLucci_" + Encoding.Unicode.GetString(f.ReadBytes(f.ReadInt32() * 2)).Replace("\0", "");
                Console.WriteLine($"ToLucci: \"{Mainobj.Name}\" id: {id} Pos: {f.BaseStream.Position}");

                if (f.ReadBoolean())
                {
                    //AA 27 / BB 27
                    var check = f.ReadBytes(0x2);
                    if (check[0] == 0xBB && check[1] == 0x27)
                    {
                        id = f.ReadInt16();
                        if (CopyChildList.TryGetValue(id, out var Copy))
                        {
                            Mainobj.Properties["ToLucciPropertyID"] = id.ToString();
                            Mainobj.Properties.Add(Copy.Item1, Copy.Item2);
                            CopyChildList[id] = (Copy.Item1, Copy.Item2);//複用也要成為模板
                            Console.WriteLine($"Copied ToLucciPropertyID: {id}");
                        }
                    }
                    else if (check[0] == 0xAA && check[1] == 0x27)
                    {
                        id = f.ReadInt16();
                        var node = ParseProperty(f);
                        Console.WriteLine("ToLucci: \r\n" + PrintPropertyTree(node));
                        Mainobj.Properties["ToLucciPropertyID"] = id.ToString();
                        Mainobj.Properties["ToLucciProperty"] = PrintPropertyTree(node);
                        CopyChildList[id] = ("ToLucciProperty", PrintPropertyTree(node));//給BB 27 材質複用
                    }
                }

                Vector3 scaleX = new Vector3(f.ReadSingle(), f.ReadSingle(), f.ReadSingle());
                Vector3 scaleY = new Vector3(f.ReadSingle(), f.ReadSingle(), f.ReadSingle());
                Vector3 scaleZ = new Vector3(f.ReadSingle(), f.ReadSingle(), f.ReadSingle());
                Mainobj.ScaleBase = new Vector3[] { scaleX, scaleY, scaleZ };
                Mainobj.Coord = new float[] { f.ReadSingle(), f.ReadSingle(), f.ReadSingle() };
                Mainobj.Scale = new float[] { f.ReadSingle(), f.ReadSingle(), f.ReadSingle() };

                int index = f.ReadInt32();

                //objs.Add(obj);
                Console.WriteLine($"ToLucci: {Mainobj.Name} Index: {index}");
                Console.WriteLine($"Coordinates: X={Mainobj.Coord[0]}, Y={Mainobj.Coord[1]}, Z={Mainobj.Coord[2]}");
                Console.WriteLine($"Scales: X={Mainobj.Scale[0]}, Y={Mainobj.Scale[1]}, Z={Mainobj.Scale[2]}");
                Console.WriteLine();

            }
            //AA 47 46 04 2A 19 ReToonRigid
            else if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0x46 && flag[3] == 0x04 && flag[4] == 0x2A && flag[5] == 0x19)
            {
                Console.WriteLine($"ReToonRigid: {f.BaseStream.Position}");
                Mainobj = ReadMesh(f);
                Mainobj.Properties[$"ReToonRigid"] = "";
            }
            //AA 47 23 05 33 23 ReToonSkinned
            else if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0x23 && flag[3] == 0x05 && flag[4] == 0x33 && flag[5] == 0x23)
            {
                Console.WriteLine($"ReToonSkinned: {f.BaseStream.Position}");
                Mainobj = ReadMesh(f, true);
                Mainobj.Properties[$"ReToonSkinned"] = "";

                // dummy 矩陣
                int count = f.ReadInt32();
                PartObj Bone = new PartObj { Name = "Bone" };
                for (int j = 0; j < count; j++)
                {
                    var obj = new PartObj();
                    obj.Name = $"{CharAniTable[j]}";

                    // BindPose（静态绑定姿态）用于蒙皮
                    Vector3 basisX = new Vector3(f.ReadSingle(), f.ReadSingle(), f.ReadSingle());
                    float posX = f.ReadSingle();
                    Vector3 basisY = new Vector3(f.ReadSingle(), f.ReadSingle(), f.ReadSingle());
                    float posY = f.ReadSingle();
                    Vector3 basisZ = new Vector3(f.ReadSingle(), f.ReadSingle(), f.ReadSingle());
                    float posZ = f.ReadSingle();
                    Matrix4 BindPoseMatrix = new Matrix4(
                        basisX.X, basisY.X, basisZ.X, 0,
                        basisX.Y, basisY.Y, basisZ.Y, 0,
                        basisX.Z, basisY.Z, basisZ.Z, 0,
                        posX, posY, posZ, 1
                    );
                    obj.BindPoseMatrix = BindPoseMatrix;
                    
                    // 局部矩陣
                    basisX = new Vector3(f.ReadSingle(), f.ReadSingle(), f.ReadSingle());
                    float posX2 = f.ReadSingle();
                    basisY = new Vector3(f.ReadSingle(), f.ReadSingle(), f.ReadSingle());
                    float posY2 = f.ReadSingle();
                    basisZ = new Vector3(f.ReadSingle(), f.ReadSingle(), f.ReadSingle());
                    float posZ2 = f.ReadSingle();
                    obj.ScaleBase = new Vector3[] { basisX, basisY, basisZ };
                    Matrix4 localMatrix = new Matrix4(
                        basisX.X, basisX.Y, basisX.Z, 0,
                        basisY.X, basisY.Y, basisY.Z, 0,
                        basisZ.X, basisZ.Y, basisZ.Z, 0,
                        posX2, posY2, posZ2, 1
                    );
                    //f.BaseStream.Seek(-0x30, SeekOrigin.Current);
                    //Console.WriteLine($"\"{BitConverter.ToString(f.ReadBytes(0x30)).Replace("-"," ")}\",");

                    // --- 分解矩阵得到最终局部和世界坐标 ---
                    localMatrix.Decompose(out var pLocal, out var sLocal, out var rLocal);
                    obj.Coord = new float[3] { (float)pLocal.X, (float)pLocal.Y, (float)pLocal.Z };
                    obj.Scale = new float[3] { (float)sLocal.X, (float)sLocal.Y, (float)sLocal.Z };

                    //Console.WriteLine(BindPoseMatrix.ToString());
                    //Console.WriteLine(localMatrix.ToString());

                    var FatherIndex = f.ReadInt16();//隸屬於誰
                    var unknow = f.ReadBoolean(); //是子結尾?
                    var Add2Child = f.ReadBoolean(); //true 添加為子集  false 添加為父級
                    //Console.WriteLine($"{obj.Name} {FatherIndex} / {unknow} / {Add2Child}");
                    obj.Bones = new BoneInfo
                    {
                        FatherIndex = FatherIndex,
                        unknow = unknow,
                        Add2Child = Add2Child
                    };
                    Bone.Child.Add(obj);
                }

                // ====== 开始重建层级 ======
                List<PartObj> flatList = Bone.Child;
                Bone.Child = new List<PartObj>();
                for (int i = 0; i < flatList.Count; i++)
                {
                    var current = flatList[i];
                    short fatherIndex = current.Bones.FatherIndex;

                    // 255 表示根级
                    if (fatherIndex == 255)
                    {
                        Bone.Child.Add(current);
                        continue;
                    }
                    var parent = flatList[fatherIndex];
                    parent.Child.Add(current);
                }

                var u1 = f.ReadBoolean();
                Console.WriteLine($"BoneTree: {u1}");
                Mainobj.Child = Bone.Child;
            }
            //AA 47 42 04 9F 18 ReBillboard
            else if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0x42 && flag[3] == 0x04 && flag[4] == 0x9F && flag[5] == 0x18)
            {
                id = f.ReadInt16();
                Mainobj.Properties[$"ReBillboardID"] = id.ToString();
                Mainobj = StructurePRS(f);
                Mainobj = Modelattr(f, Mainobj);
                int index = f.ReadInt32();
                Mainobj.Properties.Add("ReBillboardIndex", index.ToString());
                Mainobj.Name = "ReBillboard_" + Mainobj.Name;
                Console.WriteLine($"ReBillboard: id: {id} Pos: {f.BaseStream.Position}");

            }
            //AA 47 44 04 6F 18 ReCharacter
            else if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0x44 && flag[3] == 0x04 && flag[4] == 0x6F && flag[5] == 0x18)
            {
                id = f.ReadInt16();
                //Mainobj.Properties[$"ReCharacterID"] = id.ToString();

                var obj = StructurePRS(f);
                Mainobj.Name = "ReCharacter";
                Mainobj.Child = obj.Child;
                Mainobj.ScaleBase = obj.ScaleBase;
                Mainobj.Coord = obj.Coord;
                Mainobj.Scale = obj.Scale;
                Mainobj.Bbmin = obj.Bbmin;
                Mainobj.Bbmax = obj.Bbmax;

                Mainobj = Modelattr(f, Mainobj);

                //給所有面添加默認材質1.png
                Action<PartObj, bool> traverse = null;
                traverse = (p, underFace) =>
                {
                    // 只要进入 face 子树，之后都算 underFace
                    bool currentUnderFace = underFace || p.Name == "face";
                    if (p.Vertices?.Count > 0)
                    {
                        p.Properties = new Dictionary<string, string>();

                        if (currentUnderFace)
                            p.Properties["TextureName"] = "f00_1";
                        else
                            p.Properties["TextureName"] = "1";
                    }
                    p.Child?.ForEach(child => traverse(child, currentUnderFace));
                };
                traverse(Mainobj, false);

                var u1 = f.ReadInt32(); //0
                if (u1 != 0)
                {
                    Console.WriteLine($"wtf char:{u1}");
                    Console.ReadLine();
                }

                Console.WriteLine($"ReCharacter: id: {id} Pos: {f.BaseStream.Position}");
            }
            //AA 47 49 02 8C 07 ReKart
            else if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0x49 && flag[3] == 0x02 && flag[4] == 0x8C && flag[5] == 0x07)
            {
                id = f.ReadInt16();
                Mainobj.Properties[$"ReKartID"] = id.ToString();

                var obj = StructurePRS(f);
                Mainobj.Name = obj.Name;
                Mainobj.Child = obj.Child;
                Mainobj.ScaleBase = obj.ScaleBase;
                Mainobj.Coord = obj.Coord;
                Mainobj.Scale = obj.Scale;
                Mainobj.Bbmin = obj.Bbmin;
                Mainobj.Bbmax = obj.Bbmax;

                Mainobj = Modelattr(f, Mainobj);
                Mainobj.Name = "ReKart";

                //給所有面添加默認材質1.png
                Action<PartObj> traverse = null;
                traverse = p =>
                {
                    if (p.Vertices?.Count > 0) p.Properties["TextureName"] = "1";
                    p.Child?.ForEach(traverse);
                };
                traverse(Mainobj);

                var u1 = f.ReadInt32(); //0
                if (u1 != 0)
                {
                    Console.WriteLine($"wtf kart:{u1} Pos: {f.BaseStream.Position}");
                    Console.ReadLine();
                }

                //提取碰撞體
                var CollisionBody = new PartObj();
                CollisionBody.Name = "CollisionBody";
                float[] CollisionBody1 = { f.ReadSingle(), f.ReadSingle(), f.ReadSingle() };
                float[] CollisionBody2 = { f.ReadSingle(), f.ReadSingle(), f.ReadSingle() };
                float minX = Math.Min(CollisionBody1[0], CollisionBody2[0]);
                float maxX = Math.Max(CollisionBody1[0], CollisionBody2[0]);
                float minY = Math.Min(CollisionBody1[1], CollisionBody2[1]);
                float maxY = Math.Max(CollisionBody1[1], CollisionBody2[1]);
                float minZ = Math.Min(CollisionBody1[2], CollisionBody2[2]);
                float maxZ = Math.Max(CollisionBody1[2], CollisionBody2[2]);

                CollisionBody.Vertices = new List<float[]>
                {
                    new float[] { minX, minY, minZ }, // 0
                    new float[] { maxX, minY, minZ }, // 1
                    new float[] { maxX, maxY, minZ }, // 2
                    new float[] { minX, maxY, minZ }, // 3
                    new float[] { minX, minY, maxZ }, // 4
                    new float[] { maxX, minY, maxZ }, // 5
                    new float[] { maxX, maxY, maxZ }, // 6
                    new float[] { minX, maxY, maxZ }  // 7
                };

                CollisionBody.Indices = new List<int[]>
                {
                    new int[] { 1, 2, 3 }, new int[] { 1, 3, 4 },
                    new int[] { 5, 7, 6 }, new int[] { 5, 8, 7 },
                    new int[] { 1, 4, 8 }, new int[] { 1, 8, 5 },
                    new int[] { 2, 6, 7 }, new int[] { 2, 7, 3 },
                    new int[] { 1, 5, 6 }, new int[] { 1, 6, 2 },
                    new int[] { 4, 3, 7 }, new int[] { 4, 7, 8 }
                };
                Mainobj.Child.Add(CollisionBody);

                //提取陰影平面
                var shadowPlane = new PartObj();
                float xMax = f.ReadSingle(); // F7 = 1.035...
                float yMin = f.ReadSingle(); // F8 = -1.317...
                float xMin = f.ReadSingle(); // F9 = -1.034...
                float yMax = f.ReadSingle(); // F10 = 1.306...
                shadowPlane.Vertices.Add(new float[] { xMin, yMax, 0f });
                shadowPlane.Vertices.Add(new float[] { xMin, yMin, 0f });
                shadowPlane.Vertices.Add(new float[] { xMax, yMax, 0f });
                shadowPlane.Vertices.Add(new float[] { xMax, yMin, 0f });
                shadowPlane.Uvs = new List<float[]>
                {
                    new float[] { 1, 0 }, // 右下
                    new float[] { 1, 1 }, // 右上
                    new float[] { 0, 0 }, // 左下
                    new float[] { 0, 1 }  // 左上
                };

                shadowPlane.Indices = new List<int[]>
                {
                    new int[] { 1, 2, 3 }, // 第一個三角形（對應 v1, v2, v3）
                    new int[] { 4, 3, 2 }  // 第二個三角形（對應 v1, v3, v4）
                };

                shadowPlane.Uvindices = new List<int[]>
                {
                    new int[] { 0, 1, 2 },
                    new int[] { 3, 2, 1 }
                };

                shadowPlane.Name = "ShadowPlane";
                shadowPlane.Properties.Add("TextureName", "shadow");
                Mainobj.Child.Add(shadowPlane);

                Console.WriteLine($"ReKart: id: {id} Pos: {f.BaseStream.Position}");
            }
            //AA 47 12 02 6E 07 RePet2
            else if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0x12 && flag[3] == 0x02 && flag[4] == 0x6E && flag[5] == 0x07)
            {
                id = f.ReadInt16();
                Mainobj.Properties[$"RePet2ID"] = id.ToString();

                var obj = StructurePRS(f);
                Mainobj.Name = obj.Name;
                Mainobj.Child = obj.Child;
                Mainobj.ScaleBase = obj.ScaleBase;
                Mainobj.Coord = obj.Coord;
                Mainobj.Scale = obj.Scale;
                Mainobj.Bbmin = obj.Bbmin;
                Mainobj.Bbmax = obj.Bbmax;

                Mainobj = Modelattr(f, Mainobj);
                Mainobj.Name = "RePet2";

                var u1 = f.ReadInt32(); //0
                if (u1 != 0)
                {
                    Console.WriteLine("wtf repet");
                    Console.ReadLine();
                }

                Console.WriteLine($"RePet2: id: {id} Pos: {f.BaseStream.Position}");
            }
            //AA 47 4E 02 93 07 ReBoss
            else if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0x4E && flag[3] == 0x02 && flag[4] == 0x93 && flag[5] == 0x07)
            {
                id = f.ReadInt16();
                Mainobj.Properties[$"ReBossID"] = id.ToString();

                var obj = StructurePRS(f);
                Mainobj.Name = obj.Name;
                Mainobj.Child = obj.Child;
                Mainobj.ScaleBase = obj.ScaleBase;
                Mainobj.Coord = obj.Coord;
                Mainobj.Scale = obj.Scale;
                Mainobj.Bbmin = obj.Bbmin;
                Mainobj.Bbmax = obj.Bbmax;

                Mainobj = Modelattr(f, Mainobj);
                Mainobj.Name = "ReBoss";

                //給所有面添加默認材質1.png
                Action<PartObj> traverse = null;
                traverse = p =>
                {
                    if (p.Vertices?.Count > 0) p.Properties["TextureName"] = "1";
                    p.Child?.ForEach(traverse);
                };
                traverse(Mainobj);

                var u1 = f.ReadInt32(); //0
                if (u1 != 0)
                {
                    Console.WriteLine("wtf reboss");
                    Console.ReadLine();
                }
                //提取碰撞體
                var CollisionBody = new PartObj();
                CollisionBody.Name = "CollisionBody";
                float[] CollisionBody1 = { f.ReadSingle(), f.ReadSingle(), f.ReadSingle() };
                float[] CollisionBody2 = { f.ReadSingle(), f.ReadSingle(), f.ReadSingle() };
                float minX = Math.Min(CollisionBody1[0], CollisionBody2[0]);
                float maxX = Math.Max(CollisionBody1[0], CollisionBody2[0]);
                float minY = Math.Min(CollisionBody1[1], CollisionBody2[1]);
                float maxY = Math.Max(CollisionBody1[1], CollisionBody2[1]);
                float minZ = Math.Min(CollisionBody1[2], CollisionBody2[2]);
                float maxZ = Math.Max(CollisionBody1[2], CollisionBody2[2]);

                CollisionBody.Vertices = new List<float[]>
                {
                    new float[] { minX, minY, minZ }, // 0
                    new float[] { maxX, minY, minZ }, // 1
                    new float[] { maxX, maxY, minZ }, // 2
                    new float[] { minX, maxY, minZ }, // 3
                    new float[] { minX, minY, maxZ }, // 4
                    new float[] { maxX, minY, maxZ }, // 5
                    new float[] { maxX, maxY, maxZ }, // 6
                    new float[] { minX, maxY, maxZ }  // 7
                };

                CollisionBody.Indices = new List<int[]>
                {
                    new int[] { 1, 2, 3 }, new int[] { 1, 3, 4 },
                    new int[] { 5, 7, 6 }, new int[] { 5, 8, 7 },
                    new int[] { 1, 4, 8 }, new int[] { 1, 8, 5 },
                    new int[] { 2, 6, 7 }, new int[] { 2, 7, 3 },
                    new int[] { 1, 5, 6 }, new int[] { 1, 6, 2 },
                    new int[] { 4, 3, 7 }, new int[] { 4, 7, 8 }
                };
                Mainobj.Child.Add(CollisionBody);

                //提取陰影平面
                var shadowPlane = new PartObj();
                float xMax = f.ReadSingle(); // F7 = 1.035...
                float yMin = f.ReadSingle(); // F8 = -1.317...
                float xMin = f.ReadSingle(); // F9 = -1.034...
                float yMax = f.ReadSingle(); // F10 = 1.306...
                shadowPlane.Vertices.Add(new float[] { xMin, yMax, 0f });
                shadowPlane.Vertices.Add(new float[] { xMin, yMin, 0f });
                shadowPlane.Vertices.Add(new float[] { xMax, yMax, 0f });
                shadowPlane.Vertices.Add(new float[] { xMax, yMin, 0f });
                shadowPlane.Uvs = new List<float[]>
                {
                    new float[] { 1, 0 }, // 右下
                    new float[] { 1, 1 }, // 右上
                    new float[] { 0, 0 }, // 左下
                    new float[] { 0, 1 }  // 左上
                };

                shadowPlane.Indices = new List<int[]>
                {
                    new int[] { 1, 2, 3 }, // 第一個三角形（對應 v1, v2, v3）
                    new int[] { 4, 3, 2 }  // 第二個三角形（對應 v1, v3, v4）
                };

                shadowPlane.Uvindices = new List<int[]>
                {
                    new int[] { 0, 1, 2 },
                    new int[] { 3, 2, 1 }
                };

                shadowPlane.Name = "ShadowPlane";
                shadowPlane.Properties.Add("TextureName", "shadow");
                Mainobj.Child.Add(shadowPlane);

                Console.WriteLine($"ReBoss: id: {id} Pos: {f.BaseStream.Position}");
            }
            //AA 47 B7 04 BB 1D CharSequence Animation
            else if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0xB7 && flag[3] == 0x04 && flag[4] == 0xBB && flag[5] == 0x1D)
            {
                id = f.ReadInt16();
                var CharAni = new PartObj();
                CharAni.Properties[$"CharSequence"] = id.ToString();
                CharAni.Name = valueName;
                //00 00 00 00 00 00 00 00 00 00 00 00
                //00 00 00 00 B8 0B 00 00 B9 0B 00 00
                var startFrame = f.ReadInt32();
                var endFrame = f.ReadInt32();
                var ReFrame = f.ReadInt32();

                // PRS
                for (int i = 0; i < 24; i++)
                    CharAni.Child.Add(AA47Select(f, endFrame.ToString(), new PartObj { Name = $"{CharAniTable[i]}" }));

                //IntTontroller
                CharAni.keyframeDataList = AA47Select(f, "IntTontroller", new PartObj { Name = CharAni.Name }).keyframeDataList;

                Mainobj = CharAni;
                Console.WriteLine($"CharAni: id: {id} Pos: {f.BaseStream.Position}");
            }
            //AA 47 CB 04 8A 1E KartSequence Animation
            else if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0xCB && flag[3] == 0x04 && flag[4] == 0x8A && flag[5] == 0x1E)
            {
                id = f.ReadInt16();
                var KartAni = new PartObj();
                KartAni.Properties[$"KartSequence"] = id.ToString();
                KartAni.Name = "KartSequence";
                //00 00 00 00 00 00 00 00 00 00 00 00
                var startFrame = f.ReadInt32();
                var endFrame = f.ReadInt32();
                var ReFrame = f.ReadInt32();

                string[] KartAniTable = new string[]
                {
                    "mod0",
                    "mod1","mod1a","mod1a1","mod1a2","mod1a3","mod1a4",
                    "mod1b","mod1b1","mod1b2","mod1b3","mod1b4",
                    "mod1c","mod1c1","mod1c2",
                    "mod1d","mod1d1","mod1d2",

                    "mod2",
                    "mod2a","mod2a1","mod2a2","mod2a3","mod2a4",
                    "mod2b","mod2b1","mod2b2","mod2b3","mod2b4",
                    "mod2c","mod2c1","mod2c2",
                    "mod2d","mod2d1","mod2d2",

                    "mod3",
                    "mod3a","mod3a1",
                    "mod3b","mod3b1",

                    "mod4",
                    "mod4a","mod4a1",
                    "mod4b","mod4b1",

                    "mod5",
                    "mod5a","mod5a1",
                    "mod5b","mod5b1",

                    "mod6",
                    "mod6a","mod6a1",
                    "mod6b","mod6b1"
                };
                for (int i = 0; i < KartAniTable.Length; i++)
                {
                    // PRS
                    KartAni.Child.Add(AA47Select(f, endFrame.ToString(), new PartObj { Name = KartAniTable[i] }));
                    // VIS
                    KartAni.Child.Add(AA47Select(f, endFrame.ToString(), new PartObj { Name = KartAniTable[i] }));
                }

                Mainobj = KartAni;
                Console.WriteLine($"KartSequence: id: {id} Pos: {f.BaseStream.Position}");
            }
            //AA 47 D0 04 B9 1E BossSequence Animation
            else if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0xD0 && flag[3] == 0x04 && flag[4] == 0xB9 && flag[5] == 0x1E)
            {
                id = f.ReadInt16();
                var BossAni = new PartObj();
                BossAni.Properties[$"BossSequence"] = id.ToString();
                BossAni.Name = "BossSequence";
                //00 00 00 00 00 00 00 00 00 00 00 00
                var startFrame = f.ReadInt32();
                var endFrame = f.ReadInt32();
                var ReFrame = f.ReadInt32();

                string[] BossAniTable = new string[]
                {
                    "m1",
                    "m1a","m1a1","m1a1a","m1a1b","m1a2","m1a2a","m1a2b","m1a3","m1a3a","m1a3b","m1a4","m1a4a","m1a4b",
                    "m1b","m1b1","m1b1a","m1b1b","m1b2","m1b2a","m1b2b","m1b3","m1b3a","m1b3b","m1b4","m1b4a","m1b4b",
                    "m1c","m1c1","m1c1a","m1c1b","m1c2","m1c2a","m1c2b","m1c3","m1c3a","m1c3b","m1c4","m1c4a","m1c4b",
                    "m1d","m1d1","m1d1a","m1d1b","m1d2","m1d2a","m1d2b","m1d3","m1d3a","m1d3b","m1d4","m1d4a","m1d4b",

                    "m2",
                    "m2a","m2a1","m2a1a","m2a1b","m2a2","m2a2a","m2a2b","m2a3","m2a3a","m2a3b","m2a4","m2a4a","m2a4b",
                    "m2b","m2b1","m2b1a","m2b1b","m2b2","m2b2a","m2b2b","m2b3","m2b3a","m2b3b","m2b4","m2b4a","m2b4b",
                    "m2c","m2c1","m2c1a","m2c1b","m2c2","m2c2a","m2c2b","m2c3","m2c3a","m2c3b","m2c4","m2c4a","m2c4b",
                    "m2d","m2d1","m2d1a","m2d1b","m2d2","m2d2a","m2d2b","m2d3","m2d3a","m2d3b","m2d4","m2d4a","m2d4b",

                    "m3",
                    "m3a","m3a1","m3a1a","m3a1b","m3a2","m3a2a","m3a2b","m3a3","m3a3a","m3a3b","m3a4","m3a4a","m3a4b",
                    "m3b","m3b1","m3b1a","m3b1b","m3b2","m3b2a","m3b2b","m3b3","m3b3a","m3b3b","m3b4","m3b4a","m3b4b",
                    "m3c","m3c1","m3c1a","m3c1b","m3c2","m3c2a","m3c2b","m3c3","m3c3a","m3c3b","m3c4","m3c4a","m3c4b",
                    "m3d","m3d1","m3d1a","m3d1b","m3d2","m3d2a","m3d2b","m3d3","m3d3a","m3d3b","m3d4","m3d4a","m3d4b",

                    "m4",
                    "m4a","m4a1","m4a1a","m4a1b","m4a2","m4a2a","m4a2b","m4a3","m4a3a","m4a3b","m4a4","m4a4a","m4a4b",
                    "m4b","m4b1","m4b1a","m4b1b","m4b2","m4b2a","m4b2b","m4b3","m4b3a","m4b3b","m4b4","m4b4a","m4b4b",
                    "m4c","m4c1","m4c1a","m4c1b","m4c2","m4c2a","m4c2b","m4c3","m4c3a","m4c3b","m4c4","m4c4a","m4c4b",
                    "m4d","m4d1","m4d1a","m4d1b","m4d2","m4d2a","m4d2b","m4d3","m4d3a","m4d3b","m4d4","m4d4a","m4d4b",

                    "m5",
                    "m5a","m5a1","m5a2","m5a3","m5a4",
                    "m5b","m5b1","m5b2","m5b3","m5b4",
                    "m5c","m5c1","m5c2","m5c3","m5c4",
                    "m5d","m5d1","m5d2","m5d3","m5d4",

                    "m6",
                    "m6a",
                    "m6b",
                    "m6c",
                    "m6d","wtf1"
                };
                for (int i = 0; i < BossAniTable.Length; i++)
                {
                    // PRS
                    BossAni.Child.Add(AA47Select(f, endFrame.ToString(), new PartObj { Name = $"{BossAniTable[i]}" }));
                    // VIS
                    BossAni.Child.Add(AA47Select(f, endFrame.ToString(), new PartObj { Name = $"{BossAniTable[i]}" }));
                }

                Mainobj = BossAni;
                Console.WriteLine($"{BossAni.Name}: id: {id} Pos: {f.BaseStream.Position}");
            }
            //AA 47 62 04 C9 19 PetSequence Animation
            else if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0x62 && flag[3] == 0x04 && flag[4] == 0xC9 && flag[5] == 0x19)
            {
                id = f.ReadInt16();
                var PetsAni = new PartObj();
                PetsAni.Properties[$"PetSequence"] = id.ToString();
                PetsAni.Name = "PetSequence";
                //00 00 00 00 00 00 00 00 00 00 00 00
                var startFrame = f.ReadInt32();
                var endFrame = f.ReadInt32();
                var ReFrame = f.ReadInt32();

                var count = f.ReadInt32() / 2;
                for (int i = 0; i < count; i++)
                {
                    // PRS
                    PetsAni.Child.Add(AA47Select(f, endFrame.ToString(), new PartObj { Name = $"{CharAniTable[i]}" }));

                    // VIS
                    PetsAni.Child.Add(AA47Select(f, endFrame.ToString(), new PartObj { Name = $"{CharAniTable[i]}" }));
                }

                //IntTontroller
                PetsAni.keyframeDataList = AA47Select(f, "IntTontroller", new PartObj { Name = PetsAni.Name }).keyframeDataList;

                Mainobj = PetsAni;
                Console.WriteLine($"{PetsAni.Name}: id: {id} Pos: {f.BaseStream.Position}");
            }
            //AA 47 67 05 0D 25 VisTontroller 控制物件顯示/隱藏、遮擋、事件觸發可視化
            else if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0x67 && flag[3] == 0x05 && flag[4] == 0x0D && flag[5] == 0x25)
            {
                id = f.ReadInt16();
                Mainobj.Properties[$"VisTontrollerID"] = id.ToString();
                //00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 2A 04 00 00
                var u1 = f.ReadInt32();
                var _loopCount = f.ReadInt32();
                var startTime2 = f.ReadInt32();
                var endTime2 = f.ReadInt32();
                var u5 = f.ReadSingle();
                var u6 = f.ReadInt32();
                var startTime = f.ReadInt32();
                var endTime = f.ReadInt32();
                Console.WriteLine($"VisTontrollerHead: Id: {id} value: {u1}/{_loopCount}/{startTime2}/{endTime2}/{u5}/{u6}/{startTime}/{endTime} Pos: {f.BaseStream.Position}");

                //AA 27 / BB 27
                var check = f.ReadBytes(0x2);
                if (check[0] == 0xBB && check[1] == 0x27)
                {
                    id = f.ReadInt16();
                    Console.WriteLine($"Copied VisTontroller Id: {id}");
                    Console.ReadLine();
                }
                else if (check[0] == 0xAA && check[1] == 0x27)
                {
                    id = f.ReadInt16();
                    //03 00 00 00 05 00 00 00 00 00 00 00 01 4D 01 00 00 01 9A 02 00 00 00 E8 03 00 00 00 2A 04 00 00 01
                    //03 00 00 00 01 00 00 00 00 00 00 00 01
                    var type = f.ReadInt32();
                    var count = f.ReadInt32();
                    switch (type)
                    {
                        case 3://NoEasingFloatKeyframe
                            for (int i = 0; i < count; i++)
                            {
                                int time = f.ReadInt32();
                                var value = f.ReadBoolean();
                                Console.WriteLine($"VisTontroller: time: {time} value: {value}");
                                Mainobj.keyframeDataList.Add(new KeyframeDataItem($"VisTontroller", time, value?1:0, 0, 0, 0, 0, 0));
                            }
                            break;

                        case 0://CubicFloatKeyframe
                            for (int i = 0; i < count; i++)
                            {
                                int time = f.ReadInt32();
                                var value = f.ReadBoolean();
                                float leftSlop = f.ReadSingle();
                                float rightSlop = f.ReadSingle();
                                Console.WriteLine($"VisTontroller: time: {time} value: {value} / {leftSlop} / {rightSlop}");
                                Mainobj.keyframeDataList.Add(new KeyframeDataItem($"VisTontroller", time, value ? 1 : 0, leftSlop, rightSlop, 0, 0, 0));
                            }
                            break;
                        default:
                            Console.WriteLine($"!!! VisTontroller case {type}");
                            Console.ReadLine();
                            break;
                    }
                }
            }
            //AA 47 2A 05 4B 22 PRSTontroller 控制物件位置、旋轉、縮放（動畫）
            else if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0x2A && flag[3] == 0x05 && flag[4] == 0x4B && flag[5] == 0x22)
            {
                //var obj = new PartObj();
                id = f.ReadInt16();
                //00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 D0 07 00 00
                //00 00 00 00 00 00 00 00 00 00 00 00 2D 30 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 00 00 00 00
                //
                var u1 = f.ReadInt32();
                var _loopCount = f.ReadInt32();
                var StartAngle = f.ReadInt32();
                var EndAngle = f.ReadInt32();
                var u5 = f.ReadSingle();
                var u6 = f.ReadInt32();
                var startTime = f.ReadInt32();
                var endTime = f.ReadInt32();
                Console.WriteLine($"PRSTontrollerHeader: {Mainobj.Name} id: {id} Value: {u1}/{_loopCount}/{StartAngle}/{EndAngle}/{u5}/{u6}/{startTime}/{endTime} Pos: {f.BaseStream.Position}");
                Mainobj.keyframeDataList.Add(new KeyframeDataItem($"PRSTontrollerHeader_{u1}", _loopCount, StartAngle, EndAngle, u5, u6, startTime, endTime));

                bool is2 = f.ReadBoolean();
                //PRSTontrollerPosition 移動動畫
                if (is2) //2
                {
                    f.ReadBytes(0x2);//AA 27
                    id = f.ReadInt16();
                    //01 00 00 00 03 00 00 00 00 00 00 00 13 72 94 43 02 91 A4 42 12 C2 B6 41 E8 03 00 00 13 72 94 43 02 91 A4 42 41 FF BA 41 D0 07 00 00 13 72 94 43 02 91 A4 42 12 C2 B6 41 00 00 00 00 00 00 D0 07 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00
                    //01 00 00 00 02 00 00 00 00 00 00 00 00 80 6B 40 00 00 3D 3C C0 0F 9E 41 09 1A 00 00 00 80 6B 40 00 00 3D 3C C0 0F 9E 41
                    var type = f.ReadInt32();//01 00 00 00 / 00 00 00 00
                    var count = f.ReadInt32();
                    switch (type)
                    {
                        case 3: //RawVector3KeyframeData
                            for (int i = 0; i < count; i++)
                            {
                                var frame = f.ReadInt32();
                                var x = f.ReadSingle();
                                var y = f.ReadSingle();
                                var z = f.ReadSingle();
                                //Console.WriteLine($"PRSTontrollerPosition: {Mainobj.Name,-10} Id: {id,-3} Frame: {frame,-6} X:{x,10:F6} Y:{y,10:F6} Z:{z,10:F6} Pos: {f.BaseStream.Position}");
                                Mainobj.keyframeDataList.Add(new KeyframeDataItem($"PRSTontrollerPosition_{type}", frame, x, y, z, 0, 0, 0));
                            }
                            break;
                        case 1: //LinearVector3KeyframeData
                            if (count == 1)
                            {
                                var frame = f.ReadInt32();
                                var x = f.ReadSingle();
                                var y = f.ReadSingle();
                                var z = f.ReadSingle();
                                Console.WriteLine($"PRSTontrollerPosition: {Mainobj.Name,-10} Id: {id,-3} Frame: {frame,-6} X:{x,10:F6} Y:{y,10:F6} Z:{z,10:F6} Pos: {f.BaseStream.Position}");
                                Mainobj.keyframeDataList.Add(new KeyframeDataItem($"PRSTontrollerPosition_{type}", frame, x, y, z, 0, 0, 0));
                                Mainobj.keyframeDataList.Add(new KeyframeDataItem($"PRSTontrollerPosition_{type}", int.Parse(valueName), x, y, z, 0, 0, 0));
                            }
                            else
                            {
                                for (int i = 0; i < count; i++)
                                {
                                    var frame = f.ReadInt32();
                                    var x = f.ReadSingle();
                                    var y = f.ReadSingle();
                                    var z = f.ReadSingle();
                                    //Console.WriteLine($"PRSTontrollerPosition: {Mainobj.Name,-10} Id: {id,-3} Frame: {frame,-6} X:{x,10:F6} Y:{y,10:F6} Z:{z,10:F6} Pos: {f.BaseStream.Position}");
                                    Mainobj.keyframeDataList.Add(new KeyframeDataItem($"PRSTontrollerPosition_{type}", frame, x, y, z, 0, 0, 0));
                                }
                            }
                            break;
                        case 0: //CubicVector3KeyframeData
                            for (int i = 0; i < count; i++)
                            {
                                //00 00 00 00 54 74 86 B3 52 4F 2F BE 48 FF 21 40 00 00 00 80 00 00 00 80 00 00 00 80 00 00 00 00 00 00 00 00 00 00 00 00
                                //9A 02 00 00 54 74 86 B3 52 4F 2F BE 48 FF 21 40 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00
                                //35 05 00 00 54 74 86 B3 52 4F 2F BE 48 FF 21 40 00 00 00 80 00 00 00 80 00 00 00 80 00 00 00 00 00 00 00 00 00 00 00 00
                                //f.ReadBytes(0x28);
                                var frame = f.ReadInt32();
                                var x = f.ReadSingle();
                                var y = f.ReadSingle();
                                var z = f.ReadSingle();
                                var u11 = f.ReadSingle();
                                var u21 = f.ReadSingle();
                                var u31 = f.ReadSingle();
                                var u41 = f.ReadInt32();
                                var u51 = f.ReadInt32();
                                var u61 = f.ReadInt32();
                                //Console.WriteLine($"PRSTontrollerPosition{type}: {Mainobj.Name} Id: {id} x: {x} y:{y} z:{z} value:{u11}/{u21}/{u31}/{u41}/{u51}/{u61} Pos: {f.BaseStream.Position}");
                                Mainobj.keyframeDataList.Add(new KeyframeDataItem($"PRSTontrollerPosition_{type}", frame, x, y, z, u11, u21, u31));
                            }
                            break;
                        default:
                            Console.WriteLine($"NEW CASE PRSTontrollerPosition??");
                            Console.ReadLine();
                            break;
                    }

                    //Console.WriteLine($"PRSTontroller2.1: {obj.Name} Id: {id} Value: {count} Switch: {type} Pos: {f.BaseStream.Position}");
                }

                bool is3 = f.ReadBoolean();
                //PRSTontroller旋轉動畫
                if (is3) //3
                {
                    f.ReadBytes(0x2);//AA 27
                    id = f.ReadInt16();
                    //04 00 00 00 02 00 00 00 00 00 00 00 08 00 00 00 3D 00 00 00 47 00 00 00 FF FF FF FF 00 00 00 00 04 00 00 00 00 00 00 00 E1 0F C9 3F 00 00 00 80 00 00 00 00 0A 1A 00 00 E1 0F C9 3F 00 00 00 80 00 00 00 00 15 34 00 00 E1 0F C9 3F 00 00 00 80 00 00 00 00 2A 68 00 00 E1 0F C9 3F 00 00 00 80 00 00 00 00 00 00 00 00 04 00 00 00 00 00 00 00 FE FF 7F 33 00 00 00 00 00 00 00 00 0A 1A 00 00 FE FF 7F 33 00 00 00 80 2D E5 90 B4 15 34 00 00 B8 C5 61 B4 2D E5 90 B4 00 00 00 00 2A 68 00 00 B8 C5 61 B4 00 00 00 80 00 00 00 00 00 00 00 00 04 00 00 00 00 00 00 00 4A 7B FB 40 00 00 00 80 59 09 C9 3F 0A 1A 00 00 9E DF 16 41 59 09 C9 3F 08 13 C9 3F 15 34 00 00 98 01 30 41 08 13 C9 3F 44 0E 49 40 2A 68 00 00 90 45 62 41 44 0E 49 40 00 00 00 80 00 00 00 00 00 00 00 00 00 00 00 00 00 2A 68 00 00 00 00 00 00 00 00 00 00 00 00
                    //04 00 00 00 02 00 00 00 00 00 00 00 3F 00 00 00 00 00 00 00 4E 00 6F 00 64 00 65 00 00 00 00 00 02 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 6C 09 C9 40 0A 1A 00 00 DA 0F C9 40 6C 09 C9 40 00 00 00 80 00 00 00 00 02 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 00 00 00 00 0A 1A 00 00 00 00 00 00 00 00 00 80 00 00 00 00 00 00 00 00 02 00 00 00 00 00 00 00 A1 A5 4E 40 00 00 00 80 00 00 00 00 0A 1A 00 00 A1 A5 4E 40 00 00 00 80 00 00 00 00
                    //04 00 00 00 02 00 00 00 00 00 00 00 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 20 00 00 00 00
                    //01 00 00 00 D1 00 00 00 00 00 00 00 2E E5 71 3F 63 69 05 3D A6 28 CB 3D 67 D9 9E BE 21 00 00 00
                    int type = f.ReadInt32();
                    switch (type)
                    {
                        case 4: //旋轉動畫關鍵幀 歐拉角
                            {
                                f.ReadBytes(0x8); //02 00 00 00 00 00 00 00
                                var keyword = f.ReadBytes(0x10); //關鍵字 浮點數和字符都有可能
                                Console.WriteLine($"PRSTontrollerAngleKey: \"{Encoding.Unicode.GetString(keyword).Replace("\0", "")}\" \"{BitConverter.ToString(keyword).Replace("-", " ")}\"");
                                ParseRotateKeyframes("PRSTontrollerAngleAxisX");//CubicFloatKeyframeAxisX
                                ParseRotateKeyframes("PRSTontrollerAngleAxisY");//CubicFloatKeyframeAxisY
                                ParseRotateKeyframes("PRSTontrollerAngleAxisZ");//CubicFloatKeyframeAxisZ
                                void ParseRotateKeyframes(string name)
                                {
                                    type = f.ReadInt32();
                                    var count = f.ReadInt32();
                                    switch (type)
                                    {
                                        case 0: //CubicIntKeyframeData
                                            for (int i = 0; i < count; i++)
                                            {
                                                var frame = f.ReadInt32();
                                                float value = f.ReadSingle();
                                                float left = f.ReadSingle();
                                                float right = f.ReadSingle();
                                                //Console.WriteLine($"{name}: {Mainobj.Name,-10} Id: {id,-3} Frame: {frame,-6} value:{value,10:F6} left:{left,10:F6} right:{right,10:F6} Pos: {f.BaseStream.Position}");
                                                Mainobj.keyframeDataList.Add(new KeyframeDataItem($"{name}_{type}", frame, value, left, right, 0, 0, 0));
                                            }
                                            break;
                                        case 1: //LinearIntKeyframeData
                                            for (int i = 0; i < count; i++)
                                            {
                                                var frame = f.ReadInt32();
                                                var value = f.ReadSingle();
                                                //Console.WriteLine($"{name}: {Mainobj.Name,-10} Id: {id,-3} Frame: {frame,-6} value:{value,10:F6} Pos: {f.BaseStream.Position}");
                                                Mainobj.keyframeDataList.Add(new KeyframeDataItem($"{name}_{type}", frame, value, 0, 0, 0, 0, 0));
                                            }
                                            break;
                                        case 2: //RawIntKeyframeData
                                            for (int i = 0; i < count; i++)
                                            {
                                                var frame = f.ReadInt32();
                                                var value = f.ReadSingle();
                                                //Console.WriteLine($"{name}: {Mainobj.Name,-10} Id: {id,-3} Frame: {frame,-6} value:{value,10:F6} Pos: {f.BaseStream.Position}");
                                                Mainobj.keyframeDataList.Add(new KeyframeDataItem($"{name}_{type}", frame, value, 0, 0, 0, 0, 0));
                                            }
                                            break;
                                        case 3: //NoEasingIntKeyframeData
                                            for (int i = 0; i < count; i++)
                                            {
                                                var frame = f.ReadInt32();
                                                var value = f.ReadSingle();
                                                //Console.WriteLine($"{name}: {Mainobj.Name,-10} Id: {id,-3} Frame: {frame,-6} value:{value,10:F6} Pos: {f.BaseStream.Position}");
                                                Mainobj.keyframeDataList.Add(new KeyframeDataItem($"{name}_{type}", frame, value, 0, 0, 0, 0, 0));
                                            }
                                            break;
                                        default:
                                            Console.WriteLine($"NEW CASE PRSTontrollerAngle??");
                                            Console.ReadLine();
                                            break;
                                    }
                                }

                                break;
                            }
                        case 1: //旋轉動畫 四元數  0 1 3都是如此
                            {
                                var count = f.ReadInt32();
                                if (count == 1)
                                {
                                    var frame = f.ReadInt32();
                                    var x = f.ReadSingle();
                                    var y = f.ReadSingle();
                                    var z = f.ReadSingle();
                                    var w = f.ReadSingle();
                                    //Console.WriteLine($"PRSTontrollerAngleQuaternion: {Mainobj.Name,-10} Id: {id,-3} Frame: {frame,-6} X:{x,10:F6} Y:{y,10:F6} Z:{z,10:F6} W:{w,10:F6} Pos: {f.BaseStream.Position}");
                                    Mainobj.keyframeDataList.Add(new KeyframeDataItem($"PRSTontrollerAngleQuaternion_{type}", frame, x, y, z, w, 0, 0));
                                    Mainobj.keyframeDataList.Add(new KeyframeDataItem($"PRSTontrollerAngleQuaternion_{type}", int.Parse(valueName), x, y, z, w, 0, 0));
                                }
                                else
                                {
                                    for (int i = 0; i < count; i++)
                                    {
                                        var frame = f.ReadInt32();
                                        var x = f.ReadSingle();
                                        var y = f.ReadSingle();
                                        var z = f.ReadSingle();
                                        var w = f.ReadSingle();
                                        //Console.WriteLine($"PRSTontrollerAngleQuaternion: {Mainobj.Name,-10} Id: {id,-3} Frame: {frame,-6} X:{x,10:F6} Y:{y,10:F6} Z:{z,10:F6} W:{w,10:F6} Pos: {f.BaseStream.Position}");
                                        Mainobj.keyframeDataList.Add(new KeyframeDataItem($"PRSTontrollerAngleQuaternion_{type}", frame, x, y, z, w, 0, 0));
                                    }
                                }
                                break;
                            }
                        default:
                            Console.WriteLine($"!!!NEW CASE PRSTontrollerAngle?? type: {type} Pos: {f.BaseStream.Position}");
                            Console.ReadLine();
                            break;
                    }

                }
                //PRSTontrollerScale 縮放動畫
                if (f.ReadBoolean()) //4
                {
                    f.ReadBytes(0x2);//AA 27
                    id = f.ReadInt16();
                    var type = f.ReadInt32();// 00 00 00 00
                    var count = f.ReadInt32();
                    switch (type)
                    {
                        case 1:
                            for (int i = 0; i < count; i++)
                            {
                                //00 00 00 00 13 72 94 43 02 91 A4 42 12 C2 B6 41
                                //00 00 00 00 CC A0 D3 C2 25 99 5F C2 80 1C 5A 40
                                //D0 07 00 00 13 72 94 43 02 91 A4 42 12 C2 B6 41
                                //00 00 00 00 00 80 6B 40 00 00 3D 3C C0 0F 9E 41
                                //09 1A 00 00 00 80 6B 40 00 00 3D 3C C0 0F 9E 41
                                var frame = f.ReadInt32();
                                var x = f.ReadSingle();
                                var y = f.ReadSingle();
                                var z = f.ReadSingle();
                                //Console.WriteLine($"PRSTontrollerScale_{type}: {Mainobj.Name,-10} Id: {id,-3} Frame: {frame,-6} X:{x,10:F6} Y:{y,10:F6} Z:{z,10:F6} Pos: {f.BaseStream.Position}");
                                Mainobj.keyframeDataList.Add(new KeyframeDataItem($"PRSTontrollerScale_{type}", frame, x, y, z, 0, 0, 0));
                            }
                            break;
                        case 0:
                            for (int i = 0; i < count; i++)
                            {
                                //00 00 00 00 54 74 86 B3 52 4F 2F BE 48 FF 21 40 00 00 00 80 00 00 00 80 00 00 00 80 00 00 00 00 00 00 00 00 00 00 00 00
                                //9A 02 00 00 54 74 86 B3 52 4F 2F BE 48 FF 21 40 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00
                                //35 05 00 00 54 74 86 B3 52 4F 2F BE 48 FF 21 40 00 00 00 80 00 00 00 80 00 00 00 80 00 00 00 00 00 00 00 00 00 00 00 00
                                //f.ReadBytes(0x28);

                                var frame = f.ReadInt32();
                                var x = f.ReadSingle();
                                var y = f.ReadSingle();
                                var z = f.ReadSingle();
                                var u12 = f.ReadSingle();
                                var u22 = f.ReadSingle();
                                var u32 = f.ReadSingle();
                                var u42 = f.ReadInt32();
                                var u52 = f.ReadInt32();
                                var u62 = f.ReadInt32();
                                //Console.WriteLine($"PRSTontrollerScale_{type}: {Mainobj.Name} Id: {id} Frame: {frame,-6 } x: {x} y:{y} z:{z} value:{u12}/{u22}/{u32}/{u42}/{u52}/{u62} Pos: {f.BaseStream.Position}");
                                Mainobj.keyframeDataList.Add(new KeyframeDataItem($"PRSTontrollerScale_{type}", frame, x, y, z, u12, u22, u32));
                            }
                            break;
                        default:
                            Console.WriteLine($"!!!NEW CASE PRSTontrollerScale?? type: {type} Pos: {f.BaseStream.Position}");
                            Console.ReadLine();
                            break;
                    }
                }

                //00 00 00 00 40 03 00 00 00 00 00 00 41 03 00 00 00 00 00 00 41 03 00 00 00 00 00
                //00 00 00 00 21 16 00 00 00 00 00 00 22 16 00 00 00 00 00 00 00 00 00 00 00 00 00
                //00 00 00 00 04 0D 00 00 00 00 00 00 05 0D 00 00 00 00 00 00 05 0D 00 00 00 00 00
                //00 00 00 00 A0 0F 00 00 00 00 00 00 A0 0F 00 00 00 00 00 00 A0 0F 00 00 00 00 00
                //00 00 00 00 19 41 00 00 00 00 00 00 1A 41 00 00 00 00 00 00 1A 41 00 00 00 00 00
                //00 00 00 00 00 00 00 00 00 00 00 00 81 22 00 00 00 00 00 00 00 00 00 00 00 00 00
                var StartPosition = f.ReadInt32();
                var EndPosition = f.ReadInt32();
                var StartAngleFoot = f.ReadInt32();
                var EndAngleFoot = f.ReadInt32();
                var StartScale = f.ReadInt32();
                var EndScale = f.ReadInt32();
            }
            //AA 47 2B 06 FF 2F FloatTontroller uv動畫
            else if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0x2B && flag[3] == 0x06 && flag[4] == 0xFF && flag[5] == 0x2F)
            {
                id = f.ReadInt16();
                Mainobj.Properties[$"FloatTontroller_{valueName}"] = id.ToString();
                //00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 E8 03 00 00 
                var u1 = f.ReadInt32();
                var _loopCount = f.ReadInt32();
                var u3 = f.ReadInt32();
                var u4 = f.ReadInt32();
                var u5 = f.ReadSingle();
                var u6 = f.ReadInt32();
                var startTime = f.ReadInt32();
                var endTime = f.ReadInt32();
                Console.WriteLine($"{Mainobj.Name}: {valueName}: Id: {id} value: {u1}/{_loopCount}/{u3}/{u4}/{u5}/{u6}/{startTime}/{endTime} Pos: {f.BaseStream.Position}");
                var check = f.ReadBytes(0x2);
                if (check[0] == 0xBB && check[1] == 0x27)
                {
                    id = f.ReadInt16();
                    if (CopyChildList.TryGetValue(id, out var Copy))
                    {
                        List<KeyframeDataItem> retrievedList = KeyframeListSerializer.Deserialize(Copy.Item2);
                        foreach (var item in retrievedList)
                            Mainobj.keyframeDataList.Add(item);
                        Console.WriteLine($"Copied FloatTontroller_{Mainobj.Name} Id: {id}");
                    }
                    else
                    {
                        Console.WriteLine($"aa 27 copy not found!");
                        Console.ReadLine();
                    }
                }
                else if (check[0] == 0xAA && check[1] == 0x27)
                {
                    id = f.ReadInt16();
                    var tempObj = new PartObj();
                    var type = f.ReadInt32();
                    var count = f.ReadInt32();
                    switch (type)
                    {
                        case 3://Bezier_Float()
                            for (int i = 0; i < count; i++)
                            {
                                int time = f.ReadInt32();
                                float value = f.ReadSingle();
                                if (valueName.Contains("opacity"))
                                    value *= 100;
                                Console.WriteLine($"{Mainobj.Name}(Bezier): {valueName} Id: {id} time: {time} value: {value}");
                                Mainobj.keyframeDataList.Add(new KeyframeDataItem(valueName, time, value, 0, 0, 0, 0, type));
                                tempObj.keyframeDataList.Add(new KeyframeDataItem(valueName, time, value, 0, 0, 0, 0, type));
                            }
                            break;
                        case 0://Linear_Float()
                            for (int i = 0; i < count; i++)
                            {
                                int time = f.ReadInt32();
                                float value = f.ReadSingle();
                                float leftSlop = f.ReadSingle();
                                float rightSlop = f.ReadSingle();
                                if (valueName.Contains("opacity"))
                                    value *= 100;
                                Console.WriteLine($"{Mainobj.Name}(Linear): {valueName} Id: {id} time: {time} value: {value} / {leftSlop} / {rightSlop}");
                                Mainobj.keyframeDataList.Add(new KeyframeDataItem(valueName, time, value, 0, 0, 0, 0, type));
                                tempObj.keyframeDataList.Add(new KeyframeDataItem(valueName, time, value, 0, 0, 0, 0, type));
                            }
                            break;
                        default:
                            Console.WriteLine($"!!! FloatTontroller case {type}");
                            Console.ReadLine();
                            break;
                    }
                    CopyChildList[id] = ("keyframeDataList", KeyframeListSerializer.Serialize(tempObj.keyframeDataList));//給BB 47 材質複用
                }
            }
            //AA 47 60 05 AB 24 IntTontroller
            else if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0x60 && flag[3] == 0x05 && flag[4] == 0xAB && flag[5] == 0x24)
            {
                id = f.ReadInt16();
                Mainobj.Name = "IntTontroller";
                Mainobj.Properties[$"IntTontrollerID"] = id.ToString();
                var u1 = f.ReadInt32();
                var _loopCount = f.ReadInt32();
                var StartAngle = f.ReadInt32();
                var EndAngle = f.ReadInt32();
                var u5 = f.ReadSingle();
                var u6 = f.ReadInt32();
                var startTime = f.ReadInt32();
                var endTime = f.ReadInt32();
                Console.WriteLine($"IntTontrollerHeader: Id: {id} value: {u1}/{_loopCount}/{StartAngle}/{EndAngle}/{u5}/{u6}/{startTime}/{endTime} Pos: {f.BaseStream.Position}");

                var Check = f.ReadBytes(0x2); // 1
                if (Check[0] == 0xBB && Check[1] == 0x27)
                {
                    id = f.ReadInt16();
                    Console.WriteLine($"Copied IntTontroller Id: {id}");
                    Console.ReadLine();
                }
                else if (Check[0] == 0xAA && Check[1] == 0x27)
                {
                    id = f.ReadInt16();
                    var type = f.ReadInt32();
                    var count = f.ReadInt32();
                    switch (type)
                    {
                        case 3://Bezier_Float()
                            for (int i = 0; i < count; i++)
                            {
                                int time = f.ReadInt32();
                                var value = f.ReadInt32();
                                if (valueName.Contains("opacity"))
                                    value *= 100;
                                Console.WriteLine($"{Mainobj.Name}(Bezier): {valueName} Id: {id} time: {time} value: {value}");
                                Mainobj.keyframeDataList.Add(new KeyframeDataItem(valueName, time, value, 0, 0, 0, 0, type));
                            }
                            break;
                        case 0://Linear_Float()
                            for (int i = 0; i < count; i++)
                            {
                                int time = f.ReadInt32();
                                float value = f.ReadSingle();
                                float leftSlop = f.ReadSingle();
                                float rightSlop = f.ReadSingle();
                                if (valueName.Contains("opacity"))
                                    value *= 100;
                                Console.WriteLine($"{Mainobj.Name}(Linear): {valueName} Id: {id} time: {time} value: {value} / {leftSlop} / {rightSlop}");
                                Mainobj.keyframeDataList.Add(new KeyframeDataItem(valueName, time, value, leftSlop, rightSlop, 0, 0, type));
                            }
                            break;
                        default:
                            Console.WriteLine($"!!! FloatTontroller case {type}");
                            Console.ReadLine();
                            break;
                    }
                    count = f.ReadInt32();
                    for (int i = 0; i < count; i++)
                    {
                        var u11 = f.ReadInt32();
                        Console.WriteLine($"IntTontroller unknow: {u11}");
                    }
                    //CopyChildList[id] = ("keyframeDataList", KeyframeListSerializer.Serialize(tempObj.keyframeDataList));//給BB 47 材質複用
                }
            }
            //AA 47 3B 06 E9 30 MorphTontroller
            else if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0x3B && flag[3] == 0x06 && flag[4] == 0xE9 && flag[5] == 0x30)
            {
                id = f.ReadInt16();
                //Mainobj.Properties[$"MorphTontrollerID"] = id.ToString();
                var u1 = f.ReadInt32();
                var _loopCount = f.ReadInt32();
                var u3 = f.ReadInt32();
                var u4 = f.ReadInt32();
                var u5 = f.ReadSingle();
                var u6 = f.ReadInt32();
                var startTime = f.ReadInt32();
                var endTime = f.ReadInt32();
                Console.WriteLine($"MorphTontrollerHeader: Id: {id} value: {u1}/{_loopCount}/{u3}/{u4}/{u5}/{u6}/{startTime}/{endTime} Pos: {f.BaseStream.Position}");

                var Check = f.ReadBytes(0x2); // 1
                if (Check[0] == 0xBB && Check[1] == 0x27)
                {
                    id = f.ReadInt16();
                    Console.WriteLine($"Copied MorphTontroller Id: {id}");
                    Console.ReadLine();
                }
                else if (Check[0] == 0xAA && Check[1] == 0x27)
                {
                    id = f.ReadInt16();
                    var type = f.ReadInt32();
                    var count = f.ReadInt16();
                    if (f.ReadBoolean())
                    {
                        //變形狀態A
                        switch (type)
                        {
                            case 2:
                                for (int i = 0; i < count; i++)
                                {
                                    float u11 = f.ReadSingle();
                                    float u12 = f.ReadSingle();
                                    float u13 = f.ReadSingle();
                                    Console.WriteLine($"MorphTontroller1: {u11} / {u12} / {u13}");
                                }
                                break;
                            default:
                                Console.WriteLine("wtf2");
                                Console.ReadLine();
                                break;
                        }
                        f.ReadBytes(0x3); //00 00 00

                        Check = f.ReadBytes(0x2); // 2
                        if (Check[0] == 0xBB && Check[1] == 0x27)
                        {
                            id = f.ReadInt16();
                        }
                        else if (Check[0] == 0xAA && Check[1] == 0x27)
                        {
                            id = f.ReadInt16();
                            type = f.ReadInt32();
                            var count2 = f.ReadInt32();
                            switch (type)
                            {
                                case 1:
                                    for (int i = 0; i < count2; i++)
                                    {
                                        float time = f.ReadInt32();
                                        float value = f.ReadSingle();
                                        Console.WriteLine($"MorphTontroller2: time: {time} value: {value}");
                                    }
                                    count2 = f.ReadInt16();
                                    if (f.ReadBoolean())
                                    {
                                        //變形狀態B
                                        for (int i = 0; i < count2; i++)
                                        {
                                            float u11 = f.ReadSingle();
                                            float u12 = f.ReadSingle();
                                            float u13 = f.ReadSingle();
                                            Console.WriteLine($"MorphTontroller3: {u11} / {u12} / {u13}");
                                        }
                                    }
                                    f.ReadBytes(0x3); //00 00 00
                                    break;
                                default:
                                    Console.WriteLine("wtf3");
                                    Console.ReadLine();
                                    break;
                            }
                        }

                        Check = f.ReadBytes(0x2); // 3
                        if (Check[0] == 0xBB && Check[1] == 0x27)
                        {
                            id = f.ReadInt16();
                        }
                        else if (Check[0] == 0xAA && Check[1] == 0x27)
                        {
                            id = f.ReadInt16();
                            type = f.ReadInt32();
                            var count2 = f.ReadInt32();
                            switch (type)
                            {
                                case 1:
                                    for (int i = 0; i < count2; i++)
                                    {
                                        float time = f.ReadInt32();
                                        float value = f.ReadSingle();
                                        Console.WriteLine($"MorphTontroller4: time: {time} value: {value}");
                                    }
                                    break;
                                default:
                                    Console.WriteLine("wtf MorphTontroller4");
                                    Console.ReadLine();
                                    break;
                            }
                        }
                    }
                }
            }
            //AA 47 4B 05 59 23 AlphaProperty
            else if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0x4B && flag[3] == 0x05 && flag[4] == 0x59 && flag[5] == 0x23)
            {
                id = f.ReadInt16();
                //Mainobj.Properties[$"AlphaID"] = id.ToString();
                bool UseBlend = f.ReadBoolean(); //是否啟用混合（透明物體）
                int SourceColorFactor = f.ReadInt32(); //源顏色因子
                int DestinationColorFactor = f.ReadInt32(); //目標顏色因子
                bool UseAlpha = f.ReadBoolean(); //啟用透明
                int AlphaFunction = f.ReadInt32(); //透明度測試函數
                byte AlphaRef = f.ReadByte(); //透明度

                Mainobj.Alpha = new AlphaProperty
                {
                    Id = id,
                    UseBlend = UseBlend,
                    SourceColorFactor = (BlendFactor)SourceColorFactor,
                    DestinationColorFactor = (BlendFactor)DestinationColorFactor,
                    UseAlpha = UseAlpha,
                    AlphaFunction = (CompareFunction)AlphaFunction,
                    AlphaRef = AlphaRef
                };
                CopyList[id] = ("Alpha", Mainobj.Alpha.ToString());//給BB 47 材質複用
                Mainobj.Properties[$"AlphaProperty"] = Mainobj.Alpha.ToString();
                Console.WriteLine(Mainobj.Alpha.ToString());
            }
            //AA 47 45 06 39 32 BackFaceProperty
            else if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0x45 && flag[3] == 0x06 && flag[4] == 0x39 && flag[5] == 0x32)
            {
                id = f.ReadInt16();
                //Mainobj.Properties[$"BackFaceID"] = id.ToString();
                //D3D12_CULL_MODE  不渲染的面
                string GetCullMode(int mode) =>
                    mode == 1 ? "None" :
                    mode == 2 ? "Front" :
                    mode == 3 ? "Back" :
                    $"Unknown({mode})";
                int CullMode = f.ReadInt32();
                Mainobj.Properties[$"BackFaceProperty"] = $"{GetCullMode(CullMode)}";
                CopyList[id] = ("BackFaceProperty", $"{GetCullMode(CullMode)}");//給BB 47 材質複用
                Console.WriteLine($"BackFaceProperty: id: {id} Pos: {f.BaseStream.Position} D3D12_CULL_MODE: {GetCullMode(CullMode)}");
            }
            //AA 47 81 04 AA 19 FogProperty
            else if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0x81 && flag[3] == 0x04 && flag[4] == 0xAA && flag[5] == 0x19)
            {
                id = f.ReadInt16();
                //00 00 00 00 01 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 80 3F
                var FogPropertyMode = f.ReadInt32() == 1 ? "enable" : "disable"; //D3DRS_FOGENABLE
                var FogMode = f.ReadInt32(); // Default: 1 FogVertexMode or FogTableMode
                string GetFogMode(int mode) =>
                    mode == 0 ? "D3DFOG_NONE" :
                    mode == 1 ? "D3DFOG_EXP" :
                    mode == 2 ? "D3DFOG_EXP2" :
                    mode == 3 ? "D3DFOG_LINEAR" :
                    $"Unknown({mode})";
                var FogColor = f.ReadInt32(); // 霧的顏色（32-bit ARGB）
                var FogStart = f.ReadSingle(); // 線性霧起始距離（僅 LINEAR 有效）
                var FogEnd = f.ReadSingle(); // 線性霧結束距離（僅 LINEAR 有效）
                var FogDensity = f.ReadSingle(); // 霧密度（僅 EXP / EXP2 有效）
                Mainobj.Properties[$"FogProperty"] = $"{FogPropertyMode}/{FogMode}/{FogColor}/{FogStart}/{FogEnd}/{FogDensity}";
                Console.WriteLine($"FogProperty: id: {id} Pos: {f.BaseStream.Position} value: {FogPropertyMode}/{GetFogMode(FogMode)}/{FogColor}/{FogStart}/{FogEnd}/{FogDensity}");
            }
            //AA 47 92 04 56 1A MtlProperty
            else if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0x92 && flag[3] == 0x04 && flag[4] == 0x56 && flag[5] == 0x1A)
            {
                //DX9的材质结构 D3DMATERIAL9 包含了 Diffuse（漫反射）、Ambient（环境光）、Specular（镜面反射）、Emissive（自发光）和 Power（镜面高光指数）等成员 。
                id = f.ReadInt16();
                //Mainobj.Properties[$"MtlID"] = id.ToString();
                //02 00 00 00 FF FF FF FF FF FF FF FF FF FF FF FF 00 00 80 3F 00 00 00 00 FF 00 00 00 00
                //02 00 00 00 FF FF FF FF FF FF FF FF FF FF FF FF 00 00 80 3F 00 00 00 00 FF 00 00 00 00
                //02 00 00 00 00 00 00 FF 00 00 00 FF 00 00 00 FF 00 00 80 3F 00 FF FF FF FF 00 00 00
                //00 00 00 00 00 00 00 FF FF FF FF FF E5 E5 E5 FF 00 00 20 41 00 00 00 00 FF 00 00 00
                var type = f.ReadInt32();
                var packedColor = f.ReadInt32();
                byte alpha = (byte)(packedColor >> 24);
                byte blue = (byte)(packedColor >> 16);
                byte green = (byte)(packedColor >> 8);
                byte red = (byte)(packedColor);
                Console.WriteLine($"MtlProperty: Pos: {f.BaseStream.Position} type: {type} RGBA({red}, {green}, {blue}, {alpha})");
                packedColor = f.ReadInt32();
                alpha = (byte)(packedColor >> 24);
                blue = (byte)(packedColor >> 16);
                green = (byte)(packedColor >> 8);
                red = (byte)(packedColor);
                Console.WriteLine($"MtlProperty: Pos: {f.BaseStream.Position} type: {type} RGBA({red}, {green}, {blue}, {alpha})");

                packedColor = f.ReadInt32();
                alpha = (byte)(packedColor >> 24);
                blue = (byte)(packedColor >> 16);
                green = (byte)(packedColor >> 8);
                red = (byte)(packedColor);
                Console.WriteLine($"MtlProperty: Pos: {f.BaseStream.Position} type: {type} RGBA({red}, {green}, {blue}, {alpha})");

                var Power = f.ReadSingle();
                var u6 = f.ReadBoolean();

                packedColor = f.ReadInt32();
                alpha = (byte)(packedColor >> 24);
                blue = (byte)(packedColor >> 16);
                green = (byte)(packedColor >> 8);
                red = (byte)(packedColor);
                Console.WriteLine($"MtlProperty: Pos: {f.BaseStream.Position} type: {type} Power: {Power} v: {u6} RGBA({red}, {green}, {blue}, {alpha})");

                if (f.ReadBoolean())
                {
                    Console.WriteLine($"MtlProperty_debug1");
                }
                if (f.ReadBoolean())
                {
                    Console.WriteLine($"MtlProperty_debug2");
                }
                if (f.ReadBoolean())
                {
                    Console.WriteLine($"MtlProperty_debug3");
                }
                if (f.ReadBoolean())
                {
                    Console.WriteLine($"MtlProperty_debug4");
                }
            }
            //AA 47 96 04 79 1A TexProperty
            else if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0x96 && flag[3] == 0x04 && flag[4] == 0x79 && flag[5] == 0x1A)
            {
                //AA 47 96 04 79 1A 7F 03 01 00 00 00 01 BB 27 C8 00 01 00 00 00 01 00 00 00 02 00 00 00 02 00 00 00 02 00 00 00 01 00 00 00
                id = f.ReadInt16();
                var mainid = id;
                var D3DTextureOp = f.ReadInt32();
                string GetTextureOp(int mode) =>
                    mode == 1 ? "Disable" :
                    mode == 2 ? "SelectARG1" :
                    mode == 3 ? "SelectARG2" :
                    mode == 4 ? "Modulate" :
                    mode == 5 ? "Modulate2X" :
                    mode == 6 ? "Modulate4X" :
                    mode == 7 ? "Add" :
                    mode == 8 ? "AddSIGNED" :
                    mode == 9 ? "AddSIGNED2X" :
                    mode == 10 ? "Subtract" :
                    mode == 11 ? "AddSMOOTH" :
                    mode == 12 ? "BlendDiffuseAlpha" :
                    mode == 13 ? "BlendTextureAlpha" :
                    mode == 14 ? "BlendFACTORAlpha" :
                    mode == 15 ? "BlendTextureAlphaPM" :
                    mode == 16 ? "BlendCurrentAlpha" :
                    mode == 17 ? "PreModulate" :
                    mode == 18 ? "ModulateAlphaAddColor" :
                    mode == 19 ? "ModulateColorAddAlpha" :
                    mode == 20 ? "ModulateINVAlphaAddColor" :
                    mode == 21 ? "ModulateINVColorAddAlpha" :
                    mode == 22 ? "BumpENVMAP" :
                    mode == 23 ? "BumpEnvMapluminance" :
                    mode == 24 ? "DotProduct3" :
                    mode == 25 ? "MultiplyAdd" :
                    mode == 26 ? "Lerp" :
                    $"Unknown({mode})";
                Mainobj.Properties["TexPropertyD3DTextureOp"] = D3DTextureOp.ToString();
                Console.WriteLine($"TexProperty: {Mainobj.Name} id: {id} Pos: {f.BaseStream.Position} D3DTextureOp: {GetTextureOp(D3DTextureOp)}");

                //有5個bool 並且到00 00 80 3F 結束
                if (f.ReadBoolean()) //7.0
                {
                    //AA 27
                    var type = f.ReadBytes(0x2);
                    if (type[0] == 0xBB && type[1] == 0x27)
                    {
                        var MeshId = f.ReadInt16();
                        if (CopyChildList.TryGetValue(MeshId, out var Copy))
                        {
                            Mainobj.Properties["TextureID"] = id.ToString();
                            Mainobj.Properties.Add(Copy.Item1, Copy.Item2);
                            CopyList[id] = (Copy.Item1, Copy.Item2);//複用也要成為模板
                            Console.WriteLine($"Copy Texture({MeshId}) Id: {id} value: {Copy.Item1}/{Copy.Item2}");
                        }
                    }
                    else if (type[0] == 0xAA && type[1] == 0x27)
                    {
                        var MeshId = f.ReadInt16();
                        var TextureName = Encoding.Unicode.GetString(f.ReadBytes(f.ReadInt32() * 2)).Replace("\0", "");
                        Mainobj.Properties["TextureName"] = TextureName;
                        Mainobj.Properties["TextureID"] = id.ToString();
                        if (CopyList.TryGetValue(id, out var tuple2))
                        {
                            tuple2.Item2 += $",TextureName,{TextureName},TextureID,{id.ToString()}";   // 副本追加內容
                            CopyList[id] = tuple2;
                        }
                        else
                        {
                            CopyList[id] = ("TextureName",$"{TextureName},TextureID,{id.ToString()}");//給BB 47 材質複用
                        }
                        CopyChildList[MeshId] = ("TextureName", TextureName);//給BB 47 材質複用

                        Console.WriteLine($"TextureName: {TextureName} Id: {id} Pos: {f.BaseStream.Position} Value: {null}");

                    }
                }
                var uMode = f.ReadInt32(); // 1=Wrap, 2=Mirror, 3=Clamp, 4=Border, 5=MirrorOnce
                var vMode = f.ReadInt32(); // 1=Wrap, 2=Mirror, 3=Clamp, 4=Border, 5=MirrorOnce
                var MinFilter = f.ReadInt32(); // MINFILTER if == 3, MAXANISOTROPY = u9
                var MagFilter = f.ReadInt32();
                var MipFilter = f.ReadInt32();
                var MaxAnisotropy = f.ReadInt32();
                string GetUVMode(int mode) =>
                    mode == 1 ? "Wrap" :
                    mode == 2 ? "Mirror" :
                    mode == 3 ? "Clamp" :
                    mode == 4 ? "Border" :
                    mode == 5 ? "MirrorOnce" :
                    $"Unknown({mode})";
                string GetTextureFilter(int mode) =>
                    mode == 0 ? "None" :
                    mode == 1 ? "Point" :
                    mode == 2 ? "Linear" :
                    mode == 3 ? "Anisotropic" :
                    mode == 6 ? "PyramidalQuad" :
                    mode == 7 ? "GaussianQuad" :
                    mode == 8 ? "ConvolutionMono" :
                    $"Unknown({mode})";
                Console.WriteLine($"TextureMode: {Mainobj.Name} Id: {id} Pos: {f.BaseStream.Position} U: {GetUVMode(uMode)} V: {GetUVMode(vMode)} Filter: {GetTextureFilter(MinFilter)}/{GetTextureFilter(MagFilter)}/{GetTextureFilter(MipFilter)}/{GetTextureFilter(MaxAnisotropy)}");
                Mainobj.Properties.Add("TextureMode", $"{uMode}/{vMode}/{MinFilter}/{MagFilter}/{MipFilter}/{MaxAnisotropy}");
                if (CopyList.TryGetValue(id, out var tuple))
                {
                    tuple.Item2 += $",TextureMode,{uMode}/{vMode}/{MinFilter}/{MagFilter}/{MipFilter}/{MaxAnisotropy}";   // 副本追加內容
                    CopyList[id] = tuple;
                }
                else
                {
                    CopyList[id] = ("TextureMode", $"{uMode}/{vMode}/{MinFilter}/{MagFilter}/{MipFilter}/{MaxAnisotropy}");//給BB 47 材質複用
                }

                if (!Mainobj.Properties.TryGetValue("TextureID", out string TextureID))
                {
                    Console.WriteLine($"TextureID not found?");
                    Console.ReadLine();
                }
                if (f.ReadBoolean())
                    AA47Select(f, $"diffuseMap.coords.U_Offset", Mainobj);
                if (f.ReadBoolean())
                    AA47Select(f, $"diffuseMap.coords.V_Offset", Mainobj);
                if (f.ReadBoolean())
                    AA47Select(f, $"diffuseMap.coords.U_Tiling", Mainobj);
                if (f.ReadBoolean())
                    AA47Select(f, $"diffuseMap.coords.V_Tiling", Mainobj);
                if (f.ReadBoolean())
                    AA47Select(f, $"diffuseMap.coords.W_Angle", Mainobj);

                if (CopyList.TryGetValue(mainid, out tuple))
                {
                    tuple.Item2 += $",keyframeDataList,{KeyframeListSerializer.Serialize(Mainobj.keyframeDataList)}";   // 副本追加內容
                    CopyList[mainid] = tuple;
                }
                else
                {
                    CopyList[mainid] = ("keyframeDataList", KeyframeListSerializer.Serialize(Mainobj.keyframeDataList));//給BB 47 材質複用
                }

                //透明度
                Mainobj.Properties.Add("TextureAlpha", f.ReadSingle().ToString());

                //AlphaTontroller
                if (f.ReadBoolean())
                    AA47Select(f, $"opacity", Mainobj);

                //Property
                if (f.ReadBoolean()) //9
                {
                    //AA 27 / BB 27
                    var check = f.ReadBytes(0x2);
                    if (check[0] == 0xBB && check[1] == 0x27)
                    {
                        id = f.ReadInt16();
                        if (CopyChildList.TryGetValue(id, out var Copy))
                        {
                            Mainobj.Properties["TexturePropertyID"] = id.ToString();
                            Mainobj.Properties.Add(Copy.Item1, Copy.Item2);
                            CopyChildList[id] = (Copy.Item1, Copy.Item2);//複用也要成為模板
                            Console.WriteLine($"Copied TexturePropertyID: {id}");
                        }
                    }
                    else if (check[0] == 0xAA && check[1] == 0x27)
                    {
                        id = f.ReadInt16();
                        var PropertyList = ParseProperty(f);
                        Console.WriteLine($"Tree: {f.BaseStream.Position}\r\n{PrintPropertyTree(PropertyList)}");
                        Mainobj.Properties["TexturePropertyID"] = id.ToString();
                        Mainobj.Properties["TextureProperty"] = PrintPropertyTree(PropertyList);
                        CopyChildList[id] = ("TextureProperty", PrintPropertyTree(PropertyList));//給BB 27 材質複用
                    }
                }
            }
            //AA 47 34 06 67 30 ColorTontroller
            else if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0x34 && flag[3] == 0x06 && flag[4] == 0x67 && flag[5] == 0x30)
            {
                id = f.ReadInt16();
                //00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 1D 09 00 00
                var u1 = f.ReadInt32();
                var _loopCount = f.ReadInt32();
                var u3 = f.ReadInt32();
                var u4 = f.ReadInt32();
                var u5 = f.ReadInt32();
                var u6 = f.ReadInt32();
                var startTime = f.ReadInt32();
                var endTime = f.ReadInt32();

                Console.WriteLine($"ColorTontroller: {Mainobj.Name} Id: {id} value: {u1}/{_loopCount}/{u3}/{u4}/{u5}/{u6}/{startTime}/{endTime} Pos:{f.BaseStream.Position}");

                //AA 27 / BB 27
                var check = f.ReadBytes(0x2);
                if (check[0] == 0xBB && check[1] == 0x27)
                {
                    id = f.ReadInt16();
                    Console.WriteLine($"Copied ColorTontroller Id: {id}");
                    Console.ReadLine();
                }
                else if (check[0] == 0xAA && check[1] == 0x27)
                {
                    id = f.ReadInt16();
                    switch (f.ReadInt32()) //03 00 00 00 / 00 00 00 00
                    {
                        case 3://NoEasingFloatKeyframe
                            int count = f.ReadInt32();
                            for (int i = 0; i < count; i++)
                            {
                                //f.ReadBytes(0x8);
                                int time = f.ReadInt32();
                                float value = f.ReadSingle();
                            }
                            break;
                        case 2://CubicAltFloatKeyframe
                            count = f.ReadInt32();
                            for (int i = 0; i < count; i++)
                            {
                                //f.ReadBytes(0x8);
                                int time = f.ReadInt32();
                                float value = f.ReadSingle();
                                float x1 = f.ReadSingle();
                                float x2 = f.ReadSingle();
                                float x3 = f.ReadSingle();
                            }
                            break;
                        case 1://LinearFloatKeyframe
                            count = f.ReadInt32();
                            for (int i = 0; i < count; i++)
                            {
                                //f.ReadBytes(0x8);
                                int time = f.ReadInt32();
                                float value = f.ReadSingle();
                            }
                            break;
                        case 0://CubicFloatKeyframe
                            count = f.ReadInt32();
                            for (int i = 0; i < count; i++)
                            {
                                //00 00 00 00 00 00 00 00 00 00 00 80 00 00 00 00
                                //4D 01 00 00 00 00 00 00 00 00 00 00 00 00 00 00
                                //f.ReadBytes(0x10);
                                int time = f.ReadInt32();
                                float value = f.ReadSingle();
                                float leftSlop = f.ReadSingle();
                                float rightSlop = f.ReadSingle();
                            }
                            break;
                        default:
                            Console.WriteLine("!!! new case??");
                            f.ReadBytes(0x20);
                            break;
                    }

                }

                //Property
                if (f.ReadBoolean()) //9
                {
                    //AA 27 / BB 27
                    check = f.ReadBytes(0x2);
                    if (check[0] == 0xBB && check[1] == 0x27)
                    {
                        id = f.ReadInt16();
                        if (CopyChildList.TryGetValue(id, out var Copy))
                        {
                            Mainobj.Properties["ColorTontrollerID"] = id.ToString();
                            Mainobj.Properties.Add(Copy.Item1, Copy.Item2);
                            CopyChildList[id] = (Copy.Item1, Copy.Item2);//複用也要成為模板
                            Console.WriteLine($"Copied ColorTontrollerID: {id}");
                        }
                    }
                    else if (check[0] == 0xAA && check[1] == 0x27)
                    {
                        id = f.ReadInt16();
                        var PropertyList = ParseProperty(f);
                        Console.WriteLine($"Tree: {f.BaseStream.Position}\r\n{PrintPropertyTree(PropertyList)}");
                        //Mainobj.Properties["ColorTontrollerID"] = id.ToString();
                        Mainobj.Properties["ColorTontrollerProperty"] = PrintPropertyTree(PropertyList);
                        CopyChildList[id] = ("ColorTontrollerProperty", PrintPropertyTree(PropertyList));//給BB 27 材質複用
                    }
                }
            }
            //AA 47 05 05 9C 1F ToonProperty
            else if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0x05 && flag[3] == 0x05 && flag[4] == 0x9C && flag[5] == 0x1F)
            {
                id = f.ReadInt16();
                Mainobj.Properties[$"ToonID"] = id.ToString();
                //01 01 01 00 00 00 04 00 00 00 FF FF FF FF 00 00 80 3F 00 00 00 00 02 00 00 00 00 00 00 00 00 00 00 FF 00 00 00 7F

                var u1 = f.ReadByte() == 1 ? "enable":"disable"; //1
                var u2 = f.ReadByte(); //0 啟用輪廓描邊?
                int u3 = f.ReadInt32(); //1 1~3 階光照（1=只有亮/暗兩級）
                int u4 = f.ReadInt32(); //4 描邊粗細（像素單位，4 很常見）
                int u5 = f.ReadInt32(); //-1 可能是舊版顏色，現已被覆蓋
                var u6 = f.ReadSingle(); //1 整體亮度增益（1.0 = 正常）
                var u7 = f.ReadSingle(); //0.015625 輪廓檢測閾值（0.0 = 最敏感）
                var u8 = f.ReadInt32(); //2 先畫背面（描邊），再畫正面
                var u9 = f.ReadInt32(); //flags?
                var packedColor = f.ReadInt32(); //ARGB 0xFF000000 = 黑色描邊
                byte alpha = (byte)(packedColor >> 24);
                byte blue = (byte)(packedColor >> 16);
                byte green = (byte)(packedColor >> 8);
                byte red = (byte)(packedColor);
                Console.WriteLine($"ToonProperty: Pos: {f.BaseStream.Position} RGBA({red}, {green}, {blue}, {alpha})");

                var u10 = f.ReadSingle(); //透明度?
                Console.WriteLine($"ToonProperty: value: {u1}/{u2}/{u3}/{u4}/{u5}/{u6}/{u7}/{u8}/{u9}/{packedColor}/{u10} id: {id} Pos: {f.BaseStream.Position}");
            }
            //AA 47 FC 04 4B 1F WireProperty
            else if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0xFC && flag[3] == 0x04 && flag[4] == 0x4B && flag[5] == 0x1F)
            {
                id = f.ReadInt16();
                Mainobj.Properties[$"WireID"] = id.ToString();
                var FillMode = f.ReadByte();//00
                string GetFillMode(int mode) =>
                    mode == 0 ? "FillPoint" :
                    mode == 1 ? "Wireframe" :
                    mode == 2 ? "Solid" :
                    $"Unknown({mode})";

                Console.WriteLine($"WireProperty: Id: {id} Mode: {GetFillMode(FillMode)} Pos: {f.BaseStream.Position}");
                CopyList[id] = ("WireProperty", $"{GetFillMode(FillMode)}");//給BB 47 材質複用
            }
            //AA 47 DC 04 E9 1D ZBufProperty
            else if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0xDC && flag[3] == 0x04 && flag[4] == 0xE9 && flag[5] == 0x1D)
            {
                id = f.ReadInt16();
                Mainobj.Properties[$"ZBufPropertyID"] = id.ToString();
                //04 00 00 00 00
                //04 00 00 00 01
                var DepthFunction = f.ReadInt32();
                var EnableDepthWrite = f.ReadBoolean();
                string GetDepthFunctionMode(int mode) =>
                    mode == 1 ? "Never" :
                    mode == 2 ? "Less" :
                    mode == 3 ? "Equal" :
                    mode == 4 ? "LessEqual" :
                    mode == 5 ? "Greater" :
                    mode == 6 ? "NotEqual" :
                    mode == 7 ? "GreaterEqual" :
                    mode == 8 ? "Always" :
                    $"Unknown({mode})";
                Console.WriteLine($"ZBufProperty: Id: {id} Value: {GetDepthFunctionMode(DepthFunction)}/{EnableDepthWrite} Pos: {f.BaseStream.Position}");
                Mainobj.Properties[$"ZBufProperty"] = $"{DepthFunction}/{(EnableDepthWrite ? '1' : '0')}";
                CopyList[id] = ("ZBufProperty", $"{DepthFunction}/{(EnableDepthWrite ? '1' : '0')}");//給BB 47 材質複用
            }
            //AA 47 66 06 9D 35 DirectionalLight
            else if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0x66 && flag[3] == 0x06 && flag[4] == 0x9D && flag[5] == 0x35)
            {
                id = f.ReadInt16();
                Mainobj = StructurePRS(f);
                Mainobj.Name = "DirectionalLight_" + Mainobj.Name;
                Modelattr(f, Mainobj);
                var LightType = f.ReadInt32();
                //C4 80 80 3B 00 00 00 FF EE F9 E3 FF EE F9 E3 FF 01
                f.ReadBytes(0x11);
                Console.WriteLine($"DirectionalLight: 0x11 pass");
            }
            //AA 47 02 04 A2 15 PointLight
            else if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0x02 && flag[3] == 0x04 && flag[4] == 0xA2 && flag[5] == 0x15)
            {
                id = f.ReadInt16();
                Mainobj = StructurePRS(f);
                Mainobj.Name = "PointLight_" + Mainobj.Name;
                Modelattr(f,Mainobj);
                var LightType = f.ReadInt32();
                //C4 80 80 3B 00 00 00 FF EE F9 E3 FF EE F9 E3 FF 01
                //C4 80 80 3B 00 00 00 FF FF FF FF FF FF FF FF FF 01 00 00 80 3F 00 00 00 00 00 00 00 00
                f.ReadBytes(0x1D);
                Console.WriteLine($"PointLight: 0x1D pass");
            }
            //AA 47 58 05 DF 23 NtTexProperty
            else if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0x58 && flag[3] == 0x05 && flag[4] == 0xDF && flag[5] == 0x23)
            {
                id = f.ReadInt16();
                var TextureChannelCount = f.ReadInt16();
                Console.WriteLine($"NtTexProperty: {TextureChannelCount}/{f.ReadInt16()}");

                for (int i = 0; i < TextureChannelCount; i++)
                {
                    //AA 47 AA 05 73 2A TextureChannel
                    AA47Select(f, "",Mainobj);
                }
                Console.WriteLine($"NtTexProperty pos: {f.BaseStream.Position}");
                //Property
                if (f.ReadBoolean()) //9
                {
                    //AA 27 / BB 27
                    var check = f.ReadBytes(0x2);
                    if (check[0] == 0xBB && check[1] == 0x27)
                    {
                        id = f.ReadInt16();
                        if (CopyChildList.TryGetValue(id, out var Copy))
                        {
                            Mainobj.Properties["TexturePropertyID"] = id.ToString();
                            Mainobj.Properties.Add(Copy.Item1, Copy.Item2);
                            CopyChildList[id] = (Copy.Item1, Copy.Item2);//複用也要成為模板
                            Console.WriteLine($"Copied TexturePropertyID: {id}");
                        }
                    }
                    else if (check[0] == 0xAA && check[1] == 0x27)
                    {
                        id = f.ReadInt16();
                        var PropertyList = ParseProperty(f);
                        Console.WriteLine($"Tree: {f.BaseStream.Position}\r\n{PrintPropertyTree(PropertyList)}");
                        Mainobj.Properties["TexturePropertyID"] = id.ToString();
                        Mainobj.Properties["TextureProperty"] = PrintPropertyTree(PropertyList);
                        CopyChildList[id] = ("TextureProperty", PrintPropertyTree(PropertyList));//給BB 27 材質複用
                    }
                }
                else
                {
                    Console.WriteLine();
                    //var u3 = f.ReadBoolean();
                    //Console.WriteLine($"NtTexProperty3: {u3}");
                    //if (u3 == true)
                    //{

                    //    Console.WriteLine("wtf u3");
                    //    Console.ReadLine();
                    //}
                }

                var u1 = f.ReadBoolean();
                var u2 = f.ReadBoolean();
                Console.WriteLine($"NtTexProperty2: {u1}/{u2}");

            }
            //AA 47 AA 05 73 2A TextureChannel
            else if (flag[0] == 0xAA && flag[1] == 0x47 && flag[2] == 0xAA && flag[3] == 0x05 && flag[4] == 0x73 && flag[5] == 0x2A)
            {
                id = f.ReadInt16();
                //00 00 00 00 00 00 80 3F 01 00 00 00
                //00 00 00 00 00 00 80 3F 04 00 00 00
                f.ReadBytes(0x8);
                var Channel = f.ReadInt32();
                Console.WriteLine($"TextureChannel: {Channel}");

                if (f.ReadBoolean())
                {
                    //AA 27 / BB 27
                    var check = f.ReadBytes(0x2);
                    if (check[0] == 0xBB && check[1] == 0x27)
                    {
                        var MeshId = f.ReadInt16();
                        if (CopyChildList.TryGetValue(MeshId, out var Copy))
                        {
                            //多通道貼圖 默認使用第一張
                            if (!Mainobj.Properties.ContainsKey(Copy.Item1))
                            {
                                Mainobj.Properties.Add(Copy.Item1, Copy.Item2);
                                Mainobj.Properties["TextureID"] = id.ToString();
                            }
                            CopyList[id] = (Copy.Item1, Copy.Item2);//複用也要成為模板
                            Console.WriteLine($"Copy Texture({MeshId}) Id: {id} value: {Copy.Item1}/{Copy.Item2}");
                        }
                    }
                    else if (check[0] == 0xAA && check[1] == 0x27)
                    {
                        var MeshId = f.ReadInt16();
                        var TextureName = Encoding.Unicode.GetString(f.ReadBytes(f.ReadInt32() * 2)).Replace("\0", "");
                        Mainobj.Properties["TextureName"] = TextureName;
                        Mainobj.Properties["TextureID"] = id.ToString();
                        if (CopyList.TryGetValue(id, out var tuple2))
                        {
                            tuple2.Item2 += $",TextureName,{TextureName},TextureID,{id.ToString()}";   // 副本追加內容
                            CopyList[id] = tuple2;
                        }
                        else
                        {
                            CopyList[id] = ("TextureName", $"{TextureName},TextureID,{id.ToString()}");//給BB 47 材質複用
                        }
                        CopyChildList[MeshId] = ("TextureName", TextureName);//給BB 47 材質複用

                        Console.WriteLine($"TextureName: {TextureName} Id: {id} Pos: {f.BaseStream.Position}");
                    }
                    //01 00 00 00 01 00 00 00 02 00 00 00 02 00 00 00 02 00 00 00 01 00 00 00
                    //03 00 00 00 03 00 00 00 02 00 00 00 02 00 00 00 02 00 00 00 01 00 00 00
                    var uMode = f.ReadInt32(); // 1=Wrap, 2=Mirror, 3=Clamp, 4=Border, 5=MirrorOnce
                    var vMode = f.ReadInt32(); // 1=Wrap, 2=Mirror, 3=Clamp, 4=Border, 5=MirrorOnce
                    var MinFilter = f.ReadInt32(); // MINFILTER if == 3, MAXANISOTROPY = u9
                    var MagFilter = f.ReadInt32();
                    var MipFilter = f.ReadInt32();
                    var MaxAnisotropy = f.ReadInt32();

                    //00 00 00 00 00 00 00 80 3F 00
                    if (f.ReadBoolean())
                        AA47Select(f, $"diffuseMap.coords.U_Offset", Mainobj);
                    if (f.ReadBoolean())
                        AA47Select(f, $"diffuseMap.coords.V_Offset", Mainobj);
                    if (f.ReadBoolean())
                        AA47Select(f, $"diffuseMap.coords.U_Tiling", Mainobj);
                    if (f.ReadBoolean())
                        AA47Select(f, $"diffuseMap.coords.V_Tiling", Mainobj);
                    if (f.ReadBoolean())
                        AA47Select(f, $"diffuseMap.coords.W_Angle", Mainobj);

                    //透明度
                    var TextureAlpha = f.ReadSingle();
                    Console.WriteLine($"TextureAlpha: {TextureAlpha}");

                    //AlphaTontroller
                    if (f.ReadBoolean())
                        AA47Select(f, $"opacity", Mainobj);
                }
                else
                {
                    Console.WriteLine();
                }

            }
            //BB 47
            else if (flag[0] == 0xBB && flag[1] == 0x47)
            {
                f.BaseStream.Seek(-0x4,SeekOrigin.Current);
                id = f.ReadInt16();
                if (CopyList.TryGetValue(id, out var Copy))
                {
                    CopyList[id] = (Copy.Item1, Copy.Item2);//複用也要成為模板
                    //拆分property
                    Dictionary<string, string> dict = new Dictionary<string, string>();
                    var parts = Copy.Item2.Split(',');
                    if (parts.Length > 0)
                    {
                        dict[Copy.Item1] = parts[0];
                        for (int i = 1; i < parts.Length - 1; i += 2)
                            dict[parts[i]] = parts[i + 1];
                    }
                    foreach (var kv in dict)
                    {
                        switch (kv.Key)
                        {
                            case "keyframeDataList":
                                var sb = new StringBuilder();
                                List<KeyframeDataItem> retrievedList = KeyframeListSerializer.Deserialize(kv.Value)
                                .GroupBy(item => item.ToString()) // Group by the full string representation
                                .Where(group => group.Count() == 1)
                                .SelectMany(group => group) // SelectMany 将单元素组展开为单个元素
                                .ToList();
                                var allSameGroup = retrievedList
                                    .GroupBy(item => new { item.Value6, item.Type }) // Group by both Value6 and Type
                                    .ToList()
                                    .FirstOrDefault(g => g.Count() == retrievedList.Count); // Find the group that has all items
                                string type = "Linear_Float()";
                                if (allSameGroup != null && retrievedList.Count == allSameGroup.Count())
                                {
                                    switch (retrievedList[1].Value6)
                                    {
                                        case 3:
                                            type = "Bezier_Float()";
                                            //Console.ReadLine();
                                            break;
                                        case 0:
                                            type = "Linear_Float()";
                                            //Console.ReadLine();
                                            break;
                                    }
                                    var ValueType = retrievedList.Last()
                                                     .ToString()
                                                     .Split('~');
                                    var endTime = float.Parse(
                                        retrievedList.Last()
                                                     .ToString()
                                                     .Split('~')[1],
                                        System.Globalization.CultureInfo.InvariantCulture);
                                    sb.AppendLine($"meditMaterials[1] = sceneMaterials[\"{Mainobj.Name}_{id}_mat\"]\r\nset animate on");
                                    sb.AppendLine($"meditMaterials[1].{ValueType[0]}.controller = {type}");
                                    foreach (var item in retrievedList)
                                    {
                                        sb.AppendLine($"sliderTime = {(int)Math.Round(((float)item.Time / 1000) * 30, MidpointRounding.AwayFromZero)}f;meditMaterials[1].{ValueType[0]} = {item.Value1};");
                                        Mainobj.keyframeDataList.Add(item);
                                    }
                                    sb.AppendLine($"set animate off");
                                    //Console.WriteLine($"---- 3dmax 腳本動畫 -----\r\n{sb.ToString()}");
                                    _sb.AppendLine(sb.ToString());
                                }
                                break;
                            case "Alpha":
                                Mainobj.Alpha = AlphaProperty.Parse(kv.Value);
                                break;
                            default:
                                Mainobj.Properties[kv.Key] = kv.Value;//給BB 47 材質複用
                                if (kv.Key == "TextureName")
                                    Mainobj.Properties["TextureID"] = id.ToString();//給BB 47 材質複用
                                break;
                        }
                        Console.WriteLine($"Copied BB 47:{kv.Key}/{kv.Value} Id: {id}");
                    }
                }
                else
                {
                    Console.WriteLine($"CopyList not found! Id: {id}");
                    Console.ReadLine();
                }
            }
            // 未知对象类型，输出警告信息
            else
            {
                Console.WriteLine($"AA 47 UNKNOW: {flag[0]:X2} {flag[1]:X2} {flag[2]:X2} {flag[3]:X2} {flag[4]:X2} {flag[5]:X2} Pos: {f.BaseStream.Position - 6}");
                Console.ReadLine();
            }
            return Mainobj;
        }
        private static PartObj Modelattr(BinaryReader f, PartObj obj)
        {
            f.ReadBytes(0x21);
            //道具裡很多是true
            if (f.ReadBoolean())
            {
                Console.WriteLine($"{obj.Name} 第一個屬性true");
            }
            //AA 47 67 05 0D 25 預留? 給下面 提前進位
            if (f.ReadBoolean())//1
                AA47Select(f, "", obj);
            //AA 47 67 05 0D 25 VisTontroller 控制物件顯示/隱藏、遮擋、事件觸發可視化
            if (f.ReadBoolean())//2
                AA47Select(f, "", obj);
            //AA 47 2A 05 4B 22 PRSTontroller 控制物件位置、旋轉、縮放（動畫）
            if (f.ReadBoolean()) //3
                AA47Select(f, "", obj);
            //AA 47 4B 05 59 23 AlphaProperty
            if (f.ReadBoolean()) // 4
                AA47Select(f, "", obj);
            //AA 47 45 06 39 32 BackFaceProperty
            if (f.ReadBoolean()) // 5
                AA47Select(f, "", obj);
            //AA 47 81 04 AA 19 FogProperty
            if (f.ReadBoolean()) // 6
                AA47Select(f, "", obj);
            //AA 47 92 04 56 1A MtlProperty
            if (f.ReadBoolean()) // 7
                AA47Select(f, "", obj);
            //材質相關 TexProperty / ColorTontroller 
            if (f.ReadBoolean()) // 8
                AA47Select(f, "", obj);
            //ToonProperty
            if (f.ReadBoolean()) //9
                AA47Select(f, "", obj);
            //WireProperty
            if (f.ReadBoolean()) //10
                AA47Select(f, "", obj);
            //ZBufProperty
            if (f.ReadBoolean()) //11
                AA47Select(f, "", obj);

            //_additionalProp
            if (f.ReadBoolean()) //12
            {
                //AA 27 / BB 27
                var check = f.ReadBytes(0x2);
                if (check[0] == 0xBB && check[1] == 0x27)
                {
                    id = f.ReadInt16();
                    if (CopyChildList.TryGetValue(id, out var Copy))
                    {
                        obj.Properties["_additionalPropID"] = id.ToString();
                        obj.Properties.Add(Copy.Item1, Copy.Item2);
                        CopyChildList[id] = (Copy.Item1, Copy.Item2);//複用也要成為模板
                        Console.WriteLine($"Copied Id: {id}");
                    }
                }
                else if (check[0] == 0xAA && check[1] == 0x27)
                {
                    id = f.ReadInt16();
                    var PropertyList = ParseProperty(f);
                    Console.WriteLine($"_additionalProp: {f.BaseStream.Position}\r\n{PrintPropertyTree(PropertyList)}");
                    obj.Properties["_additionalPropID"] = id.ToString();
                    obj.Properties["_additionalProp"] = PrintPropertyTree(PropertyList);
                    CopyChildList[id] = ("_additionalProp", PrintPropertyTree(PropertyList));//給BB 27 材質複用
                }
            }

            //AA 47 58 05 DF 23 NtTexProperty
            if (f.ReadBoolean()) //13
                AA47Select(f, "", obj);

            if (f.ReadBoolean()) //14
                AA47Select(f, "", obj);

            //Console.WriteLine();
            //if (f.ReadBoolean()) //15
            //    AA47Select(f, "", obj);

            //if (f.ReadBoolean()) //16??
            //    AA47Select(f, "", obj);


            //var aa = f.ReadInt32();
            //if (aa == 1)
            //{
            //    //D3 9A 4D 3B 00 00 00 FF FF FF EA FF FF FF EA FF 01 00 00 80 3F 00 00 00 00 00 00 00 00
            //    f.ReadBytes(0x1D);
            //    //00 00 80 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 3F 4C 19 5D 45 C6 14 8E 45 FD 99 27 44 00 00 80 3F 00 00 80 3F 00 00 80 3F 99 76 96 7E 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 EE E3 6C 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 01 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00

            //    f.ReadBytes(0x85);
            //}
            //else if (aa == 0)
            //{
            //    //00 00
            //    //f.ReadBytes(0x2);
            //    Console.WriteLine();
            //}
            //else
            //{
            //    Console.WriteLine();
            //}
            return obj;
        }
        public static PartObj ReadMesh(BinaryReader f, bool isToonSkinned = false)
        {
            short id = f.ReadInt16();
            PartObj obj = StructurePRS(f);
            obj = Modelattr(f, obj);
            if (obj.Name != "face")
            {
                var alphaBias = f.ReadSingle();//透明度?
                Console.WriteLine($"{obj.Name}: alphaBias: {alphaBias}");
            }

            byte[] flag = f.ReadBytes(2);
            if (flag[0] == 0xAA && flag[1] == 0x27)
            {
                id = f.ReadInt16();

                List<float[]> vertices = new List<float[]>();
                List<float[]> uvs = new List<float[]>();
                List<int[]> indices = new List<int[]>();
                List<int[]> uvindices = new List<int[]>();
                List<int[]> adjacency = new List<int[]>();
                List<float[]> normals = new List<float[]>();

                int verticescount = f.ReadInt32();
                if (isToonSkinned)
                {
                    List<VertexWeight> weights = new List<VertexWeight>();
                    // ToonSkinned format
                    for (int i = 0; i < verticescount; i++)
                    {
                        vertices.Add(new float[] { f.ReadSingle(), f.ReadSingle(), f.ReadSingle() });
                        normals.Add(new float[] { f.ReadSingle(), f.ReadSingle(), f.ReadSingle() });
                        
                        //蒙皮權重表
                        var w = new VertexWeight();
                        w.BoneIndex1 = f.ReadInt16();
                        w.BoneIndex2 = f.ReadInt16();
                        w.Weight1 = f.ReadSingle();
                        w.Weight2 = f.ReadSingle();
                        weights.Add(w);
                        //Console.WriteLine($"Bone: {w.BoneIndex1} {w.BoneIndex2} {w.Weight1} {w.Weight2}");
                    }
                    obj.Weights = weights;
                }
                else
                {
                    for (int i = 0; i < verticescount; i++)
                        vertices.Add(new float[] { f.ReadSingle(), f.ReadSingle(), f.ReadSingle() });

                    int normalcount = f.ReadInt32();
                    for (int i = 0; i < normalcount; i++)
                        normals.Add(new float[] { f.ReadSingle(), f.ReadSingle(), f.ReadSingle() });
                }
                int uvcount = f.ReadInt32();
                for (int i = 0; i < uvcount; i++)
                {
                    short UvVertexIndex = f.ReadInt16();   // 渲染顶点索引
                    short controlPointIndex = f.ReadInt16(); // 原始控制点索引（共享几何点）
                    float x = f.ReadSingle();
                    float y = 1 - f.ReadSingle();
                    uvs.Add(new float[] { x, y });
                    //Console.WriteLine($"{obj.Name} uv: {UvVertexIndex} {controlPointIndex} {x} {y}");
                }

                int structsLength = f.ReadInt32();
                for (int i = 0; i < structsLength; i++)
                {
                    // ---- vt ----
                    int vt1 = f.ReadUInt16();
                    int vt2 = f.ReadUInt16();
                    int vt3 = f.ReadUInt16();
                    uvindices.Add(new[] { vt1, vt2, vt3 });
                    //Console.WriteLine($"uvindices {vt1} {vt2} {vt3}");

                    // ---- triangle adjacency table 三角形邻接表 轮廓检测 ----
                    int t1 = f.ReadUInt16();
                    int t2 = f.ReadUInt16();
                    int t3 = f.ReadUInt16();
                    adjacency.Add(new[] { t1, t2, t3 });
                    //Console.WriteLine($"adjacency? {t1} {t2} {t3}");

                    // ---- v ----
                    int v1 = f.ReadUInt16() + 1;
                    int v2 = f.ReadUInt16() + 1;
                    int v3 = f.ReadUInt16() + 1;
                    indices.Add(new[] { v1, v2, v3 });
                    //Console.WriteLine($"indices {v1} {v2} {v3}");

                    // ---- unknown ---- 全是0
                    var u1 = f.ReadUInt16();
                    //Console.WriteLine(u1);
                }

                obj.Vertices = vertices;
                obj.Uvs = uvs;
                obj.Indices = indices;
                obj.Uvindices = uvindices;
                //obj.Normal = normals;
            }
            else
            {
                Console.WriteLine($"MESH ERROR:{flag[0]:X2} {flag[1]:X2}");
                Console.ReadLine();
            }
            return obj;
        }
        public static PartObj ReadTrackMesh(BinaryReader f, bool isStrip = false)
        {
            id = f.ReadInt16();
            short MeshId = 0;
            PartObj obj = StructurePRS(f);
            obj.Properties.Add("MeshType", isStrip ? "ReTriStrip" : "ReTriList");//給BB 27 材質複用
            obj = Modelattr(f, obj);
            if (obj.Name != "face")
            {
                var alphaBias = f.ReadSingle();
                Console.WriteLine($"{obj.Name}: alphaBias: {alphaBias}");
            }

            //AA 27 01 00 到達模型開始位置
            var flag = f.ReadBytes(0x2);
            MeshId = f.ReadInt16();
            if (flag[0] == 0xBB && flag[1] == 0x27)
            {
                Console.WriteLine($"---MeshName: MeshId:{MeshId} Copy Mesh!");
                obj.Vertices = ModelList[MeshId].Vertices;
                obj.Normal = ModelList[MeshId].Normals;
                obj.Uvs = ModelList[MeshId].Uvs;
                obj.Indices = ModelList[MeshId].Indices;
                return obj;
            }
            obj.Properties.Add("ModelID", MeshId.ToString());//給BB 27 材質複用


            List<float[]> vertices = new List<float[]>();
            List<float[]> tangent = new List<float[]>();
            List<float[]> uvs = new List<float[]>();
            List<int[]> faces = new List<int[]>();

            //模型點線面
            long lenSeek = f.BaseStream.Position;//模型Vertices開始位置
            int VertLen = f.ReadInt16();
            if (VertLen < 0 | VertLen > int.MaxValue)
                Console.WriteLine($"ERR: VertLen: {VertLen} Pos: {lenSeek}");

            var HasVertice = f.ReadBoolean();
            if (HasVertice)
                for (int i = 0; i < VertLen; i++)
                    vertices.Add(new float[] { f.ReadSingle(), f.ReadSingle(), f.ReadSingle() });
            else
                Console.WriteLine($"Not Vertice: Index: {lenSeek}");

            //可能是顶点切线（Tangent）
            var Tangent = f.ReadBoolean();
            if (Tangent)
                for (int i = 0; i < VertLen; i++)
                    tangent.Add(new float[] { f.ReadSingle(), f.ReadSingle(), f.ReadSingle() });
            //if (Tangent)
            //{
            //    Console.WriteLine(obj.Name);
            //    for (int i = 0; i < VertLen; i++)
            //    {
            //        Console.WriteLine($"ver: {vertices[i][0]} / {vertices[i][1]} / {vertices[i][2]}");
            //        Console.WriteLine($"tangent: {tangent[i][0]} / {tangent[i][1]} / {tangent[i][2]}");
            //    }
            //    Console.WriteLine();
            //}
            long FFSeek = f.BaseStream.Position;// 似乎是材質使用了wrap 而不是clamp的時候才有
            var IsUnknow = f.ReadBoolean(); // 00/01 FF FF FF FF
            if (IsUnknow)
            {
                for (int i = 0; i < VertLen; i++)
                {
                    var u1 = f.ReadUInt16();
                    var u2 = f.ReadUInt16();
                    if (u1 != u2 || u1 != 65535)
                    {
                        //wtf ff 32896 / 65408
                        Console.WriteLine($"wtf ff {u1} / {u2}");
                        //Console.ReadLine();
                    }
                }
            }

            bool flipV = !obj.keyframeDataList.Any(x => x.Type.Contains("diffuseMap.coords"));
            var UVCount = f.ReadInt16();
            for (int i = 0; i < UVCount; i++)
            {
                for (int j = 0; j < VertLen; j++)
                {
                    float u = f.ReadSingle();
                    float v = f.ReadSingle();
                    //只存儲第一個uv
                    if (i == 0)
                        uvs.Add(new float[] { u, flipV ? 1 - v : v });
                }
            }
            //AA 47 3B 06 E9 30 MorphTontroller
            if (f.ReadBoolean())
                AA47Select(f, "", obj);

            long facesSeek = f.BaseStream.Position;
            var FacesLen = f.ReadUInt16();
            if (FacesLen <= 0 || FacesLen > short.MaxValue)
                Console.WriteLine($"ERR: FacesLen: {FacesLen} Pos: {facesSeek}");

            // 讀取所有索引（并转换为1基）
            ushort[] indices = new ushort[FacesLen];
            for (int i = 0; i < FacesLen; i++)
                indices[i] = (ushort)(f.ReadUInt16() + 1);

            //直接實現法線反轉
            bool BackFaceProperty = false;
            obj.Properties.TryGetValue("BackFaceProperty", out string value);
            if (value == "Back") BackFaceProperty = true;
            ushort a, b, c;
            if (!isStrip)
            {
                // Triangle List 模式
                for (int i = 0; i < indices.Length; i += 3)
                {
                    a = indices[i];
                    b = indices[i + 1];
                    c = indices[i + 2];

                    if (a != b && b != c && a != c)
                    {
                        if (BackFaceProperty)
                            faces.Add(new int[] { c, b, a });
                        else
                            faces.Add(new int[] { a, b, c });
                    }
                }
                if (BackFaceProperty) obj.Properties.Remove("BackFaceProperty");
            }
            else
            {
                // Triangle Strip 模式
                for (int i = 2; i < indices.Length; i++)
                {
                    if (i % 2 == 0)
                    {
                        a = indices[i - 2];
                        b = indices[i - 1];
                        c = indices[i];
                    }
                    else
                    {
                        a = indices[i - 1];
                        b = indices[i - 2];
                        c = indices[i];
                    }

                    if (a != b && b != c && a != c)
                    {
                        if (BackFaceProperty)
                        {
                            //faces.Add(new int[] { c, b, a });// 有的會反轉失敗
                            faces.Add(new int[] { a, b, c });
                        }
                        else
                            faces.Add(new int[] { a, b, c });
                    }
                }
            }
            obj.Vertices = vertices;
            //obj.Normal = tangent;
            obj.Uvs = uvs;
            obj.Indices = faces;
            Console.WriteLine($"---MeshName: Id: {id} MeshId: {MeshId} VertLen: {VertLen} FacesLen: {FacesLen} Pos: {f.BaseStream.Position}");
            //模型數據單獨存儲
            ModelList[MeshId] = (vertices, tangent, uvs, faces);
            return obj;
        }
        public static string PrintPropertyTree(PropertyNode node, int indent = 0)
        {
            if (node == null) return "";

            StringBuilder sb = new StringBuilder();
            string prefix = new string(' ', indent * 2);

            // 主节点行
            sb.AppendLine($"{prefix}- {node.Name} : {node.Value}");

            // 显示 Attributes（如果有）
            if (node.Attributes?.Count > 0)
                foreach (var attr in node.Attributes)
                    sb.AppendLine($"{prefix}  [{attr.Key} = \"{attr.Value}\"]");

            // 递归子节点
            if (node.Children?.Count > 0)
                foreach (var child in node.Children)
                    sb.Append(PrintPropertyTree(child, indent + 1));

            return sb.ToString();
        }
        public static PropertyNode ParseProperty(BinaryReader f)
        {
            string name = Encoding.Unicode.GetString(f.ReadBytes(f.ReadInt32() * 2)).Replace("\0", "");
            string desc = Encoding.Unicode.GetString(f.ReadBytes(f.ReadInt32() * 2)).Replace("\0", "");

            int attrCount = f.ReadInt32();
            var attributes = new Dictionary<string, string>();
            for (int i = 0; i < attrCount; i++)
            {
                string key = Encoding.Unicode.GetString(f.ReadBytes(f.ReadInt32() * 2)).Replace("\0", "");
                string value = Encoding.Unicode.GetString(f.ReadBytes(f.ReadInt32() * 2)).Replace("\0", "");
                attributes[key] = value;
            }

            int childCount = f.ReadInt32();
            var children = new List<PropertyNode>();
            for (int i = 0; i < childCount; i++)
                children.Add(ParseProperty(f));

            return new PropertyNode
            {
                Name = name,
                Value = $"\"{desc}\"",
                Attributes = attributes,
                Children = children
            };
        }
        public static PartObj StructurePRS(BinaryReader f)
        {
            var obj = new PartObj();
            obj.Name = Encoding.Unicode.GetString(f.ReadBytes(f.ReadInt32() * 2)).Replace("\0", "");

            var numberOfChild = f.ReadInt16(); //01 00
            var unknow = f.ReadInt16(); //98 00
            for (int z = 0; z < numberOfChild; z++)
                obj.Child.Add(AA47Select(f, "", obj));
            Vector3 scaleX = new Vector3(f.ReadSingle(), f.ReadSingle(), f.ReadSingle());
            Vector3 scaleY = new Vector3(f.ReadSingle(), f.ReadSingle(), f.ReadSingle());
            Vector3 scaleZ = new Vector3(f.ReadSingle(), f.ReadSingle(), f.ReadSingle());
            obj.ScaleBase = new Vector3[] { scaleX, scaleY, scaleZ };
            obj.Coord = new float[] { f.ReadSingle(), f.ReadSingle(), f.ReadSingle() };
            obj.Scale = new float[] { f.ReadSingle(), f.ReadSingle(), f.ReadSingle() };
            obj.Bbmin = new float[] { f.ReadSingle(), f.ReadSingle(), f.ReadSingle() };
            obj.Bbmax = new float[] { f.ReadSingle(), f.ReadSingle(), f.ReadSingle() };

            return obj;
        }
        // 通用的模式匹配方法
        private static bool SeekToPattern(BinaryReader f, byte[][] patterns)
        {
            const int bufferSize = 1024;
            byte[] buffer = new byte[bufferSize];
            long startPosition = f.BaseStream.Position;
            long maxPatternLength = patterns.Max(p => p.Length);

            while (f.BaseStream.Position < f.BaseStream.Length)
            {
                // 读取缓冲区
                long currentPos = f.BaseStream.Position;
                long remainingBytes = f.BaseStream.Length - currentPos;
                int bytesToRead = (int)Math.Min(bufferSize, remainingBytes);
                int bytesRead = f.Read(buffer, 0, bytesToRead);

                if (bytesRead == 0) break;

                // 在缓冲区中查找模式
                for (int i = 0; i <= bytesRead - maxPatternLength; i++)
                {
                    foreach (var pattern in patterns)
                    {
                        if (i + pattern.Length <= bytesRead && MatchPattern(buffer, i, pattern))
                        {
                            // 找到匹配，定位到模式开始位置
                            f.BaseStream.Seek(currentPos + i, SeekOrigin.Begin);
                            return true;
                        }
                    }
                }

                // 检查是否已经到达文件末尾
                if (f.BaseStream.Position >= f.BaseStream.Length)
                {
                    break;
                }

                // 回退一些字节以避免跨缓冲区边界的模式被遗漏
                // 确保不会回退到起始位置之前，避免无限循环
                long backtrackAmount = Math.Min(maxPatternLength - 1, f.BaseStream.Position - startPosition);
                if (backtrackAmount > 0)
                {
                    f.BaseStream.Seek(-backtrackAmount, SeekOrigin.Current);
                }
                else
                {
                    // 如果无法回退，说明已经到达搜索区域的末尾
                    break;
                }
            }

            return false; // 未找到任何模式
        }

        // 检查缓冲区中指定位置是否匹配模式
        private static bool MatchPattern(byte[] buffer, int startIndex, byte[] pattern)
        {
            if (startIndex + pattern.Length > buffer.Length)
                return false;

            for (int i = 0; i < pattern.Length; i++)
            {
                if (buffer[startIndex + i] != pattern[i])
                    return false;
            }
            return true;
        }
        // 为空的dummy对象创建小立方体几何体
        private static void CreateEmptyDummyGeometry(StreamWriter writer, PartObj obj)
        {
            writer.WriteLine($"# ===== 空对象: {obj.Name} =====");
            writer.WriteLine($"# 类型: 空对象 - 显示为小立方体");
            writer.WriteLine($"# 位置: ({obj.Coord[0]:F6}, {obj.Coord[1]:F6}, {obj.Coord[2]:F6})");
            writer.WriteLine($"# 缩放: ({obj.Scale[0]:F6}, {obj.Scale[1]:F6}, {obj.Scale[2]:F6})");
            writer.WriteLine();

            // 创建对象的组和对象
            writer.WriteLine($"g {obj.Name}");
            writer.WriteLine($"o {obj.Name}");

            // 创建一个小立方体来代表空对象的位置
            float size = 0.05f; // 立方体大小
            float x = obj.Coord[0];
            float y = obj.Coord[1];
            float z = obj.Coord[2];

            // 创建8个顶点的立方体
            float[][] cubeVertices = new float[][]
            {
                new float[] { x - size, y - size, z - size }, // 0
                new float[] { x + size, y - size, z - size }, // 1
                new float[] { x + size, y + size, z - size }, // 2
                new float[] { x - size, y + size, z - size }, // 3
                new float[] { x - size, y - size, z + size }, // 4
                new float[] { x + size, y - size, z + size }, // 5
                new float[] { x + size, y + size, z + size }, // 6
                new float[] { x - size, y + size, z + size }  // 7
            };

            // 写入顶点
            foreach (float[] vertex in cubeVertices)
            {
                writer.WriteLine($"v {vertex[0]:F6} {vertex[1]:F6} {vertex[2]:F6}");
            }

            // 创建简单的UV坐标
            float[][] cubeUVs = new float[][]
            {
                new float[] { 0.0f, 0.0f },
                new float[] { 1.0f, 0.0f },
                new float[] { 1.0f, 1.0f },
                new float[] { 0.0f, 1.0f }
            };

            foreach (float[] uv in cubeUVs)
            {
                writer.WriteLine($"vt {uv[0]:F6} {uv[1]:F6}");
            }

            // 创建法线
            float[][] cubeNormals = new float[][]
            {
                new float[] { 0.0f, 0.0f, -1.0f }, // 前面
                new float[] { 0.0f, 0.0f, 1.0f },  // 后面
                new float[] { 0.0f, -1.0f, 0.0f }, // 底面
                new float[] { 0.0f, 1.0f, 0.0f },  // 顶面
                new float[] { -1.0f, 0.0f, 0.0f }, // 左面
                new float[] { 1.0f, 0.0f, 0.0f }   // 右面
            };

            foreach (float[] normal in cubeNormals)
            {
                writer.WriteLine($"vn {normal[0]:F6} {normal[1]:F6} {normal[2]:F6}");
            }

            // 创建12个三角形面（立方体的6个面，每个面2个三角形）
            // 使用正确的顶点顺序和法线方向
            string[] cubeFaces = new string[]
            {
                // 前面 (z-) - 逆时针顺序
                "f 1/1/1 2/2/1 3/3/1",
                "f 1/1/1 3/3/1 4/4/1",
                // 后面 (z+) - 顺时针顺序
                "f 5/1/2 7/3/2 6/2/2",
                "f 5/1/2 8/4/2 7/3/2",
                // 底面 (y-) - 逆时针顺序
                "f 1/1/3 5/2/3 2/3/3",
                "f 2/3/3 5/2/3 6/4/3",
                // 顶面 (y+) - 顺时针顺序
                "f 3/1/4 7/3/4 4/2/4",
                "f 4/2/4 7/3/4 8/4/4",
                // 左面 (x-) - 逆时针顺序
                "f 1/1/5 4/2/5 5/3/5",
                "f 5/3/5 4/2/5 8/4/5",
                // 右面 (x+) - 顺时针顺序
                "f 2/1/6 6/2/6 3/3/6",
                "f 3/3/6 6/2/6 7/4/6"
            };

            foreach (string face in cubeFaces)
            {
                writer.WriteLine(face);
            }
            writer.WriteLine();
        }

        /// <summary>
        /// 它是一種用於檢查數據完整性的快速哈希演算法，比 CRC32 簡單，常見於像是 zlib、PNG 等壓縮格式中。
        /// ToRoad取字节，然后用这个二进制就是49 02 DE 07
        /// </summary>
        /// <param name="src"></param>
        /// <returns></returns>
        public static uint Adler32(string input)
        {
            const uint MOD = 65521;
            uint a = 0; // ⚠️ 关键：从 0 开始
            uint b = 0;
            byte[] bytes = System.Text.Encoding.ASCII.GetBytes(input);

            foreach (byte c in bytes)
            {
                a = (a + c) % MOD;
                b = (b + a) % MOD;
            }

            return (b << 16) | a;
        }
        public static void PrintAdler32Results(params string[] inputs)
        {
            foreach (string s in inputs)
            {
                uint adler = Adler32(s);
                // 转为小端字节（x86/x64 默认就是小端，但显式处理更安全）
                byte[] leBytes = BitConverter.GetBytes(adler);
                if (!BitConverter.IsLittleEndian)
                    Array.Reverse(leBytes); // 确保是小端序

                string hexStr = string.Join(" ", leBytes.Select(b => $"{b:X2}"));
                Console.WriteLine($"{s} = {hexStr}");
            }
        }
    }
    public static class ObjPrinter
    {
        public static void PrintObjTree(List<PartObj> objs, int depth = 0)
        {
            foreach (var obj in objs)
                PrintObj(obj, depth);
        }
        private static void PrintObj(PartObj obj, int depth)
        {
            string indent = new string(' ', depth * 2);
            Console.WriteLine($"{indent}Name: {obj.Name}");

            // 打印各种数组（只有非空时才显示）
            PrintFloatArray2D("Vertices", obj.Vertices, depth + 1);
            PrintFloatArray2D("Uvs", obj.Uvs, depth + 1);
            //PrintIntArray2D("Indices", obj.Indices, depth + 1);
            //PrintIntArray2D("Uvindices", obj.Uvindices, depth + 1);
            //PrintFloatArray2D("Tangent", obj.Tangent, depth + 1);
            //PrintIntArray("Normalindice", obj.Normalindice, depth + 1);
            PrintFloatArray("Coord", obj.Coord, depth + 1);

            PrintVector3Array("ScaleBase", obj.ScaleBase, depth + 1);
            PrintFloatArray("Scale", obj.Scale, depth + 1);

            PrintFloatArray("Bbmax", obj.Bbmax, depth + 1);
            PrintFloatArray("Bbmin", obj.Bbmin, depth + 1);

            if (obj.Child != null && obj.Child.Count > 0)
            {
                Console.WriteLine($"{new string(' ', (depth + 1) * 2)}Child[{obj.Child.Count}]");
                PrintObjTree(obj.Child, depth + 2); // 增加更多缩进以体现层级
            }
        }
        // List<float[]> → 如 Vertices, Uvs, Normals
        private static void PrintFloatArray2D(string name, List<float[]> array, int depth)
        {
            if (array == null || array.Count == 0) return;
            string indent = new string(' ', depth * 2);

            if (name == "Vertices" || name == "Uvs" || name == "Indices" || name == "Uvindices" || name == "Normals" || name == "Normalindice")
            {
                Console.WriteLine($"{indent}{name}: {array.Count}");
            }
            else
            {
                var values = string.Join(" / ", array.ConvertAll(vec => string.Join(",", vec)));
                Console.WriteLine($"{indent}{name}: {values}");
            }
        }
        // float[] → 如 Coord, Scale, Rotation 等
        private static void PrintFloatArray(string name, float[] array, int depth)
        {
            if (array == null || array.Length == 0) return;
            string indent = new string(' ', depth * 2);
            var values = string.Join(",", array);
            Console.WriteLine($"{indent}{name}: {values}");
        }

        // Vector3[] → ScaleBase
        private static void PrintVector3Array(string name, Vector3[] array, int depth)
        {
            if (array == null || array.Length == 0) return;
            string indent = new string(' ', depth * 2);
            var values = string.Join(" / ", Array.ConvertAll(array, v => $"{v.X},{v.Y},{v.Z}"));
            Console.WriteLine($"{indent}{name}: {values}");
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
        public static float Dot(Vector3 a, Vector3 b)
        {
            return a.X * b.X + a.Y * b.Y + a.Z * b.Z;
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
    public static class KeyframeListSerializer
    {
        // 分隔符定义
        private const char ITEM_SEPARATOR = '|'; // 分隔不同的 KeyframeDataItem

        // 将 List<KeyframeDataItem> 序列化为一个单一的字符串
        public static string Serialize(List<KeyframeDataItem> keyframeList)
        {
            if (keyframeList == null || !keyframeList.Any()) // Check for null or empty list
                return string.Empty; // Or return a specific marker like "EMPTY"

            // 将列表中的每个 KeyframeDataItem 转换为字符串，然后用 ITEM_SEPARATOR 连接
            var itemStrings = keyframeList.Select(item => item.ToString()).ToArray();
            return string.Join(ITEM_SEPARATOR.ToString(), itemStrings);
        }

        // 从字符串反序列化为 List<KeyframeDataItem>
        public static List<KeyframeDataItem> Deserialize(string serializedString)
        {
            if (string.IsNullOrEmpty(serializedString))
                return new List<KeyframeDataItem>(); // Return an empty list for empty input

            var result = new List<KeyframeDataItem>();
            string[] itemStrings = serializedString.Split(ITEM_SEPARATOR);

            foreach (string itemString in itemStrings)
            {
                if (string.IsNullOrEmpty(itemString)) continue; // Skip potential empty strings from trailing separators

                var item = KeyframeDataItem.FromString(itemString);
                if (item != null) // Only add non-null items
                    result.Add(item);
            }

            return result;
        }
    }
    public class PartObj
    {
        public string Name { get; set; }
        public List<float[]> Vertices { get; set; }
        public List<float[]> Uvs { get; set; }
        public List<int[]> Uvindices { get; set; }
        public List<int[]> Indices { get; set; }
        public List<float[]> Normal { get; set; }
        public List<int[]> NormalIndices { get; set; }
        public List<PartObj> Child { get; set; }
        public float[] Coord { get; set; }
        public Vector3[] ScaleBase { get; set; }
        public Matrix4 BindPoseMatrix { get; set; }
        public float[] Scale { get; set; }
        public float[] Bbmax { get; set; }
        public float[] Bbmin { get; set; }
        public Dictionary<string, string> Properties { get; set; }

        public List<KeyframeDataItem> keyframeDataList = new List<KeyframeDataItem>();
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
            Normal = new List<float[]>(); //vn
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
            sb.AppendLine($"  Normals: {Normal?.Count ?? 0}");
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
                var mergedChild = new PartObj{ Name = animationParts[0].Child[i].Name };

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
