using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Text;

namespace Fedatather
{
    // One frame every IntervalMs, played back in real time; each part holds one minute.
    sealed class GifSession : IDisposable
    {
        public const int DefaultIntervalMs = 2000;
        public readonly int IntervalMs, FramesPerPart;
        readonly List<GifRecording> parts = new List<GifRecording>();
        public readonly Size Size;
        public int FrameCount { get; private set; }
        public int PartCount { get { return (FrameCount + FramesPerPart - 1) / FramesPerPart; } }

        public GifSession(Size size, int intervalMs = DefaultIntervalMs)
        {
            Size = size;
            IntervalMs = ValidInterval(intervalMs.ToString());
            FramesPerPart = 60000 / IntervalMs;
        }

        // The choices offered in Settings; anything else falls back to the default.
        public static int ValidInterval(string ms)
        {
            return ms == "1000" || ms == "2000" || ms == "5000" ? int.Parse(ms) : DefaultIntervalMs;
        }

        public void AddFrame(Bitmap frame)
        {
            // A part left empty by a failed frame is reused, so only a full part starts a new one.
            if (parts.Count == 0 || parts[parts.Count - 1].FrameCount == FramesPerPart)
                parts.Add(new GifRecording(Size, IntervalMs / 10));
            parts[parts.Count - 1].AddFrame(frame);
            FrameCount++;
        }

        // One part saves under the chosen name (the save dialog already confirmed any overwrite).
        // Several save as name-1.gif, name-2.gif ..., zero-padded so they sort in order.
        public void Save(string path)
        {
            List<GifRecording> filled = parts.FindAll(delegate(GifRecording p) { return p.FrameCount > 0; });
            if (filled.Count == 1) { filled[0].Save(path); return; }
            string stem = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(path)), Path.GetFileNameWithoutExtension(path));
            string digits = "D" + filled.Count.ToString().Length;
            List<string> outputs = new List<string>();
            for (int i = 0; i < filled.Count; i++) outputs.Add(stem + "-" + (i + 1).ToString(digits) + ".gif");
            foreach (string output in outputs)
                if (File.Exists(output) || Directory.Exists(output))
                    throw new IOException("Already exists: " + output + ". Choose a different recording name.");
            int saved = 0;
            try
            {
                for (; saved < filled.Count; saved++) filled[saved].Save(outputs[saved], false);
            }
            catch
            {
                // Roll back only new files from this attempt; a retry can use the same name.
                for (int i = 0; i < saved; i++) File.Delete(outputs[i]);
                throw;
            }
        }

        public void Dispose() { foreach (GifRecording part in parts) part.Dispose(); }
    }

    // GDI+ supplies each frame's palette and LZW data; GIF89a supplies animation framing.
    // https://www.w3.org/Graphics/GIF/spec-gif89a.txt
    // One frame in memory at a time. The temporary recording is deleted when disposed.
    sealed class GifRecording : IDisposable
    {
        readonly FileStream stream;
        readonly BinaryWriter writer;
        public readonly Size Size;
        public int FrameCount { get; private set; }
        readonly int delay; // per frame, in hundredths of a second
        bool finished;

        public GifRecording(Size size, int delay = GifSession.DefaultIntervalMs / 10)
        {
            if (size.Width < 1 || size.Height < 1 || size.Width > 65535 || size.Height > 65535)
                throw new ArgumentOutOfRangeException("size");
            Size = size;
            this.delay = delay;
            string temp = Path.Combine(Path.GetTempPath(), "Fedatather-recording-" + Guid.NewGuid().ToString("N") + ".gif");
            stream = new FileStream(temp, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None, 65536, FileOptions.DeleteOnClose);
            writer = new BinaryWriter(stream);
        }

        public void AddFrame(Bitmap frame)
        {
            if (finished) throw new InvalidOperationException("Recording is finished.");
            if (frame.Size != Size) throw new ArgumentException("Frame size changed.");
            using (MemoryStream encoded = new MemoryStream())
            {
                frame.Save(encoded, ImageFormat.Gif);
                byte[] data = encoded.ToArray();
                int globalSize = (data[10] & 0x80) != 0 ? 3 * (1 << ((data[10] & 7) + 1)) : 0;
                int image = 13 + globalSize;
                while (data[image] == 0x21) // Ignore single-frame metadata.
                {
                    image += 2;
                    while (data[image] != 0) image += data[image] + 1;
                    image++;
                }
                if (data[image] != 0x2c) throw new InvalidDataException("Missing GIF image.");
                int packed = data[image + 9];
                bool local = (packed & 0x80) != 0;
                int palette = local ? image + 10 : 13;
                int bits = (local ? packed : data[10]) & 7;
                int paletteSize = 3 * (1 << (bits + 1));
                if (!local && globalSize == 0) throw new InvalidDataException("Missing GIF palette.");
                int pixels = image + 10 + (local ? paletteSize : 0), end = pixels + 1;
                while (data[end] != 0) end += data[end] + 1;
                long rollback = stream.Position;
                try
                {
                    if (FrameCount == 0)
                    {
                        writer.Write(Encoding.ASCII.GetBytes("GIF89a"));
                        writer.Write((ushort)Size.Width); writer.Write((ushort)Size.Height);
                        writer.Write(new byte[] { 0x70, 0, 0 }); // Each frame has its own palette.
                        writer.Write(new byte[] { 0x21, 0xff, 11 });
                        writer.Write(Encoding.ASCII.GetBytes("NETSCAPE2.0"));
                        writer.Write(new byte[] { 3, 1, 0, 0, 0 }); // Loop indefinitely.
                    }
                    writer.Write(new byte[] { 0x21, 0xf9, 4, 4, (byte)delay, (byte)(delay >> 8), 0, 0 });
                    writer.Write(data, image, 9);
                    writer.Write((byte)(0x80 | (packed & 0x40) | bits)); // Preserve interlacing.
                    writer.Write(data, palette, paletteSize);
                    writer.Write(data, pixels, end - pixels + 1);
                    writer.Flush();
                    FrameCount++;
                }
                catch
                {
                    stream.SetLength(rollback); stream.Position = rollback;
                    throw;
                }
            }
        }

        public void Save(string path, bool overwrite = true)
        {
            if (FrameCount == 0) throw new InvalidOperationException("No frames were captured.");
            if (!finished) { writer.Write((byte)0x3b); writer.Flush(); finished = true; }
            // Stage alongside the destination so a failed save leaves any existing file intact.
            string staged = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                stream.Position = 0;
                using (FileStream output = new FileStream(staged, FileMode.CreateNew, FileAccess.Write)) stream.CopyTo(output);
                if (overwrite && File.Exists(path)) File.Replace(staged, path, null); else File.Move(staged, path);
            }
            finally { if (File.Exists(staged)) File.Delete(staged); }
        }

        public void Dispose() { writer.Dispose(); }
    }
}
