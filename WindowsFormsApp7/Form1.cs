using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Windows.Forms;

namespace WindowsFormsApp7
{
    public partial class Form1 : Form
    {
        public Form1()
        {
            InitializeComponent();
        }

        private void ConvertButton_Click(object sender, EventArgs e)
        {
            string inputFilePath = "E:\\废都物语\\废都物语游戏\\ruina121\\Ruina121\\game\\Monster\\95影.xyz"; // 输入文件路径
            string outputFilePath = "E:\\废都物语\\废都物语游戏\\ruina121\\Ruina121\\game\\Monster\\95影.png"; // 输出图片路径
            try
            {
                // 读取文件数据
                byte[] fileData = File.ReadAllBytes(inputFilePath);

                // 从文件头读取宽度和高度（小端排序）
                int width = BitConverter.ToUInt16(fileData, 4); // 第 4-5 字节
                int height = BitConverter.ToUInt16(fileData, 6); // 第 6-7 字节

                Console.WriteLine($"图片宽度: {width}, 图片高度: {height}");

                // 解压缩数据
                byte[] decompressedData = DecompressZlib(fileData, 10); // 假设跳过文件头 10 字节

                // 打印解压后的数据到控制台
                Console.WriteLine("解压后的数据:");
                for (int i = 0; i < decompressedData.Length; i++)
                {
                    Console.Write($"{decompressedData[i]:X2} "); // 打印为两位十六进制格式
                    if ((i + 1) % 16 == 0) Console.WriteLine(); // 每 16 个字节换行
                }
                Console.WriteLine();

                // 读取调色板
                List<Color> palette = ReadPalette(decompressedData, out int pixelDataOffset);

                // 显示调色板颜色到 palettePanel
                DisplayPalette(palette);

                // 读取像素数据
                byte[] pixelData = ReadPixelData(decompressedData, pixelDataOffset, width * height);

                // 根据调色板和像素数据绘制图片
                Bitmap bitmap = RenderImage(palette, pixelData, width, height);

                // 保存图片到指定路径
                bitmap.Save(outputFilePath, System.Drawing.Imaging.ImageFormat.Png);

                // 显示图片
                PictureBox pictureBox = new PictureBox
                {
                    Image = bitmap,
                    SizeMode = PictureBoxSizeMode.AutoSize
                };
                Controls.Add(pictureBox);

                MessageBox.Show($"图片绘制完成！已保存到: {outputFilePath}");
            }
            catch (Exception ex)
            {
                MessageBox.Show("发生错误: " + ex.Message);
            }
        }

        private byte[] DecompressZlib(byte[] data, int offset)
        {
            using (var inputStream = new MemoryStream(data, offset, data.Length - offset))
            using (var deflateStream = new DeflateStream(inputStream, CompressionMode.Decompress))
            using (var outputStream = new MemoryStream())
            {
                deflateStream.CopyTo(outputStream);
                return outputStream.ToArray();
            }
        }

        private List<Color> ReadPalette(byte[] data, out int pixelDataOffset)
        {
            var palette = new List<Color>();
            pixelDataOffset = 0;
            int zeroCount = 0;
            int lastNonZeroIndex = -1; // 记录最后一个非零颜色的位置

            for (int i = 0; i < data.Length - 2; i += 3) // 每个颜色占 3 个字节
            {
                // 检查是否连续出现三次 00
                if (data[i] == 0x00 && data[i + 1] == 0x00 && data[i + 2] == 0x00)
                {
                    zeroCount++;
                    if (zeroCount >= 3)
                    {
                        // 调色板结束位置为最后一个非零颜色的位置
                        pixelDataOffset = lastNonZeroIndex + 3; // 像素数据从调色板结束后开始
                        Console.WriteLine($"调色板结束位置: {pixelDataOffset}");
                        break;
                    }
                }
                else
                {
                    zeroCount = 0; // 重置计数
                    lastNonZeroIndex = i; // 更新最后一个非零颜色的位置

                    // 读取 RGB 值
                    int r = data[i];
                    int g = data[i + 1];
                    int b = data[i + 2];
                    palette.Add(Color.FromArgb(r, g, b)); // 不包含 Alpha 值
                }
            }

            Console.WriteLine($"调色板大小: {palette.Count}");
            return palette;
        }

        private byte[] ReadPixelData(byte[] data, int offset, int length)
        {
            byte[] pixelData = new byte[length];
            Array.Copy(data, offset, pixelData, 0, length);
            return pixelData;
        }

        private Bitmap RenderImage(List<Color> palette, byte[] pixelData, int width, int height)
        {
            Bitmap bitmap = new Bitmap(width, height);

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    int pixelIndex = y * width + x;
                    if (pixelIndex >= pixelData.Length)
                    {
                        throw new Exception($"像素索引 {pixelIndex} 超出像素数据范围");
                    }

                    int colorIndex = pixelData[pixelIndex];
                    Color color;

                    // 如果索引为 00，则跳过该像素
                    if (colorIndex == 0)
                    {
                        continue; // 不绘制该像素
                    }
                    else if (colorIndex - 1 < palette.Count)
                    {
                        color = palette[colorIndex - 1];
                    }
                    else
                    {
                        throw new Exception($"像素颜色索引 {colorIndex} 超出调色板范围");
                    }

                    // 设置像素颜色
                    bitmap.SetPixel(x, y, color);
                }
            }
            return bitmap;
        }

        private void DisplayPalette(List<Color> palette)
        {
            // 每个颜色块的大小
            int blockSize = 20;
            int margin = 2; // 每个颜色块之间的间距

            // 获取图片的高度
            int imageHeight = palettePanel.Controls.OfType<PictureBox>().FirstOrDefault()?.Height ?? 0;

            // 动态绘制颜色块
            for (int i = 0; i < palette.Count; i++)
            {
                Panel colorBlock = new Panel
                {
                    BackColor = palette[i],
                    Width = blockSize,
                    Height = blockSize,
                    Margin = new Padding(margin)
                };

                // 设置颜色块的位置
                int x = (i % (palettePanel.Width / (blockSize + margin))) * (blockSize + margin);
                int y = imageHeight + (i / (palettePanel.Width / (blockSize + margin))) * (blockSize + margin);
                colorBlock.Location = new Point(x, y);

                palettePanel.Controls.Add(colorBlock);
            }
        }

        private void Form1_Load(object sender, EventArgs e)
        {

        }
    }
}
