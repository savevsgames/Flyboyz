using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace Flyboyz.Core
{
    // One local writer. I/O and unsupported-version failures propagate to the caller.
    public static class ProgressFile
    {
        private const string Prefix = "Flyboyz ", Header = Prefix + "2";
        private const int MaxBytes = 32768;

        private static string Digest(string body)
        {
            using var hash = SHA256.Create();
            return Convert.ToBase64String(hash.ComputeHash(Encoding.UTF8.GetBytes(body)));
        }

        private static string Encode(CampaignProgress state)
        {
            string snapshot = FormattableString.Invariant(
                $"{state.OpeningStep}{(int)state.Checkpoint}{state.Rank(Talent.Stealth)}{state.Rank(Talent.Strength)}{state.Rank(Talent.Toughness)}");
            var builder = new StringBuilder(snapshot);
            foreach (string id in state.Events) builder.Append('\n').Append(id);
            string body = builder.ToString();
            return Header + "\n" + Digest(body) + "\n" + body;
        }

        private static CampaignProgress Read(string path)
        {
            using var stream = File.OpenRead(path);
            if (stream.Length > MaxBytes) throw new InvalidDataException("Oversized progress file.");
            using var reader = new StreamReader(stream, Encoding.UTF8);
            string header = reader.ReadLine();
            bool legacy = header == Prefix + "1";
            if (!legacy && header != Header)
            {
                if (header != null && header.StartsWith(Prefix, StringComparison.Ordinal))
                    throw new NotSupportedException("Unsupported Flyboyz save version.");
                throw new InvalidDataException("Missing Flyboyz save header.");
            }
            string expected = reader.ReadLine();
            string body = reader.ReadToEnd();
            if (expected != Digest(body)) throw new InvalidDataException("Damaged progress file.");
            string[] lines = body.Split('\n');
            string snapshot = lines[0];
            var state = new CampaignProgress();
            if (snapshot.Length != 5 || !state.Advance(snapshot[0] - '0', (RescueCheckpoint)(snapshot[1] - '0')))
                throw new InvalidDataException("Invalid mission checkpoint.");
            for (int i = 1; i < lines.Length; i++)
                if (!state.MarkOnce(lines[i])) throw new InvalidDataException("Invalid or duplicate event.");
            if (legacy)
            {
                if (state.HasSeen("event.jackpot.staff")) state.MarkOnce("event.jackpot.staff_clear");
                if (state.HasSeen("event.opening.surface")) state.MarkOnce(StoryTable.Title);
                if (state.HasSeen("event.story.archive")) state.MarkOnce("event.story.rail_leak");
            }
            // Restore facts first. A lower reward budget refunds unaffordable ranks.
            for (int i = 0; i < 3; i++)
            {
                int rank = snapshot[i + 2] - '0';
                if (rank < 0 || rank > (legacy ? 2 : 9)) throw new InvalidDataException("Invalid rank.");
                for (int j = 0; j < rank; j++) if (!state.Spend((Talent)i)) break;
            }
            return state;
        }

        public static CampaignProgress Load(string path)
        {
            try { return Read(path); }
            catch (Exception e) when ((e is FileNotFoundException || e is InvalidDataException)
                                      && File.Exists(path + ".bak"))
            {
                return Read(path + ".bak");
            }
            catch (FileNotFoundException) { return new CampaignProgress(); }
        }

        public static string NewGame(string path)
        {
            string stats = Path.ChangeExtension(path, ".stats");
            string suffix = ".archive-" + Guid.NewGuid().ToString("N");
            var files = new[] { path, path + ".bak", stats, stats + ".bak" };
            int index = 0;
            try
            {
                for (; index < files.Length; index++)
                    if (File.Exists(files[index])) File.Move(files[index], files[index]+suffix);
                Save(path, new CampaignProgress());
                return suffix;
            }
            catch
            {
                while (index > 0)
                {
                    string file = files[--index];
                    if (File.Exists(file+suffix)) File.Move(file+suffix, file);
                }
                throw;
            }
        }

        public static void Save(string path, CampaignProgress state)
        {
            string backup = path + ".bak";
            bool replace = File.Exists(path);
            bool keepBackup = false;
            if (replace)
            {
                try { Read(path); }
                catch (InvalidDataException) when (File.Exists(backup))
                {
                    Read(backup); // Never rotate a damaged primary over a good backup.
                    keepBackup = true;
                }
            }
            if (File.Exists(backup) && !keepBackup)
            {
                try { Read(backup); }
                catch (InvalidDataException) when (replace) { } // A valid primary can replace it.
            }
            string temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                File.WriteAllText(temp, Encode(state));
                if (replace) File.Replace(temp, path, keepBackup ? null : backup);
                else File.Move(temp, path);
            }
            finally { File.Delete(temp); }
        }
    }
}
