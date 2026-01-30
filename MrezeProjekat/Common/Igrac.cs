using System;
using System.IO;

namespace Common
{
    public enum TipPrijave { Igrac, Posmatrac }

    [Serializable]
    public class Igra
    {
        public string ImePrvog { get; set; } = "";
        public string ImeDrugog { get; set; } = "";
        public int Trajanje { get; set; }
        public int DuzinaReci { get; set; }
        public int BrojDozvoljenihGresaka { get; set; }
        public int TcpPort { get; set; }

        public byte[] Serialize()
        {
            using (MemoryStream ms = new MemoryStream())
            {
                BinaryWriter bw = new BinaryWriter(ms);
                bw.Write(ImePrvog ?? "");
                bw.Write(ImeDrugog ?? "");
                bw.Write(Trajanje);
                bw.Write(DuzinaReci);
                bw.Write(BrojDozvoljenihGresaka);
                bw.Write(TcpPort);
                return ms.ToArray();
            }
        }

        public static Igra Deserialize(byte[] data)
        {
            using (MemoryStream ms = new MemoryStream(data))
            {
                BinaryReader br = new BinaryReader(ms);
                return new Igra
                {
                    ImePrvog = br.ReadString(),
                    ImeDrugog = br.ReadString(),
                    Trajanje = br.ReadInt32(),
                    DuzinaReci = br.ReadInt32(),
                    BrojDozvoljenihGresaka = br.ReadInt32(),
                    TcpPort = br.ReadInt32()
                };
            }
        }
    }

    [Serializable]
    public class Igrac
    {
        public string Ime { get; set; } = "";
        public string KorisnickoIme { get; set; } = "";
        public string IPAdresa { get; set; } = "";
        public int Port { get; set; }
        public TipPrijave Tip { get; set; }

        public byte[] Serialize()
        {
            using (MemoryStream ms = new MemoryStream())
            {
                BinaryWriter bw = new BinaryWriter(ms);
                bw.Write(Ime ?? "");
                bw.Write(KorisnickoIme ?? "");
                bw.Write(IPAdresa ?? "");
                bw.Write(Port);
                bw.Write((int)Tip);
                return ms.ToArray();
            }
        }

        public static Igrac Deserialize(byte[] data)
        {
            using (MemoryStream ms = new MemoryStream(data))
            {
                BinaryReader br = new BinaryReader(ms);
                return new Igrac
                {
                    Ime = br.ReadString(),
                    KorisnickoIme = br.ReadString(),
                    IPAdresa = br.ReadString(),
                    Port = br.ReadInt32(),
                    Tip = (TipPrijave)br.ReadInt32()
                };
            }
        }
    }
}