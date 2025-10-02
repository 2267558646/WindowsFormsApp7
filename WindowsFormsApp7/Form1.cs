using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Runtime.InteropServices;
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
            string inputFilePath = "E:\\废都物语\\废都物语游戏\\ruina121\\Ruina121\\game\\Monster\\95幽霊.xyz"; // 输入文件路径
            string outputFilePath = "E:\\废都物语\\废都物语游戏\\ruina121\\Ruina121\\game\\Monster\\95幽霊.png"; // 输出图片路径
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
                Console.WriteLine(BitConverter.ToString(decompressedData));

                // 读取调色板
                List<Color> palette = ExtractPalette(decompressedData, out int pixelDataOffset);

                // 拼接调色板第一个字节之前的左右字节到解压数据末尾
                byte[] modifiedData = AppendPaletteBytes(decompressedData, palette);

                // 在窗体上显示调色板
                DisplayPalette(palette);

                // 打印调色板到控制台
                Console.WriteLine("提取的调色板数据:");
                foreach (var color in palette)
                {
                    Console.WriteLine($"R: {color.R}, G: {color.G}, B: {color.B}");
                }

                //打印解压后的数据到控制台

                // 读取像素数据
                byte[] pixelData = ReadPixelData(modifiedData, pixelDataOffset, width * height);

                // 根据调色板和像素数据绘制图片
                Bitmap bitmap = RenderImage(palette, pixelData, width, height);

                // 图片错位修复
                bitmap = FixBitmap(bitmap);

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

        private List<Color> ExtractPalette(byte[] data, out int pixelDataOffset)
        {
            var palette = new List<Color>(); // 用于存储调色板
            pixelDataOffset = 0;
            int colorSize = 3; // 假设调色板是 RGB 格式，每组 3 字节

            int currentOffset = 0; // 当前检索的偏移量
            int startOffset = -1; // 调色板开始字节的索引
            int endOffset = -1;   // 调色板结束字节的索引
            int nonZeroCount = 0; // 连续非零字节计数
            int zeroCount = 0;    // 连续零字节计数

            // 遍历数据以确定调色板的开始和结束
            while (currentOffset < data.Length)
            {
                byte currentByte = data[currentOffset];

                if (currentByte != 0x00)
                {
                    nonZeroCount++;
                    zeroCount = 0; // 重置零计数

                    // 如果连续 9 个字节不为零，记录调色板开始
                    if (nonZeroCount == 9 && startOffset == -1)
                    {
                        startOffset = currentOffset - 8; // 第一个不为零的字节
                    }
                }
                else
                {
                    zeroCount++;
                    nonZeroCount = 0; // 重置非零计数

                    // 如果连续 9 个字节为零，记录调色板结束
                    if (zeroCount == 9 && startOffset != -1)
                    {
                        endOffset = currentOffset - 9; // 最后一个不为零的字节
                        break; // 找到调色板结束，退出循环
                    }
                }

                currentOffset++;
            }

            // 如果未找到调色板的开始或结束，返回空调色板
            if (startOffset == -1 || endOffset == -1)
            {
                Console.WriteLine("未找到有效的调色板数据");
                return palette;
            }

            // 统计调色板字节数量
            int paletteByteCount = endOffset - startOffset + 1;

            // 根据调色板字节数量调整索引
            if (paletteByteCount % 3 == 2)
            {
                startOffset--; // 调色板第一个数据索引减一
            }
            else if (paletteByteCount % 3 == 1)
            {
                startOffset--; // 调色板第一个数据索引减一
                endOffset++;   // 调色板最后一个数据索引加一
            }

            // 确保索引在有效范围内
            startOffset = Math.Max(0, startOffset);
            endOffset = Math.Min(data.Length - 1, endOffset);

            // 按 RGB 组装颜色
            for (int i = startOffset; i + 2 <= endOffset; i += colorSize)
            {
                byte r = data[i];
                byte g = data[i + 1];
                byte b = data[i + 2];
                palette.Add(Color.FromArgb(r, g, b));
            }

            // 更新像素数据的偏移量
            pixelDataOffset = endOffset + 1;

            Console.WriteLine($"调色板起始索引: {startOffset}, 结束索引: {endOffset}, 调色板大小: {palette.Count}");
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

                    // 调整索引以匹配调色板的颜色加一
                    Color color;
                    if (colorIndex == 0)
                    {
                        continue; // 跳过索引为 0 的像素
                    }
                    else if (colorIndex < palette.Count)
                    {
                        color = palette[colorIndex]; // 索引直接对应调色板的颜色加一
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
            // 清空 panel 上现有的控件
            palettePanel.Controls.Clear();

            // 每个颜色块的大小
            int blockSize = 20;
            int margin = 2; // 每个颜色块之间的间距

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
                int y = (i / (palettePanel.Width / (blockSize + margin))) * (blockSize + margin);
                colorBlock.Location = new Point(x, y);

                palettePanel.Controls.Add(colorBlock);
            }
        }

        private byte[] AppendPaletteBytes(byte[] decompressedData, List<Color> palette)
        {
            // 获取调色板第一个字节之前的左右字节
            byte leftByte = decompressedData[9];
            byte rightByte = decompressedData[10];

            // 计算每个颜色的字节数，这里假设是 3 字节（RGB）
            int colorSize = 3;

            // 创建一个新的字节数组，大小为解压数据加上调色板颜色数乘以每个颜色的字节数
            byte[] modifiedData = new byte[decompressedData.Length + palette.Count * colorSize];

            // 将解压数据复制到新增的字节数组中
            Array.Copy(decompressedData, modifiedData, decompressedData.Length);

            // 在新数组中添加调色板颜色
            for (int i = 0; i < palette.Count; i++)
            {
                Color color = palette[i];
                modifiedData[decompressedData.Length + i * colorSize] = color.R;
                modifiedData[decompressedData.Length + i * colorSize + 1] = color.G;
                modifiedData[decompressedData.Length + i * colorSize + 2] = color.B;
            }

            // 添加左右字节
            modifiedData[modifiedData.Length - 1] = rightByte; // 最后一个字节是右边的字节
            modifiedData[modifiedData.Length - 2] = leftByte;  // 倒数第二个字节是左边的字节

            return modifiedData;
        }

        private void Form1_Load(object sender, EventArgs e)
        {

        }
        [DllImport("kernel32.dll", SetLastError = true)]
        static extern void CopyMemory(IntPtr Destination, IntPtr Source, uint Length);
        private Bitmap FixBitmap(Bitmap sourceBitmap)
        {
            int width = sourceBitmap.Width;
            int height = sourceBitmap.Height;

            // 计算每一列像素的相关性
            float[] columnCorrelations = new float[width];
            for (int x = 0; x < width; x++)
            {
                columnCorrelations[x] = CalculateColumnCorrelation(sourceBitmap, x);
            }

            // 找到相关性最小的列
            int minCorrelationIndex = Array.IndexOf(columnCorrelations, columnCorrelations.Min());

            // 创建新的 Bitmap 对象
            Bitmap fixedBitmap = new Bitmap(width, height, sourceBitmap.PixelFormat);

            // 使用 Graphics 对象绘制新的 Bitmap
            using (Graphics g = Graphics.FromImage(fixedBitmap))
            {
                // 绘制从最小相关性列到图像右侧的像素
                g.DrawImage(sourceBitmap,
                    new Rectangle(0, 0, width - minCorrelationIndex, height),
                    new Rectangle(minCorrelationIndex, 0, width - minCorrelationIndex, height),
                    GraphicsUnit.Pixel);

                // 绘制从图像左侧到最小相关性列的像素
                g.DrawImage(sourceBitmap,
                    new Rectangle(width - minCorrelationIndex, 0, minCorrelationIndex, height),
                    new Rectangle(0, 0, minCorrelationIndex, height),
                    GraphicsUnit.Pixel);
            }

            return fixedBitmap;
        }

        // 计算列像素的相关性
        private float CalculateColumnCorrelation(Bitmap bitmap, int x)
        {
            float correlation = 0;
            int height = bitmap.Height;

            // 确保 x 在有效范围内
            if (x <= 0 || x >= bitmap.Width - 1)
            {
                return float.MaxValue; // 边界列不计算相关性
            }

            // 计算当前列与其左右相邻列的颜色差异
            for (int y = 0; y < height; y++)
            {
                Color leftColor = bitmap.GetPixel(x - 1, y);
                Color rightColor = bitmap.GetPixel(x + 1, y);
                Color currentColor = bitmap.GetPixel(x, y);

                // 计算颜色差异的绝对值
                float diffLeft = Math.Abs(leftColor.R - currentColor.R) +
                                 Math.Abs(leftColor.G - currentColor.G) +
                                 Math.Abs(leftColor.B - currentColor.B);

                float diffRight = Math.Abs(rightColor.R - currentColor.R) +
                                  Math.Abs(rightColor.G - currentColor.G) +
                                  Math.Abs(rightColor.B - currentColor.B);

                correlation += diffLeft + diffRight;
            }

            return correlation;
        }
    }

}