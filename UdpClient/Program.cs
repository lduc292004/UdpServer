using System.Net;
using System.Net.Sockets;

public class Program
{
    private const string ServerIP = "127.0.0.1";
    private const int ServerPort = 11000;
    private const int TimeoutMs = 500; // Thoi gian cho ACK (Ky thuat Timeout)
    private const int MaxRetries = 5; // So lan thu gui lai toi da (Ky thuat Retransmission)

    public static async Task Main(string[] args)
    {
        await StartClient();
    }

    public static async Task StartClient()
    {
        using UdpClient client = new UdpClient();
        IPEndPoint serverEP = new IPEndPoint(IPAddress.Parse(ServerIP), ServerPort);

        Console.WriteLine($"[CLIENT] Bat dau gui {MaxRetries} goi tin...");

        int sequenceNumber = 0;
        int maxPacketsToSend = 10;

        for (int i = 0; i < maxPacketsToSend; i++)
        {
            string data = $"Hello UDP, Goi tin thu {i + 1}";
            byte[] packet = PacketUtils.CreatePacket(sequenceNumber, data);

            bool isAckReceived = false;
            int retransmissionCount = 0;

            // === VONG LAP GUI LAI (Retransmission Loop) ===
            while (!isAckReceived && retransmissionCount < MaxRetries)
            {
                Console.WriteLine($"\n[GUI]: Seq {sequenceNumber} | Lan gui: {retransmissionCount + 1}");
                await client.SendAsync(packet, packet.Length, serverEP);

                try
                {
                    // === KY THUAT TOI UU 3: TIMEOUT BAT DONG BO (Async Timeout) ===
                    Task<UdpReceiveResult> receiveTask = client.ReceiveAsync();
                    Task timeoutTask = Task.Delay(TimeoutMs);

                    // Cho Task nao hoan thanh truoc
                    Task completedTask = await Task.WhenAny(receiveTask, timeoutTask);

                    if (completedTask == receiveTask)
                    {
                        // Nhan duoc phan hoi truoc khi het gio
                        UdpReceiveResult result = await receiveTask;
                        int ackSeq = PacketUtils.GetSequenceNumber(result.Buffer);

                        if (ackSeq == sequenceNumber)
                        {
                            // Nhan ACK dung cho goi tin vua gui
                            Console.ForegroundColor = ConsoleColor.Blue;
                            Console.WriteLine($"[NHAN ACK]: Cho goi Seq {ackSeq}. => CHUYEN GOI KE TIEP.");
                            Console.ResetColor();
                            isAckReceived = true; // Thoat vong lap gui lai
                        }
                        else
                        {
                            // Nhan ACK nhung khong phai cho goi tin nay
                            Console.ForegroundColor = ConsoleColor.Yellow;
                            Console.WriteLine($"[ACK LOI]: Nhan ACK Seq {ackSeq}, Mong doi Seq {sequenceNumber}. Gui lai.");
                            Console.ResetColor();
                            retransmissionCount++;
                        }
                    }
                    else // Timeout
                    {
                        // Het thoi gian cho ma chua nhan duoc ACK
                        Console.ForegroundColor = ConsoleColor.Red;
                        Console.WriteLine($"[TIMEOUT]: Khong nhan duoc ACK cho Seq {sequenceNumber} trong {TimeoutMs}ms. => Gui lai.");
                        Console.ResetColor();
                        retransmissionCount++;
                    }
                }
                catch (Exception e)
                {
                    Console.WriteLine($"[LOI CHUNG]: {e.Message}");
                    retransmissionCount++;
                }
            }

            if (isAckReceived)
            {
                // Neu thanh cong, chuyen sang so thu tu tiep theo
                sequenceNumber = (sequenceNumber + 1) % 256;
            }
            else
            {
                // That bai sau so lan gui lai toi da
                Console.WriteLine($"\n[THAT BAI]: Goi tin Seq {sequenceNumber} that bai sau {MaxRetries} lan gui lai. Dung.");
                break;
            }

            await Task.Delay(100); // Tam dung nho giua cac goi tin chinh
        }
        Console.WriteLine("\n[CLIENT] Da hoan thanh qua trinh gui.");
    }
}