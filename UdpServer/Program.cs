using System.Net;
using System.Net.Sockets;

public class Program
{
    private const int Port = 11000;
    // Gia lap 20% goi tin nhan duoc se bi "mat" (bo qua khong gui ACK)
    private const int LossRatePercent = 20;
    private static readonly Random Rnd = new Random();

    public static async Task Main(string[] args)
    {
        await StartServer();
    }

    public static async Task StartServer()
    {
        using UdpClient listener = new UdpClient(Port);
        Console.WriteLine($"[SERVER] Dang lang nghe tren cong {Port}... (Ty le mat goi gia lap: {LossRatePercent}%)");

        // Bien nay theo doi so thu tu goi tin mong muon ke tiep
        int nextExpectedSeq = 0;

        while (true)
        {
            try
            {
                UdpReceiveResult result = await listener.ReceiveAsync();
                byte[] packet = result.Buffer;
                IPEndPoint remoteEP = result.RemoteEndPoint;

                int receivedSeq = PacketUtils.GetSequenceNumber(packet);
                string message = PacketUtils.GetMessage(packet);

                // === KY THUAT TOI UU 1: GIA LAP MAT GOI ===
                if (Rnd.Next(1, 101) <= LossRatePercent)
                {
                    Console.ForegroundColor = ConsoleColor.Red;
                    Console.WriteLine($"\n[MAT GOI]: Seq {receivedSeq} nhan duoc nhung bi loai bo (KHONG GUI ACK).");
                    Console.ResetColor();
                    continue; // Bo qua, Client se phai gui lai do Timeout
                }

                // === KY THUAT TOI UU 2: KIEM TRA THU TU (Custom Reliability) ===
                if (receivedSeq == nextExpectedSeq)
                {
                    // Goi tin nhan dung thu tu
                    Console.ForegroundColor = ConsoleColor.Green;
                    Console.WriteLine($"\n[NHAN OK]: Seq {receivedSeq} | Noi dung: {message}");
                    Console.ResetColor();

                    // Gui ACK de xac nhan goi tin nay
                    byte[] ackPacket = PacketUtils.CreateAckPacket(receivedSeq);
                    await listener.SendAsync(ackPacket, ackPacket.Length, remoteEP);
                    Console.WriteLine($"[GUI ACK]: Cho Seq {receivedSeq}");

                    // Chuyen sang goi tin mong muon ke tiep
                    nextExpectedSeq = (nextExpectedSeq + 1) % 256;
                }
                else
                {
                    // Goi tin den khong dung thu tu (hoac la goi tin bi trung lap)
                    Console.ForegroundColor = ConsoleColor.Yellow;
                    Console.WriteLine($"\n[LOI THU TU]: Nhan Seq {receivedSeq}, mong muon Seq {nextExpectedSeq}. (Bo qua)");
                    Console.ResetColor();
                }
            }
            catch (Exception e)
            {
                Console.WriteLine($"[LOI CHUNG]: {e.Message}");
            }
        }
    }
}