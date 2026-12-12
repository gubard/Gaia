namespace Gaia.Helpers;

public static class DirectoryInfoExtension
{
    extension(DirectoryInfo dir)
    {
        public FileInfo ToFile(string fileName)
        {
            return new(Path.Combine(dir.FullName, fileName));
        }

        public DirectoryInfo Combine(string segment)
        {
            return new(Path.Combine(dir.FullName, segment));
        }

        public DirectoryInfo CreateIfNotExists()
        {
            if (!dir.Exists)
            {
                dir.Create();
            }

            return dir;
        }
    }
}
