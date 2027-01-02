using System;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace Flyboyz.Core
{
    // Same versioned envelope as ProgressFile, but a distinct body and no dependency in either direction.
    public static class PlayRecordFile
    {
        private const string Header = "Flyboyz 2", Marker = "PlayRecord 1";
        private const int MaxBytes = 256 * 1024;
        private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;
        private static readonly UTF8Encoding Utf8 = new UTF8Encoding(false, true);

        private static string Digest(string body)
        {
            using var hash = SHA256.Create();
            return Convert.ToBase64String(hash.ComputeHash(Utf8.GetBytes(body)));
        }

        private static string Encode(PlayRecord record)
        {
            var body = new StringBuilder(Marker);
            foreach (var entry in record.Chapters)
            {
                PlayTally t = entry.Value;
                body.AppendFormat(Invariant, "\n{0} {1:R} {2:R} {3:R} {4} {5} {6} {7} {8} {9} {10} {11} {12}",
                    entry.Key, t.ActiveSeconds, t.RetrySeconds, t.FlyLengths, t.Retries, t.Beaten, t.HitsTaken,
                    t.Blocks, t.Parries, t.Dodges, t.LongestChain, t.HealthOff ? 1 : 0,
                    t.BestReplaySeconds?.ToString("R", Invariant) ?? "-");
                foreach (Weapon weapon in Enum.GetValues(typeof(Weapon)))
                    body.Append(' ').Append(weapon).Append('=').Append(t.HitsWith(weapon).ToString(Invariant));
            }
            string text = body.ToString();
            return Header + "\n" + Digest(text) + "\n" + text;
        }

        private static long Count(string text)
        {
            if (!long.TryParse(text, NumberStyles.None, Invariant, out long n) || n > 10000000000L)
                throw new InvalidDataException("Bad count");
            return n;
        }

        private static double Measure(string text)
        {
            if (!double.TryParse(text, NumberStyles.Float, Invariant, out double n) || !(n >= 0 && n <= 1e12))
                throw new InvalidDataException("Bad measurement");
            return n;
        }

        private static PlayRecord Read(string path)
        {
            using var source = File.OpenRead(path);
            if (source.Length > MaxBytes) throw new InvalidDataException("Oversized stats");
            using var reader = new StreamReader(source, Utf8);
            if (reader.ReadLine() != Header) throw new InvalidDataException("Bad stats version");
            string checksum = reader.ReadLine();
            string body = reader.ReadToEnd();
            if (checksum != Digest(body)) throw new InvalidDataException("Damaged stats");
            string[] rows = body.Split('\n');
            if (rows[0] != Marker) throw new InvalidDataException("Not a play record");
            var record = new PlayRecord();
            for (int i = 1; i < rows.Length; ++i)
            {
                string[] cells = rows[i].Split(' ');
                if (cells.Length < 13 || cells[0].Length > 96 || !cells[0].StartsWith("chapter.", StringComparison.Ordinal)
                    || (cells[11] != "0" && cells[11] != "1")) throw new InvalidDataException("Invalid chapter stats");
                var tally = new PlayTally {
                    ActiveSeconds = Measure(cells[1]), RetrySeconds = Measure(cells[2]), FlyLengths = Measure(cells[3]),
                    Retries = Count(cells[4]), Beaten = Count(cells[5]), HitsTaken = Count(cells[6]),
                    Blocks = Count(cells[7]), Parries = Count(cells[8]), Dodges = Count(cells[9]),
                    LongestChain = Count(cells[10]), HealthOff = cells[11] == "1",
                    BestReplaySeconds = cells[12] == "-" ? (double?)null : Measure(cells[12])
                };
                var seen = new System.Collections.Generic.HashSet<Weapon>();
                for (int j = 13; j < cells.Length; j++)
                {
                    string[] pair = cells[j].Split('=');
                    if (pair.Length != 2 || !Enum.TryParse(pair[0], out Weapon weapon) ||
                        weapon.ToString() != pair[0] || !Enum.IsDefined(typeof(Weapon), weapon) || !seen.Add(weapon))
                        throw new InvalidDataException("Invalid weapon stats");
                    tally.AddHits(weapon, Count(pair[1]));
                }
                record.Chapters.Add(cells[0], tally);
            }
            return record;
        }

        private static bool Unavailable(Exception e) => e is IOException || e is InvalidDataException ||
            e is UnauthorizedAccessException || e is ArgumentException || e is NotSupportedException ||
            e is System.Security.SecurityException;

        private static PlayRecord TryRead(string path)
        {
            try { return Read(path); }
            catch (Exception e) when (Unavailable(e)) { return null; }
        }

        public static PlayRecord Load(string path) => TryRead(path) ?? TryRead(path + ".bak") ?? new PlayRecord();

        public static bool TryExport(string path, PlayRecord record)
        {
            try
            {
                using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write);
                using var writer = new StreamWriter(stream, Utf8);
                writer.Write(record.ToText());
                return true;
            }
            catch (Exception e) when (Unavailable(e)) { return false; }
        }

        public static bool TrySave(string path, PlayRecord record)
        {
            string temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                string data = Encode(record);
                if (Utf8.GetByteCount(data) > MaxBytes) return false;
                File.WriteAllText(temp, data, Utf8);
                if (File.Exists(path))
                    File.Replace(temp, path, TryRead(path) == null ? null : path + ".bak");
                else File.Move(temp, path);
                return true;
            }
            catch (Exception e) when (Unavailable(e)) { return false; }
            finally
            {
                try { File.Delete(temp); }
                catch (Exception e) when (Unavailable(e)) { }
            }
        }
    }
}
