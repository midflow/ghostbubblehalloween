using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace GhostBubble
{
    // Each account has two independent generations. Never remove the last verified one.
    public sealed class ProfileStore
    {
        const int SizeLimit = 256 * 1024;
        readonly string[] slots;
        readonly string owner;
        int active = -1;
        long revision;
        bool writable;
        public bool Recovered { get; private set; }

        public ProfileStore(string directory, string account)
        {
            if (string.IsNullOrWhiteSpace(account)) throw new ArgumentException(nameof(account));
            owner = account;
            string prefix = Path.Combine(directory, "gb-" + Digest(Encoding.UTF8.GetBytes(owner)));
            slots = new[] { prefix + ".a", prefix + ".b" };
        }

        static string Digest(byte[] data)
        {
            using var sha = SHA256.Create();
            return BitConverter.ToString(sha.ComputeHash(data)).Replace("-", "");
        }

        public static byte[] Encode(Profile value)
        {
            string json = JsonUtility.ToJson(value);
            return Encoding.UTF8.GetBytes(Digest(Encoding.UTF8.GetBytes(json)) + "\n" + json);
        }

        public static Profile Decode(byte[] data, string owner)
        {
            if (data == null || data.Length <= 65 || data.Length > SizeLimit || data[64] != '\n') return null;
            var json = Encoding.UTF8.GetString(data, 65, data.Length - 65);
            if (Encoding.ASCII.GetString(data, 0, 64) != Digest(Encoding.UTF8.GetBytes(json))) return null;
            try
            {
                var value = JsonUtility.FromJson<Profile>(json);
                if (value == null) return null;
                if (value.schema > 2) throw new NotSupportedException("A newer save schema exists");
                if (value.owner != owner) throw new InvalidDataException("Profile owner mismatch");
                // JsonUtility may leave missing fields null for pre-mode schema 2.
                if (!json.Contains("\"modeScores\"") && !json.Contains("\"modeStars\"") && !json.Contains("\"modeOpen\""))
                {
                    value.modeScores = new int[75];
                    value.modeStars = new int[75];
                    value.modeOpen = new[] {1,1,1};
                }
                if (value.modeScores?.Length==75 && value.modeStars?.Length==75 && value.modeOpen?.Length==3)
                {
                    Array.Resize(ref value.modeScores,115);
                    Array.Resize(ref value.modeStars,115);
                    Array.Resize(ref value.modeOpen,5);
                    value.modeOpen[3] = value.modeOpen[4] = 1;
                }
                if (value.pressureSession?.mode==0) value.pressureSession=null;
                if (value.session?.level == 0) value.session = null;
                return value.Valid(owner) ? value : null;
            }
            catch (ArgumentException) { return null; }
        }

        public Profile Load(Func<Profile> migrate)
        {
            writable = false;
            active = -1;
            revision = 0;
            Recovered = false;
            Profile latest = null;
            for (int i = 0; i < slots.Length; i++)
            {
                if (!File.Exists(slots[i])) continue;
                var candidate = new FileInfo(slots[i]).Length <= SizeLimit
                    ? Decode(File.ReadAllBytes(slots[i]), owner) : null;
                if (candidate == null) { Recovered = true; continue; }
                if (latest != null && candidate.revision <= latest.revision) continue;
                active = i;
                latest = candidate;
                revision = latest.revision;
            }
            if (latest == null && Recovered) throw new InvalidDataException("No intact save generation");
            if (latest == null) latest = migrate();
            if (!latest.Valid(owner)) throw new InvalidDataException("Invalid migration result");
            writable = true;
            return latest;
        }

        public void Save(Profile value)
        {
            if (!writable || value.revision != revision || !value.Valid(owner))
                throw new InvalidOperationException("Stale, invalid or read-only profile");
            var next = active == 0 ? 1 : 0;
            string path = slots[next];
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string temp = path + ".tmp";
            long oldTime = value.savedUtc;
            try
            {
                value.revision = checked(revision + 1);
                value.savedUtc = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                byte[] data = Encode(value);
                using (var file = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    file.Write(data, 0, data.Length);
                    file.Flush(true);
                }
                if (Decode(File.ReadAllBytes(temp), owner)?.revision != value.revision)
                    throw new IOException("Failed to verify saved data");
                // Crash between delete and rename leaves the active slot untouched.
                if (File.Exists(path)) File.Delete(path);
                File.Move(temp, path);
                active = next;
                revision = value.revision;
            }
            catch
            {
                value.savedUtc = oldTime;
                value.revision = revision;
                throw;
            }
        }
    }
}
