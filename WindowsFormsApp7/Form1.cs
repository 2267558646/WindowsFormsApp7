using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.IO.Compression;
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
            string inputFilePath = "E:\\废都物语\\废都物语游戏\\ruina121\\Ruina121\\game\\Monster\\95盗賊.xyz"; // XYZ文件路径
            string outputFilePath = "E:\\废都物语\\废都物语游戏\\ruina121\\Ruina121\\game\\Monster\\95盗賊.png"; // 输出PNG文件路径

            try
            {
                // 读取XYZ文件
                byte[] xyzData = File.ReadAllBytes(inputFilePath);

                // 验证文件头
                if (xyzData.Length < 10 || xyzData[0] != 0x58 || xyzData[1] != 0x59 || xyzData[2] != 0x5A || xyzData[3] != 0x31)
                {
                    throw new Exception("无效的XYZ文件头");
                }

                // 从文件头解析宽度和高度（小端序）
                int width = (xyzData[5] << 8) | xyzData[4]; // 第4和第5字节为宽度
                int height = (xyzData[7] << 8) | xyzData[6]; // 第6和第7字节为高度

                // 验证宽度和高度的合理性
                if (width <= 0 || height <= 0)
                {
                    throw new Exception($"解析的宽度或高度无效：宽度={width}, 高度={height}");
                }

                // 解压缩zlib数据（跳过文件头10字节）
                byte[] decompressedData = DecompressZlib(xyzData, 10);

                // 转换为Bitmap
                Bitmap bitmap = ConvertToBitmap(decompressedData, width, height);

                // 保存为PNG
                bitmap.Save(outputFilePath, ImageFormat.Png);

                MessageBox.Show("转换完成，图像已保存为 " + outputFilePath);
            }
            catch (Exception ex)
            {
                MessageBox.Show("转换失败: " + ex.Message);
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

        private Bitmap ConvertToBitmap(byte[] pixelData, int width, int height)
        {
            Bitmap bitmap = new Bitmap(width, height);
            int pixelIndex = 0;

            BitmapData bmpData = bitmap.LockBits(new Rectangle(0, 0, width, height),
                ImageLockMode.WriteOnly, PixelFormat.Format24bppRgb);

            IntPtr ptr = bmpData.Scan0;
            int bytes = Math.Abs(bmpData.Stride) * height;
            byte[] rgbValues = new byte[bytes];

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    if (pixelIndex + 2 < pixelData.Length)
                    {
                        rgbValues[(y * bmpData.Stride) + (x * 3)] = pixelData[pixelIndex]; // R
                        rgbValues[(y * bmpData.Stride) + (x * 3) + 1] = pixelData[pixelIndex + 1]; // G
                        rgbValues[(y * bmpData.Stride) + (x * 3) + 2] = pixelData[pixelIndex + 2]; // B
                        pixelIndex += 3;
                    }
                }
            }

            System.Runtime.InteropServices.Marshal.Copy(rgbValues, 0, ptr, bytes);
            bitmap.UnlockBits(bmpData);

            return bitmap;
        }

        private void Form1_Load(object sender, EventArgs e)
        {

        }
    }
}
