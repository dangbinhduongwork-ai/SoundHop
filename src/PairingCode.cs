using System.Text;

namespace SoundHop;

// Fixed QR Model 2, version 4-L. All SoundHop links fit a single Reed-Solomon block.
// Byte mode, 80 data codewords and 20 EC codewords. Coordinates include a quiet zone.
internal static class PairingCode
{
    const int Side = 33;
    const int Margin = 4;
    internal const int Size = Side + 2 * Margin;

    internal static byte[] Pixels(string link)
    {
        if (link.Length > 78 || link.Any(c => c > 127))
            throw new ArgumentException("QR requires at most 78 ASCII bytes.");

        var cells = new bool[Side, Side];
        var reserved = new bool[Side, Side];
        void Set(int x, int y, bool dark)
        {
            if (x < 0 || y < 0 || x >= Side || y >= Side) return;
            cells[x,y] = dark;
            reserved[x,y] = true;
        }
        void Square(int x, int y, int radius)
        {
            for (int j = -radius; j <= radius; j++)
            for (int i = -radius; i <= radius; i++)
            {
                int d = Math.Max(Math.Abs(i), Math.Abs(j));
                Set(x + i, y + j, radius == 4 ? d != 2 && d != 4 : d != 1);
            }
        }
        for (int i = 0; i < Side; i++)
        {
            Set(6, i, (i & 1) == 0);
            Set(i, 6, (i & 1) == 0);
        }
        Square(3, 3, 4);
        Square(Side - 4, 3, 4);
        Square(3, Side - 4, 4);
        Square(26, 26, 2);

        // BCH format for error correction L and mask 0, with the standard XOR mask.
        bool Bit(int i) => (0x77c4 & (1 << i)) != 0;
        for (int i = 0; i < 6; i++) Set(8, i, Bit(i));
        Set(8, 7, Bit(6)); Set(8, 8, Bit(7)); Set(7, 8, Bit(8));
        for (int i = 9; i < 15; i++) Set(14 - i, 8, Bit(i));
        for (int i = 0; i < 8; i++) Set(Side - 1 - i, 8, Bit(i));
        for (int i = 8; i < 15; i++) Set(8, Side + i - 15, Bit(i));
        Set(8, Side - 8, true);

        byte[] bytes = Encode(link);
        int bit = 0;
        bool up = true;
        for (int col = Side - 1; col > 0; col -= 2)
        {
            if (col == 6) col--;
            for (int row = 0; row < Side; row++)
            for (int x = col; x >= col - 1; x--)
            {
                int y = up ? Side - 1 - row : row;
                if (reserved[x,y]) continue;
                bool value = bit < 800 && (bytes[bit / 8] & (0x80 >> (bit % 8))) != 0;
                cells[x,y] = value ^ ((x + y) % 2 == 0);
                bit++;
            }
            up = !up;
        }
        var image = new byte[Size * Size];
        Array.Fill(image, (byte)255);
        for (int y = 0; y < Side; y++)
        for (int x = 0; x < Side; x++)
            if (cells[x,y]) image[(y + Margin) * Size + x + Margin] = 0;
        return image;
    }

    private static byte[] Encode(string link)
    {
        var bytes = new byte[100];
        int pos = 0;
        void Add(int value, int width)
        {
            for (int i = width - 1; i >= 0; i--, pos++)
                bytes[pos / 8] |= (byte)(((value >> i) & 1) << (7 - pos % 8));
        }
        Add(4, 4); Add(link.Length, 8);
        foreach (byte b in Encoding.ASCII.GetBytes(link)) Add(b, 8);
        Add(0, 4);
        for (int i = 0; pos < 640; i++) Add(i % 2 == 0 ? 0xec : 0x11, 8);

        static byte Multiply(int a, int b)
        {
            int value = 0;
            for (; b > 0; b >>= 1)
            {
                if ((b & 1) != 0) value ^= a;
                a <<= 1;
                if (a > 255) a ^= 0x11d;
            }
            return (byte)value;
        }

        byte[] generator = new byte[21];
        generator[0] = 1;
        for (int i = 0, root = 1; i < 20; i++, root = Multiply(root, 2))
            for (int j = i + 1; j > 0; j--)
                generator[j] ^= Multiply(generator[j - 1], root);

        byte[] remainder = (byte[])bytes.Clone();
        for (int i = 0; i < 80; i++)
        {
            byte first = remainder[i];
            for (int j = 0; j <= 20; j++) remainder[i + j] ^= Multiply(generator[j], first);
        }
        Array.Copy(remainder, 80, bytes, 80, 20);
        return bytes;
    }
}
