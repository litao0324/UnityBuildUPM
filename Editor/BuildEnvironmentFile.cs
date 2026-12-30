using System;
using System.IO;
using UnityEditor;

namespace KKMobile.UnityBuildExporter
{
    public static class BuildEnvironmentFile
    {
        private const string FilePath = "Assets/Editor/Env.txt";

        // 第一位记录前端，第二位记录后台。两位分别取值，保留前导零。
        public static void Read(out bool isProduction, out bool isProductionBackend)
        {
            string content = File.ReadAllText(FilePath).Trim();
            if (content.Length != 2 || !IsEnvironmentBit(content[0]) || !IsEnvironmentBit(content[1]))
            {
                throw new FormatException($"{FilePath} must contain 00, 01, 10 or 11.");
            }

            isProduction = content[0] == '1';
            isProductionBackend = content[1] == '1';
        }

        public static void Write(bool isProduction, bool isProductionBackend)
        {
            string content = (isProduction ? "1" : "0") + (isProductionBackend ? "1" : "0");
            File.WriteAllText(FilePath, content);
            AssetDatabase.Refresh();
        }

        private static bool IsEnvironmentBit(char value)
        {
            return value == '0' || value == '1';
        }
    }
}
