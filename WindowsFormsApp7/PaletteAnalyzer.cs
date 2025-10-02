 using System;
 using System.Collections.Generic;
 using System.Drawing;
 using System.Linq;

 public class PaletteAnalyzer
 {
     public List<Color> AnalyzePalette(byte[] decompressedData, out int pixelDataOffset)
     {
         pixelDataOffset = -1; // 初始化 pixelDataOffset

         // 1. 剔除重复出现两次以上的数据
         var uniqueData = new Dictionary<int, byte>();
         var valueCounts = new Dictionary<byte, int>();

         for (int i = 0; i < decompressedData.Length; i++)
         {
             byte value = decompressedData[i];
             if (!valueCounts.ContainsKey(value))
             {
                 valueCounts[value] = 0;
             }
             valueCounts[value]++;
         }

         for (int i = 0; i < decompressedData.Length; i++)
         {
             byte value = decompressedData[i];
             if (valueCounts[value] < 2)
             {
                 uniqueData[i] = value;
             }
         }

         // 2. 提取连续的键
         var allPaletteSets = new List<List<byte>>();
         List<int> currentSequence = new List<int>();

         // 先将字典中的值按照键的大小从小到大进行排序
         foreach (var kvp in uniqueData.OrderBy(kvp => kvp.Key))
         {
             int key = kvp.Key;
             if (currentSequence.Count == 0 || key == currentSequence.Last() + 1)
             {
                 currentSequence.Add(key);
             }
             else
             {
                 if (currentSequence.Count > 0)
                 {
                     allPaletteSets.Add(currentSequence.Select(k => uniqueData[k]).ToList());
                 }
                 currentSequence = new List<int> { key };
             }
         }

         // 处理最后一个序列
         if (currentSequence.Count > 0)
         {
             allPaletteSets.Add(currentSequence.Select(k => uniqueData[k]).ToList());
         }

         // 3. 找到最长的集合
         var paletteSet = allPaletteSets.OrderByDescending(s => s.Count).FirstOrDefault();

         // 4. 确定调色板开始和结束位置
         int paletteStartIndex = -1;
         int paletteEndIndex = -1;

         // 查找调色板开始位置
         for (int i = 0; i <= decompressedData.Length - 9; i++)
         {
             HashSet<byte> uniqueBytes = new HashSet<byte>(decompressedData.Skip(i).Take(9));
             if (uniqueBytes.Count >= 3)
             {
                 paletteStartIndex = i;
                 break;
             }
         }

         // 查找调色板结束位置
         for (int i = paletteStartIndex != -1 ? paletteStartIndex : 0; i <= decompressedData.Length - 6; i++)
         {
             HashSet<byte> uniqueBytes6 = new HashSet<byte>(decompressedData.Skip(i).Take(6));
             if (uniqueBytes6.Count < 3)
             {
                 paletteEndIndex = i;
                 pixelDataOffset = i + 6;
                 break;
             }

             if (i <= decompressedData.Length - 9)
             {
                 HashSet<byte> uniqueBytes9 = new HashSet<byte>(decompressedData.Skip(i).Take(9));
                 if (uniqueBytes9.Count < 3)
                 {
                     paletteEndIndex = i;
                     pixelDataOffset = i + 9;
                     break;
                 }
             }
         }

         // 5. 提取调色板数据
         List<Color> palette = new List<Color>();
         if (paletteStartIndex != -1 && paletteEndIndex != -1)
         {
             for (int i = paletteStartIndex; i < paletteEndIndex; i += 3)
             {
                 if (i + 2 < decompressedData.Length)
                 {
                     byte r = decompressedData[i];
                     byte g = decompressedData[i + 1];
                     byte b = decompressedData[i + 2];
                     palette.Add(Color.FromArgb(r, g, b));
                 }
             }
         }

         return palette;
     }
 }