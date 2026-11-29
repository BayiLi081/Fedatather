using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Web.WebView2.Core;

namespace Fedatather
{
    sealed class MarkdownExport
    {
        public string Title, Text;
        public int MissingImages;
        public readonly Dictionary<string, byte[]> Images = new Dictionary<string, byte[]>();
    }

    static class WebMarkdown
    {
        const int MaxImageBytes = 10 * 1024 * 1024, MaxTotalBytes = 50 * 1024 * 1024, MaxImages = 200;

        static async Task<string> Timed(Task<string> task)
        {
            if (await Task.WhenAny(task, Task.Delay(20000)) != task) throw new TimeoutException("The page did not respond. Please try again when it has finished loading.");
            return await task;
        }

        public static async Task<MarkdownExport> Capture(CoreWebView2 page, bool pictures)
        {
            string source = page.Source;
            string script = Embedded.Text("web-markdown.js").Replace("__INCLUDE_IMAGES__", pictures ? "true" : "false");
            Dictionary<string, object> data = Json.Parse(await Timed(page.ExecuteScriptAsync(script))) as Dictionary<string, object>;
            if (data == null) throw new InvalidOperationException("This page cannot be converted to Markdown.");
            MarkdownExport result = new MarkdownExport { Title = Json.Str(data, "title"), Text = Json.Str(data, "markdown") };
            if (string.IsNullOrWhiteSpace(result.Text)) throw new InvalidOperationException("There is no readable page text to export.");
            Dictionary<string, string[]> resources = new Dictionary<string, string[]>();
            if (pictures)
            {
                try
                {
                    await Timed(page.CallDevToolsProtocolMethodAsync("Page.enable", "{}"));
                    Dictionary<string, object> tree = Json.Parse(await Timed(page.CallDevToolsProtocolMethodAsync("Page.getResourceTree", "{}"))) as Dictionary<string, object>;
                    object frameTree;
                    if (tree != null && tree.TryGetValue("frameTree", out frameTree)) Collect(frameTree, resources);
                }
                catch { /* Data URLs can still be exported without a resource tree. */ }
            }
            List<object> images = data["images"] as List<object>;
            int total = 0, index = 0;
            foreach (object value in images)
            {
                Dictionary<string, object> image = value as Dictionary<string, object>;
                string url = Json.Str(image, "url"), marker = Json.Str(image, "marker"), alt = Json.Str(image, "alt");
                string replacement = alt.Length > 0 ? alt + " (image unavailable)" : "(Image unavailable)";
                try
                {
                    if (index >= MaxImages || total >= MaxTotalBytes) throw new IOException("Image limit reached.");
                    byte[] bytes; string mime;
                    string inline = Json.Str(image, "data");
                    if (inline.Length == 0 && url.StartsWith("data:image/", StringComparison.OrdinalIgnoreCase)) inline = url;
                    if (inline.Length > 0)
                    {
                        int comma = inline.IndexOf(',');
                        if (comma < 0) throw new FormatException();
                        mime = inline.Substring(5, inline.IndexOf(';') > 0 ? inline.IndexOf(';') - 5 : comma - 5);
                        if (inline.Length > MaxImageBytes * 2) throw new IOException("Image too large.");
                        bytes = inline.Substring(0, comma).EndsWith(";base64", StringComparison.OrdinalIgnoreCase)
                            ? Convert.FromBase64String(inline.Substring(comma + 1)) : Encoding.UTF8.GetBytes(Uri.UnescapeDataString(inline.Substring(comma + 1)));
                    }
                    else
                    {
                        string[] resource;
                        if (!resources.TryGetValue(url, out resource)) throw new IOException("Image not loaded.");
                        mime = resource[1];
                        Dictionary<string, object> content = Json.Parse(await Timed(page.CallDevToolsProtocolMethodAsync("Page.getResourceContent",
                            "{\"frameId\":" + Json.Quote(resource[0]) + ",\"url\":" + Json.Quote(url) + "}"))) as Dictionary<string, object>;
                        string body = Json.Str(content, "content");
                        if (body.Length > MaxImageBytes * 2) throw new IOException("Image too large.");
                        object encoded;
                        bytes = content.TryGetValue("base64Encoded", out encoded) && encoded is bool && (bool)encoded
                            ? Convert.FromBase64String(body) : Encoding.UTF8.GetBytes(body);
                    }
                    if (bytes.Length == 0 || bytes.Length > MaxImageBytes || total + bytes.Length > MaxTotalBytes) throw new IOException("Image too large.");
                    string name = "images/image-" + (++index).ToString("D3") + Extension(mime);
                    result.Images.Add(name, bytes); total += bytes.Length;
                    replacement = "![" + alt + "](" + name + ")";
                }
                catch { result.MissingImages++; }
                result.Text = result.Text.Replace(marker, replacement);
                if (page.Source != source) throw new InvalidOperationException("The page changed during export. Please try again.");
            }
            if (page.Source != source) throw new InvalidOperationException("The page changed during export. Please try again.");
            return result;
        }

        static void Collect(object value, Dictionary<string, string[]> resources)
        {
            Dictionary<string, object> tree = value as Dictionary<string, object>; object v;
            if (tree == null) return;
            string frame = tree.TryGetValue("frame", out v) ? Json.Str(v as Dictionary<string, object>, "id") : "";
            if (tree.TryGetValue("resources", out v) && v is List<object>) foreach (object item in (List<object>)v)
            {
                Dictionary<string, object> r = item as Dictionary<string, object>;
                if (Json.Str(r, "type") == "Image") resources[Json.Str(r, "url")] = new[] { frame, Json.Str(r, "mimeType") };
            }
            if (tree.TryGetValue("childFrames", out v) && v is List<object>) foreach (object child in (List<object>)v) Collect(child, resources);
        }

        static string Extension(string mime)
        {
            switch ((mime ?? "").Split(';')[0].ToLowerInvariant())
            {
                case "image/jpeg": return ".jpg"; case "image/png": return ".png";
                case "image/gif": return ".gif"; case "image/webp": return ".webp";
                case "image/svg+xml": return ".svg"; case "image/avif": return ".avif";
                case "image/bmp": return ".bmp"; case "image/x-icon": return ".ico";
                default: return ".img";
            }
        }

        public static string FileName(string title)
        {
            foreach (char c in Path.GetInvalidFileNameChars()) title = (title ?? "").Replace(c, '_');
            title = (title ?? "").Trim().TrimEnd('.');
            if (title.Length > 100) title = title.Substring(0, 100);
            return "Page - " + (title.Length == 0 ? "Untitled" : title);
        }

        public static void Save(MarkdownExport export, string path, bool pictures)
        {
            string temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                if (pictures)
                {
                    using (FileStream file = File.Create(temp))
                    using (ZipArchive zip = new ZipArchive(file, ZipArchiveMode.Create))
                    {
                        using (StreamWriter writer = new StreamWriter(zip.CreateEntry("page.md", CompressionLevel.Optimal).Open(), new UTF8Encoding(false))) writer.Write(export.Text);
                        foreach (KeyValuePair<string, byte[]> image in export.Images)
                            using (Stream stream = zip.CreateEntry(image.Key, CompressionLevel.Optimal).Open()) stream.Write(image.Value, 0, image.Value.Length);
                    }
                }
                else File.WriteAllText(temp, export.Text, new UTF8Encoding(false));
                if (File.Exists(path)) File.Replace(temp, path, null); else File.Move(temp, path);
            }
            finally { if (File.Exists(temp)) File.Delete(temp); }
        }
    }
}
