using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEngine;

namespace NprLab.Tests
{
    /// <summary>Reads the tables of Docs/combat/ficha.md. The tests take the expected values from here, never from the code or fight.json.</summary>
    static class Ficha
    {
        static readonly string[] lines = File.ReadAllLines(Path.Combine(Application.dataPath, "../Docs/combat/ficha.md"));

        /// <summary>Rows of the only table whose header starts with these columns.</summary>
        public static List<Dictionary<string, string>> Table(params string[] firstColumns)
        {
            int at = -1;
            for (int i = 0; i + 1 < lines.Length; i++)
            {
                if (!lines[i + 1].StartsWith("| ---") || !Cells(lines[i]).Take(firstColumns.Length).SequenceEqual(firstColumns)) continue;
                if (at >= 0) throw new InvalidDataException("ficha.md has two tables starting with " + string.Join(", ", firstColumns));
                at = i;
            }
            if (at < 0) throw new InvalidDataException("ficha.md has no table starting with " + string.Join(", ", firstColumns));
            var names = Cells(lines[at]);
            var rows = new List<Dictionary<string, string>>();
            for (int i = at + 2; i < lines.Length && lines[i].StartsWith("|"); i++)
            {
                var cells = Cells(lines[i]);
                if (cells.Length != names.Length) throw new InvalidDataException($"ficha.md line {i + 1} has {cells.Length} cells, expected {names.Length}");
                rows.Add(names.Zip(cells, (n, c) => (n, c)).ToDictionary(p => p.n, p => p.c));
            }
            return rows;
        }

        public static List<Dictionary<string, string>> Heroine => Table("id", "golpe", "comando");
        public static List<Dictionary<string, string>> Cancels => Table("id_origem", "id_destino", "a_partir_ms");
        public static List<Dictionary<string, string>> Enemy => Table("id", "golpe", "fase", "sinal_visual");
        public static List<Dictionary<string, string>> System => Table("parametro", "valor");

        public static float Param(string name) => Number(System.Single(r => r["parametro"] == name)["valor"]);
        public static float Number(string cell) => cell == "n/a" ? -1f : float.Parse(cell, CultureInfo.InvariantCulture);

        static string[] Cells(string line) => line.StartsWith("|") ? line.Trim().Trim('|').Split('|').Select(c => c.Trim()).ToArray() : Array.Empty<string>();
    }
}
