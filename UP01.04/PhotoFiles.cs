using System.IO;

namespace UP01._04
{
    public static class PhotoFiles
    {
        public static string Find(string? photo)
        {
            string folder = Path.Combine(AppContext.BaseDirectory, "image");
            string stub = Path.Combine(folder, "picture.png");

            if (photo == null || photo == "")
            {
                return stub;
            }

            string direct = photo;
            if (Path.IsPathRooted(photo) == false)
            {
                direct = Path.Combine(AppContext.BaseDirectory, photo.Replace("/", "\\"));
            }

            if (File.Exists(direct))
            {
                return direct;
            }

            // В базе записано 1.jpg, а в папке image файл называется 1.png.
            string name = Path.GetFileNameWithoutExtension(photo);
            if (name != "" && Directory.Exists(folder))
            {
                string[] files = Directory.GetFiles(folder, name + ".*");
                if (files.Length > 0)
                {
                    return files[0];
                }
            }

            return stub;
        }

        public static string Copy(string source, int id)
        {
            string folder = Path.Combine(AppContext.BaseDirectory, "image");
            Directory.CreateDirectory(folder);
            string ext = Path.GetExtension(source);
            if (ext == "")
            {
                ext = ".jpg";
            }

            string fileName = "photo_" + id + "_" + DateTime.Now.ToString("HHmmss") + ext;
            string full = Path.Combine(folder, fileName);
            File.Copy(source, full, true);
            return "image/" + fileName;
        }

        // При удалении товара убираем только фото, которое администратор сам загрузил.
        public static void DeleteUploaded(string? photo)
        {
            if (photo == null || photo == "")
            {
                return;
            }

            string file = Path.GetFileName(photo).ToLower();
            if (file.StartsWith("photo_") == false)
            {
                return;
            }

            DeleteOld(photo);
        }

        // Удаляем прошлое фото товара. Заглушку и логотип не трогаем.
        public static void DeleteOld(string? photo)
        {
            if (photo == null || photo == "")
            {
                return;
            }

            string full = Find(photo);
            string file = Path.GetFileName(full).ToLower();
            if (file == "picture.png" || file == "icon.png" || file == "icon.jpg" || file == "icon.ico")
            {
                return;
            }

            if (File.Exists(full))
            {
                File.Delete(full);
            }
        }
    }
}
