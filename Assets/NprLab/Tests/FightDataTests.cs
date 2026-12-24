using System.Collections.Generic;
using System.IO;
using System.Linq;
using NprLab.Combat;
using NUnit.Framework;
using UnityEngine;

namespace NprLab.Tests
{
    /// <summary>D1-visao, criterion 1: fight.json says the same as the tables of the ficha.</summary>
    public sealed class FightDataTests
    {
        static readonly FightFile file = JsonUtility.FromJson<FightFile>(File.ReadAllText(Path.Combine(Application.dataPath, "NprLab/Data/Combat/fight.json")));

        [Test] public void Heroine_table() => Same(Ficha.Heroine, file.heroina);
        [Test] public void Cancel_table() => Same(Ficha.Cancels, file.cancelamentos);
        [Test] public void Enemy_table() => Same(Ficha.Enemy, file.inimigo);
        [Test] public void System_table() => Same(Ficha.System, file.sistema);

        static void Same<T>(List<Dictionary<string, string>> table, T[] rows)
        {
            Assert.That(rows.Length, Is.EqualTo(table.Count), "number of rows");
            var wrong = new List<string>();
            for (int i = 0; i < rows.Length; i++)
            foreach (var (column, cell) in table[i].Select(p => (p.Key, p.Value)))
            {
                var field = typeof(T).GetField(column);
                Assert.That(field, Is.Not.Null, $"fight.json has no field {column}");
                object value = field.GetValue(rows[i]);
                bool same = value is string s ? s == (cell == "n/a" ? "-1" : cell) : Mathf.Abs(System.Convert.ToSingle(value) - Ficha.Number(cell)) < 1e-4f;
                if (!same) wrong.Add($"row {i + 1} ({table[i].Values.First()}), {column}: ficha {cell}, json {value}");
            }
            Assert.That(wrong, Is.Empty);
        }
    }
}
