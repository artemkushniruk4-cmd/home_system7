using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using Microsoft.Data.Sqlite;

namespace GovorunApp
{
    class Program
    {
        static void Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;
            Console.InputEncoding = Encoding.UTF8;

            Console.WriteLine("Оберіть роль: 1 - Сервер, 2 - Клієнт");
            string choice = Console.ReadLine();

            if (choice == "1")
            {
                GovorunServer server = new GovorunServer();
                server.Start();
            }
            else
            {
                GovorunClient client = new GovorunClient();
                client.Start();
            }
        }
    }

    class GovorunServer
    {
        private const string DbPath = "Data Source=govorun.db";
        private const int Port = 5000;

        public void Start()
        {
            InitDb();
            using Socket socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
            socket.Bind(new IPEndPoint(IPAddress.Any, Port));

            Console.WriteLine("[СЕРВЕР] Говорун запущений. Очікую питання...");

            while (true)
            {
                byte[] buffer = new byte[1024];
                EndPoint remoteEp = new IPEndPoint(IPAddress.Any, 0);
                int size = socket.ReceiveFrom(buffer, ref remoteEp);

                string message = Encoding.UTF8.GetString(buffer, 0, size).Trim().ToLower();
                Console.WriteLine($"[СЕРВЕР] Клієнт запитав: {message}");

                string response = GetAnswer(message);

                if (response == null)
                {
                    byte[] askMsg = Encoding.UTF8.GetBytes("Я не знаю такої фрази. Напишіть варіант відповіді:");
                    socket.SendTo(askMsg, remoteEp);

                    size = socket.ReceiveFrom(buffer, ref remoteEp);
                    string newAnswer = Encoding.UTF8.GetString(buffer, 0, size);

                    SaveAnswer(message, newAnswer);
                    socket.SendTo(Encoding.UTF8.GetBytes("Дякую, я вивчив нову фразу!"), remoteEp);
                }
                else
                {
                    socket.SendTo(Encoding.UTF8.GetBytes(response), remoteEp);
                }
            }
        }

        private void InitDb()
        {
            using var conn = new SqliteConnection(DbPath);
            conn.Open();
            var cmd = conn.CreateCommand();
            cmd.CommandText = "CREATE TABLE IF NOT EXISTS Knowledge (Phrase TEXT, Answer TEXT)";
            cmd.ExecuteNonQuery();
        }

        private string GetAnswer(string phrase)
        {
            using var conn = new SqliteConnection(DbPath);
            conn.Open();
            var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT Answer FROM Knowledge WHERE Phrase = @p LIMIT 1";
            cmd.Parameters.AddWithValue("@p", phrase);
            return cmd.ExecuteScalar()?.ToString();
        }

        private void SaveAnswer(string p, string a)
        {
            using var conn = new SqliteConnection(DbPath);
            conn.Open();
            var cmd = conn.CreateCommand();
            cmd.CommandText = "INSERT INTO Knowledge (Phrase, Answer) VALUES (@p, @a)";
            cmd.Parameters.AddWithValue("@p", p);
            cmd.Parameters.AddWithValue("@a", a);
            cmd.ExecuteNonQuery();
            Console.WriteLine($"[SQL] Збережено нову пару: {p} -> {a}");
        }
    }

    class GovorunClient
    {
        private const int ServerPort = 5000;

        public void Start()
        {
            using Socket socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
            IPEndPoint serverEp = new IPEndPoint(IPAddress.Loopback, ServerPort);

            Console.WriteLine("[КЛІЄНТ] Напишіть повідомлення Говоруну:");

            while (true)
            {
                string text = Console.ReadLine();
                if (string.IsNullOrEmpty(text)) continue;

                socket.SendTo(Encoding.UTF8.GetBytes(text), serverEp);

                byte[] buffer = new byte[1024];
                EndPoint senderEp = new IPEndPoint(IPAddress.Any, 0);
                int size = socket.ReceiveFrom(buffer, ref senderEp);

                Console.WriteLine("ГОВОРУН: " + Encoding.UTF8.GetString(buffer, 0, size));
            }
        }
    }
}
