 using System;
 using System.Collections.Generic;
 using System.Linq;

 public class PaletteAnalyzer
 {
     public void AnalyzePalette(byte[] decompressedData)
     {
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

         foreach (var key in uniqueData.Keys.OrderBy(k => k))
         {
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
         int paletteStartIndex = paletteSet != null ? uniqueData.FirstOrDefault(kv => paletteSet.Contains(kv.Value)).Key : -1;
         int paletteEndIndex = paletteSet != null ? uniqueData.LastOrDefault(kv => paletteSet.Contains(kv.Value)).Key : -1;
         int pixelStartIndex = paletteEndIndex != -1 ? paletteEndIndex + 1 : -1;

         // 5. 拼接数据
         List<byte> prependedData = new List<byte>();
         if (paletteStartIndex > 0)
         {
             for (int i = 0; i < paletteStartIndex; i++)
             {
                 prependedData.Add(decompressedData[i]);
             }
         }

         List<byte> modifiedData = new List<byte>(decompressedData);
         modifiedData.AddRange(prependedData);

         // 6. 打印信息
         Console.WriteLine("1. 调色板集合:");
         if (paletteSet != null)
         {
             Console.WriteLine(string.Join(", ", paletteSet.Select(v => v.ToString("X2"))));
         }
         else
         {
             Console.WriteLine("未找到调色板集合");
         }

         Console.WriteLine("\n2. 所有调色板集合:");
         foreach (var set in allPaletteSets)
         {
             Console.WriteLine(string.Join(", ", set.Select(v => v.ToString("X2"))));
         }

         Console.WriteLine("\n3. 剔除后的字典:");
         foreach (var kvp in uniqueData)
         {
             Console.WriteLine($"Index: {kvp.Key}, Value: {kvp.Value.ToString("X2")}");
         }

         Console.WriteLine($"\n4. 调色板开始位置的索引: {paletteStartIndex}");
         Console.WriteLine($"5. 像素开始位置的索引: {pixelStartIndex}");
     }
 }