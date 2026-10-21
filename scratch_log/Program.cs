using System;
using System.IO;
using System.Collections.Generic;

class Program
{
    static void Main()
    {
        string logPath = @"C:\Users\Dunno\AppData\Local\Unity\Editor\Editor.log";
        if (!File.Exists(logPath)) return;
        var allLines = new List<string>();
        using (var fs = new FileStream(logPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
        using (var sr = new StreamReader(fs))
        {
            string line;
            while ((line = sr.ReadLine()) != null) allLines.Add(line);
        }

        string scenePath = @"C:\Users\Dunno\Desktop\PanicKitchen\Assets\_Menu\Scenes\MainMenu_Scene.unity";
        var lines = File.ReadAllLines(scenePath);
        for (int i = 25035; i < Math.Min(lines.Length, 25160); i++)
        {
            Console.WriteLine($"{i+1}: {lines[i]}");
        }
    }
}
