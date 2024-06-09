using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace Trv2Obj
{
    class Program
    {
        public static string path = @"D:\game\PopKart\M01\Unpack\track_gold_I01\track - 複製.1s";
        public static string Savepath = @"C:\Users\LuoHui-acer\Desktop\map\test\";
        public static int count;
        public static long seek;
        public static StringBuilder sb = new StringBuilder();
        static void Main(string[] args)
        {
            Console.WriteLine("Converting...");
            string hex = FileToHex(path);
            String regular = @"[0-9A-Z][0-9A-Z] [0-9A-Z][0-9A-Z] 00 [0-9A-Z][0-9A-Z] [0-9A-Z][0-9A-Z] [0-9A-Z][0-9A-Z] 00 00 00 00 00 00 00 00 00 [0-9A-Z][0-9A-Z] [0-9A-Z][0-9A-Z] 00 00 00 00 00 00 00 00 00 00 AA 27";
            //Console.WriteLine(hex);
            Match m = new Regex(regular).Match(hex);

            FileStream fs = File.Open(path, FileMode.Open, FileAccess.Read);
            BinaryReader br = new BinaryReader(fs);

            sb.Append("#Export 1s to obj By LuoHui\r\n");
            while (m.Success)
            {
                seek = Convert.ToInt64(m.Index / 3);
                //Console.WriteLine(seek+0xA + ":" + (m.Index / 3).ToString("X6"));
                ModelData(seek, fs, br);
                //进行下一次匹配.
                m = m.NextMatch();
            }

            //WriteFile(sb.ToString());
            fs.Close();
            Console.WriteLine("Saved! Models: " + count);

            /*
            Console.WriteLine("int " + br.ReadInt32());+4
            Console.WriteLine("long " + br.ReadInt64());+8
            Console.WriteLine("short " + br.ReadInt16());+2
            Console.WriteLine("string " + br.ReadString());
            Console.WriteLine("float " + br.ReadSingle());+4
            */
            Console.Read();
        }
        public static string ModelData(long seek, FileStream fs, BinaryReader br)
        {
            string Vertices = "";
            string UV = "";
            string Faces = "";
            
            //跳轉位置
            fs.Seek(seek + 31, SeekOrigin.Begin);
            long lenSeek = fs.Position;//模型Vertices開始位置
            //Console.WriteLine("start fs.Position " + lenSeek);
            //Console.WriteLine("len " + len);

            //Console.WriteLine("short " + br.ReadInt16());
            int len = br.ReadInt16();//Vertices 數量
            br.ReadBytes(1);//unknow 01

            if (len > 50000)
            {
                Console.WriteLine(fs.Position);
                Console.WriteLine(count);
                Console.Read();
            }
            sb.Append("g name" + count + "\r\ns 1\r\n");
            for (int i = 0; i < len; i++)
            {
                string x = br.ReadSingle().ToString("F4");
                string y = br.ReadSingle().ToString("F4");
                string z = br.ReadSingle().ToString("F4");
                Vertices +=$"v {x} {z} {y}\r\n";
                //Vertices += $"v {x} {y} {z}\r\n";

                //fs.Seek(fs.Position + 0x10, SeekOrigin.Begin);
                //Console.WriteLine("start2 fs.Position " + fs.Position);
                /*
                Console.WriteLine("UV float " + br.ReadSingle().ToString("F4"));
                Console.WriteLine("UV float " + br.ReadSingle().ToString("F4"));
                */
                //UV += "vt " + br.ReadSingle().ToString("F4") + " " + br.ReadSingle().ToString("F4") + "\r\n";

                //fs.Seek(fs.Position + 0x8, SeekOrigin.Begin);
            }
            br.ReadInt32();// +4
            for (int i = 0; i < len; i++)
            {
                UV += "vt " + br.ReadSingle().ToString("F4") + " " + br.ReadSingle().ToString("F4") + "\r\n";
            }
            br.ReadBytes(1);//unknow 01
            long facesSeek = fs.Position;
            int FacesLen = br.ReadInt16() / 3;
            //Console.WriteLine("facesSeek fs.Position " + facesSeek);
            //Console.WriteLine("Faces len " + FacesLen);

            for (int i = 0; i < FacesLen; i++)
            {
                Faces += "f  ";
                for (int j = 0; j < 3; j++)
                {
                    string face = (br.ReadInt16() + 1).ToString();
                    Faces += face + "/" + face;
                    if (j!=2)
                    {
                        Faces += " ";
                    }
                    else
                    {
                        Faces += "\r\n";
                    }
                    //Console.WriteLine("Faces " + br.ReadInt16());
                }
            }

            sb.Append("#len:" + len + " Position:" + lenSeek + "\r\n");
            sb.Append(Vertices+"\r\n");
            sb.Append(UV + "\r\n");
            sb.Append("#Faces len:" + FacesLen + " Position:" + facesSeek + "\r\n");
            sb.Append(Faces + "\r\n");

            //Console.WriteLine(sb.ToString());
            WriteFile(sb.ToString());
            sb.Clear();
            ++count;
            return null;
        }

        public static String FileToHex(String path)
        {
            try
            {
                if (File.Exists(path))
                {
                    FileStream fs = new FileStream(path, FileMode.Open, FileAccess.Read);
                    byte[] hexs = new byte[fs.Length];
                    int count = fs.Read(hexs, 0, hexs.Length);

                    StringBuilder builder = new StringBuilder();
                    foreach (byte value in hexs)
                    {
                        String hexVal = Convert.ToString(value, 16).ToUpper();
                        if (hexVal.Length == 1) builder.Append("0");
                        builder.Append(hexVal).Append(" ");
                    }
                    fs.Close();
                    return builder.ToString();
                }
                else
                {
                    Console.WriteLine("Couldn't find file: " + path);
                    return "";
                }
            }
            catch (Exception e)
            {
                Console.WriteLine("File ERR: " + e);
                return "";
            }

        }

        public static void WriteFile(String write)
        {
            try
            {
                FileStream fs = new FileStream(Savepath + "1s_" + count + ".obj", FileMode.Create, FileAccess.Write);
                byte[] data = Encoding.UTF8.GetBytes(write);
                fs.Write(data, 0, data.Length);
                fs.Close();
                //Console.WriteLine("File Saved " + FileSave + FilePath.Split('\\')[FilePath.Split('\\').Length - 1] + "\r\n");
            }
            catch (Exception e)
            {
                Console.WriteLine(e + "\r\n");
            }
        }

    }
}
