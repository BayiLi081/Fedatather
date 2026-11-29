using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;

namespace Fedatather
{
    sealed class BookmarkFolder
    {
        public string Group, Name;
        // Newest first. The first five are visible; the rest belong to the automatic Others submenu.
        public readonly List<FoldedPage> Pages = new List<FoldedPage>();
    }

    sealed class Bookmarks
    {
        public static readonly string[] Groups = { "Work", "Life", "Others" };
        public const int TopCount = 5;
        readonly string path;
        public readonly List<BookmarkFolder> Folders = new List<BookmarkFolder>();

        public Bookmarks(string path)
        {
            this.path = path;
            if (!File.Exists(path)) return;
            List<object> rows = Json.Parse(File.ReadAllText(path, Encoding.UTF8)) as List<object>;
            if (rows == null) throw new FormatException("Invalid bookmarks file.");
            foreach (object value in rows)
            {
                Dictionary<string, object> row = value as Dictionary<string, object>;
                string group = Json.Str(row, "group"), name = Json.Str(row, "name");
                Validate(group, name);
                if (Find(group, name) != null) throw new FormatException("Duplicate bookmark folder.");
                BookmarkFolder folder = new BookmarkFolder { Group = group, Name = name };
                object entries;
                if (!row.TryGetValue("pages", out entries) || !(entries is List<object>))
                    throw new FormatException("Invalid bookmark pages.");
                foreach (object entry in (List<object>)entries)
                {
                    Dictionary<string, object> page = entry as Dictionary<string, object>;
                    string url = Json.Str(page, "url");
                    if (!AllowedUrl(url)) throw new FormatException("Invalid bookmark URL.");
                    folder.Pages.Add(new FoldedPage { Title = Json.Str(page, "title"), Url = url });
                }
                Folders.Add(folder);
            }
        }

        public static bool AllowedUrl(string url)
        {
            Uri uri;
            return Uri.TryCreate(url, UriKind.Absolute, out uri) &&
                (uri.Scheme == "https" || uri.Scheme == "http" || uri.Scheme == "file");
        }

        static void Validate(string group, string name)
        {
            if (Array.IndexOf(Groups, group) < 0 || string.IsNullOrWhiteSpace(name) || name.Length > 80 || name.Trim() != name)
                throw new ArgumentException("Choose Work, Life or Others and a folder name of 1–80 characters.");
            foreach (char c in name) if (char.IsControl(c)) throw new ArgumentException("Folder names cannot contain control characters.");
        }

        BookmarkFolder Find(string group, string name)
        {
            return Folders.Find(delegate(BookmarkFolder f) { return f.Group == group && string.Equals(f.Name, name, StringComparison.OrdinalIgnoreCase); });
        }

        // Reload under a cross-process lock so browser and web-app windows cannot overwrite each other's saves.
        public static void SavePage(string path, string group, string name, FoldedPage page)
        {
            Validate(group, name);
            if (page == null || !AllowedUrl(page.Url)) throw new ArgumentException("This page cannot be bookmarked.");
            using (Mutex gate = new Mutex(false, "Local\\FedatatherBookmarks"))
            {
                bool held = false;
                try
                {
                    try { held = gate.WaitOne(5000); } catch (AbandonedMutexException) { held = true; }
                    if (!held) throw new IOException("Bookmarks are busy. Please try again.");
                    Bookmarks store = new Bookmarks(path);
                    BookmarkFolder folder = store.Find(group, name);
                    if (folder == null) { folder = new BookmarkFolder { Group = group, Name = name }; store.Folders.Add(folder); }
                    folder.Pages.RemoveAll(delegate(FoldedPage p) { return p.Url == page.Url; });
                    folder.Pages.Insert(0, page);
                    store.Save();
                }
                finally { if (held) gate.ReleaseMutex(); }
            }
        }

        void Save()
        {
            StringBuilder json = new StringBuilder("[");
            foreach (BookmarkFolder folder in Folders)
            {
                if (json.Length > 1) json.Append(',');
                json.Append("{\"group\":").Append(Json.Quote(folder.Group)).Append(",\"name\":").Append(Json.Quote(folder.Name)).Append(",\"pages\":[");
                for (int i = 0; i < folder.Pages.Count; i++)
                {
                    if (i > 0) json.Append(',');
                    json.Append("{\"title\":").Append(Json.Quote(folder.Pages[i].Title)).Append(",\"url\":").Append(Json.Quote(folder.Pages[i].Url)).Append('}');
                }
                json.Append("]}");
            }
            json.Append(']');
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string temp = path + ".tmp";
            File.WriteAllText(temp, json.ToString(), Encoding.UTF8);
            if (File.Exists(path)) File.Replace(temp, path, null); else File.Move(temp, path);
        }
    }
}
