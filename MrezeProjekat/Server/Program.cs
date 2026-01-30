using Common;
using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

class Program
{
    static string tajnaRec = "PROGRAMIRANJE"; 
    static char[] maskiranaRec;
    static List<char> iskoriscenaSlova = new List<char>();

    static List<Socket> sviKlijenti = new List<Socket>();
    static List<Socket> aktivniIgraci = new List<Socket>();

    static Dictionary<Socket, int> greske = new Dictionary<Socket, int>();
    static Dictionary<Socket, int> tacnaSlova = new Dictionary<Socket, int>();
    static Dictionary<Socket, int> bodoviPodrske = new Dictionary<Socket, int>();
    static Dictionary<Socket, int> budzetPosmatraca = new Dictionary<Socket, int>();

    static int N = 2; 

    static void Main(string[] args)
    {
        Console.Title = "SERVER";
        Console.WriteLine("SERVER POKRENUT");
        maskiranaRec = new string('_', tajnaRec.Length).ToCharArray();

        UdpClient udpServer = new UdpClient(9000);
        List<IPEndPoint> udpKlijentiEP = new List<IPEndPoint>();
        List<Igrac> prijavljeniIgraci = new List<Igrac>();

        Console.WriteLine($"Cekam {N} igraca putem UDP-a na portu 9000...");

        while (prijavljeniIgraci.Count < N)
        {
            IPEndPoint ep = new IPEndPoint(IPAddress.Any, 0);
            byte[] data = udpServer.Receive(ref ep);
            Igrac novi = Igrac.Deserialize(data);

            prijavljeniIgraci.Add(novi);
            udpKlijentiEP.Add(ep);
            Console.WriteLine($"-> Registrovan igrac: {novi.KorisnickoIme} sa {ep}");
        }

        int tcpPort = 10000;
        Igra paramsIgre = new Igra
        {
            DuzinaReci = tajnaRec.Length,
            BrojDozvoljenihGresaka = 5,
            TcpPort = tcpPort
        };
        byte[] pBytes = paramsIgre.Serialize();

        foreach (var ep in udpKlijentiEP)
        {
            udpServer.Send(pBytes, pBytes.Length, ep);
        }

        TcpListener tcpListener = new TcpListener(IPAddress.Any, tcpPort);
        tcpListener.Start();
        Console.WriteLine($"TCP Server slusa na {tcpPort}. Igra pocinje!");

        bool igraAktivna = true;
        while (igraAktivna)
        {
            
            if (tcpListener.Pending())
            {
                Socket s = tcpListener.AcceptSocket();
                s.Blocking = false; 
                sviKlijenti.Add(s);

                
                if (aktivniIgraci.Count < N)
                {
                    aktivniIgraci.Add(s);
                    greske[s] = 0;
                    tacnaSlova[s] = 0;
                    bodoviPodrske[s] = 0;
                    Console.WriteLine("TCP: Povezan IGRAC.");
                    s.Send(Encoding.UTF8.GetBytes("Uloga: IGRAC. Pogadjajte slova!\n"));
                }
                else
                {
                    budzetPosmatraca[s] = 5;
                    Console.WriteLine("TCP: Povezan POSMATRAC.");
                    s.Send(Encoding.UTF8.GetBytes("Uloga: POSMATRAC. Glasajte brojem 1 ili 2.\n"));
                }
                BroadkastujStanje();
            }

            
            for (int i = 0; i < sviKlijenti.Count; i++)
            {
                Socket s = sviKlijenti[i];
                if (s.Poll(10, SelectMode.SelectRead))
                {
                    byte[] bafer = new byte[1024];
                    try
                    {
                        int n = s.Receive(bafer);
                        if (n > 0)
                        {
                            string poruka = Encoding.UTF8.GetString(bafer, 0, n).Trim().ToUpper();
                            Console.WriteLine($"Primljeno: {poruka}");
                            ObradiPotez(s, poruka);
                            BroadkastujStanje();
                        }
                        else
                        {
                            s.Close();
                            sviKlijenti.RemoveAt(i);
                            i--;
                        }
                    }
                    catch
                    {
                        sviKlijenti.Remove(s);
                    }
                }
            }

            if (aktivniIgraci.Count >= N && ProveriKraj())
                igraAktivna = false;

            Thread.Sleep(20);
        }

        PosaljiRangListu();
        Console.WriteLine("Igra zavrsena. Pritisnite Enter za kraj.");
        Console.ReadLine();
    }

    static void ObradiPotez(Socket s, string unos)
    {
        if (budzetPosmatraca.ContainsKey(s))
        {
            if (int.TryParse(unos, out int br) && br > 0 && br <= aktivniIgraci.Count)
            {
                if (budzetPosmatraca[s] > 0)
                {
                    budzetPosmatraca[s]--;
                    bodoviPodrske[aktivniIgraci[br - 1]]++;
                    s.Send(Encoding.UTF8.GetBytes($"Glasali ste za igraca {br}. Preostalo glasova: {budzetPosmatraca[s]}\n"));
                }
                else
                {
                    s.Send(Encoding.UTF8.GetBytes("Potrosili ste sve glasove!\n"));
                }
            }
            return;
        }

        if (greske[s] >= 5)
        {
            s.Send(Encoding.UTF8.GetBytes("Eliminisani ste (previse gresaka)!\n"));
            return;
        }

        if (unos.Length == 1) 
        {
            char slovo = unos[0];
            if (!char.IsLetter(slovo)) return;

            if (iskoriscenaSlova.Contains(slovo))
            {
                s.Send(Encoding.UTF8.GetBytes("Slovo vec iskorisceno!\n"));
                return;
            }

            iskoriscenaSlova.Add(slovo);

            if (tajnaRec.Contains(slovo.ToString()))
            {
                for (int i = 0; i < tajnaRec.Length; i++)
                    if (tajnaRec[i] == slovo)
                    {
                        maskiranaRec[i] = slovo;
                        tacnaSlova[s]++;
                    }
            }
            else
            {
                greske[s]++;
            }
        }
        else if (unos == tajnaRec) 
        {
            maskiranaRec = tajnaRec.ToCharArray();
            tacnaSlova[s] += 10; 
        }
        else if (unos.Length > 0) 
        {
            greske[s] = 5; 
        }
    }

    static void BroadkastujStanje()
    {
        StringBuilder sb = new StringBuilder();
        sb.AppendLine("-----------------------------");
        sb.AppendLine($"REC: {new string(maskiranaRec)}");
        sb.AppendLine($"Iskoriscena: {string.Join(",", iskoriscenaSlova)}");

        for (int i = 0; i < aktivniIgraci.Count; i++)
        {
            if (greske.ContainsKey(aktivniIgraci[i]))
                sb.AppendLine($"Igrac {i + 1}: Greske({greske[aktivniIgraci[i]]}/5) Podrska({bodoviPodrske[aktivniIgraci[i]]})");
        }
        sb.AppendLine("-----------------------------");

        byte[] d = Encoding.UTF8.GetBytes(sb.ToString());
        foreach (var s in sviKlijenti)
        {
            try { s.Send(d); } catch { }
        }
    }

    static bool ProveriKraj()
    {
        if (new string(maskiranaRec) == tajnaRec) return true;

        bool sviIzgubili = true;
        foreach (var ig in aktivniIgraci)
            if (greske[ig] < 5) sviIzgubili = false;

        return sviIzgubili;
    }

    static void PosaljiRangListu()
    {
        string r = "\n=== KRAJ IGRE ===\nRec je bila: " + tajnaRec + "\nREZULTATI:\n";
        for (int i = 0; i < aktivniIgraci.Count; i++)
            r += $"Igrac {i + 1} -> Tacna slova: {tacnaSlova[aktivniIgraci[i]]}, Podrska: {bodoviPodrske[aktivniIgraci[i]]}\n";

        byte[] d = Encoding.UTF8.GetBytes(r);
        foreach (var s in sviKlijenti) try { s.Send(d); } catch { }
    }
}