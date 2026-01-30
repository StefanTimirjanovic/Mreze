using Common;
using System.Net;
using System.Net.Sockets;
using System.Text;

class Program
{
    static void Main(string[] args)
    {
        Console.Title = "KLIJENT";
        Console.Write("Korisnicko ime: ");
        string username = Console.ReadLine();
        Console.WriteLine("Izaberite: 1 - Igrac, 2 - Posmatrac");
        string izbor = Console.ReadLine();

        int tcpPort = 10000;
        string serverIp = "127.0.0.1";

        if (izbor == "1")
        {
            try
            {
                UdpClient udp = new UdpClient();
                Igrac ja = new Igrac { KorisnickoIme = username, Tip = TipPrijave.Igrac };
                byte[] d = ja.Serialize();

                udp.Send(d, d.Length, serverIp, 9000);
                Console.WriteLine("Poslata prijava. Cekam pocetak igre (druge igrace)...");

                IPEndPoint ep = new IPEndPoint(IPAddress.Any, 0);
                byte[] respData = udp.Receive(ref ep);
                Igra i = Igra.Deserialize(respData);
                tcpPort = i.TcpPort; 

                Console.WriteLine($"Server spreman! Duzina reci: {i.DuzinaReci}");
            }
            catch (Exception ex)
            {
                Console.WriteLine("Greska pri UDP komunikaciji: " + ex.Message);
                return;
            }
        }
        else
        {
            Console.WriteLine("Vi ste posmatrac. Cekam da server zapocne igru...");
        }

        TcpClient tcp = new TcpClient();
        bool povezan = false;

        while (!povezan)
        {
            try
            {
                tcp.Connect(serverIp, tcpPort);
                povezan = true;
            }
            catch (SocketException)
            {
                Console.WriteLine("Server jos nije spreman... pokusavam ponovo za 2s.");
                Thread.Sleep(2000);
                tcp = new TcpClient(); 
            }
        }

        NetworkStream stream = tcp.GetStream();
        StringBuilder inputBuffer = new StringBuilder();

        Console.WriteLine(">>> USPESNO POVEZANI NA IGRU! <<<");
        Console.WriteLine("Kucajte slova i pritisnite Enter.");

        while (true)
        {
            if (stream.DataAvailable)
            {
                byte[] b = new byte[4096];
                int n = stream.Read(b, 0, b.Length);
                string msg = Encoding.UTF8.GetString(b, 0, n);

                ClearCurrentConsoleLine();
                Console.WriteLine("\n" + msg);
                Console.Write("Vas unos: " + inputBuffer.ToString()); 
            }

            if (Console.KeyAvailable)
            {
                ConsoleKeyInfo t = Console.ReadKey(true); 

                if (t.Key == ConsoleKey.Enter)
                {
                    string toSend = inputBuffer.ToString();
                    if (!string.IsNullOrWhiteSpace(toSend))
                    {
                        byte[] s = Encoding.UTF8.GetBytes(toSend);
                        stream.Write(s, 0, s.Length);
                        inputBuffer.Clear();
                        Console.WriteLine(); 
                    }
                }
                else if (t.Key == ConsoleKey.Backspace)
                {
                    if (inputBuffer.Length > 0)
                    {
                        inputBuffer.Length--;
                        Console.Write("\b \b"); 
                    }
                }
                else
                {
                    inputBuffer.Append(t.KeyChar);
                    Console.Write(t.KeyChar);
                }
            }
            Thread.Sleep(20);
        }
    }

    static void ClearCurrentConsoleLine()
    {
        int currentLineCursor = Console.CursorTop;
        Console.SetCursorPosition(0, Console.CursorTop);
        Console.Write(new string(' ', Console.WindowWidth));
        Console.SetCursorPosition(0, currentLineCursor);
    }
}