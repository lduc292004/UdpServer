using System.Text;

public static class PacketUtils
{
    // === Các hàm tạo gói tin (Packet) ===

    // Gói tin dữ liệu: [Seq Num (1 byte)] + [Data]
    public static byte[] CreatePacket(int sequenceNumber, string message)
    {
        // Sử dụng byte đầu tiên để lưu số thứ tự (chỉ hỗ trợ 0-255)
        byte seq = (byte)(sequenceNumber % 256);
        byte[] messageBytes = Encoding.UTF8.GetBytes(message);

        byte[] packet = new byte[1 + messageBytes.Length];
        packet[0] = seq;
        Array.Copy(messageBytes, 0, packet, 1, messageBytes.Length);

        return packet;
    }

    // Gói tin xác nhận (ACK): [Seq Num (1 byte)]
    public static byte[] CreateAckPacket(int sequenceNumber)
    {
        return new byte[] { (byte)(sequenceNumber % 256) };
    }

    // === Các hàm giải mã gói tin ===

    public static int GetSequenceNumber(byte[] packet)
    {
        if (packet != null && packet.Length > 0)
        {
            return packet[0];
        }
        return -1; // Gói tin lỗi
    }

    public static string GetMessage(byte[] packet)
    {
        if (packet != null && packet.Length > 1)
        {
            // Bắt đầu từ byte thứ 1 (sau Seq Num)
            return Encoding.UTF8.GetString(packet, 1, packet.Length - 1);
        }
        return string.Empty;
    }
}
