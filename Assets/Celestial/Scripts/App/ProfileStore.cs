using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace Celestial
{
    // Two independent generations. A partial write cannot destroy the last valid slot.
    public sealed class ProfileStore
    {
        [Serializable]
        sealed class Envelope
        {
            public long serial;
            public string payload, checksum;
        }

        readonly string folder;
        long serial;
        public bool ReadOnly { get; private set; }
        public ProfileStore(string folder) => this.folder = folder;
        string PathFor(long n) => Path.Combine(folder, "sky-" + (n & 1) + ".json");

        static string Checksum(long n, string value)
        {
            using var hash = System.Security.Cryptography.SHA256.Create();
            return Convert.ToBase64String(hash.ComputeHash(Encoding.UTF8.GetBytes(n + "|" + value)));
        }

        public Observatory Load()
        {
            Observatory best = null;
            serial = 0;
            ReadOnly = false;
            for (int i = 0; i < 2; i++)
            {
                try
                {
                    if (!File.Exists(PathFor(i))) continue;
                    var packet = JsonUtility.FromJson<Envelope>(File.ReadAllText(PathFor(i)));
                    if (packet == null || packet.serial <= serial || (packet.serial & 1) != i ||
                        string.IsNullOrEmpty(packet.payload) || packet.checksum != Checksum(packet.serial, packet.payload)) continue;
                    var data = JsonUtility.FromJson<Observatory>(packet.payload);
                    if (data == null) continue;
                    if (data.version > 1) { ReadOnly = true; continue; }
                    if (data.version == 0) data.version = 1;
                    if (!data.Valid()) continue;
                    serial = packet.serial;
                    best = data;
                }
                catch (Exception ex) when (ex is IOException || ex is ArgumentException || ex is UnauthorizedAccessException) { }
            }
            if (best != null) return best;
            var fresh = new Observatory { endlessSeed = Guid.NewGuid().GetHashCode() };
            Save(fresh);
            return fresh;
        }

        public bool Save(Observatory data)
        {
            if (ReadOnly) return false;
            try
            {
                Directory.CreateDirectory(folder);
                var packet = new Envelope { serial = serial + 1, payload = JsonUtility.ToJson(data) };
                packet.checksum = Checksum(packet.serial, packet.payload);
                byte[] bytes = Encoding.UTF8.GetBytes(JsonUtility.ToJson(packet));
                using (var stream = new FileStream(PathFor(packet.serial), FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    stream.Write(bytes, 0, bytes.Length);
                    stream.Flush(true);
                }
                serial = packet.serial;
                return true;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                Debug.LogWarning("Could not save Celestial. " + ex.Message);
                return false;
            }
        }
    }
}
