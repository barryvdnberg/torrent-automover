namespace TorrentPipeline.Core.Mover;

public static class FileMover
{
    public static void Copy(string sourcePath, string destinationPath, bool overwrite)
    {
        string tempDestination = destinationPath + ".part";
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(destinationPath)!);
            File.Copy(sourcePath, tempDestination, overwrite: overwrite);
        }
        catch (Exception ex)
        {
            throw new Exception($"Failed to copy file from \"{sourcePath}\" to \"{destinationPath}\": {ex.Message}", ex);
        }

        try
        {
            File.Move(tempDestination, destinationPath, overwrite: overwrite);

        }
        catch (Exception ex)
        {
            throw new Exception($"Failed to move temporary file from \"{tempDestination}\" to \"{destinationPath}\": {ex.Message}", ex);
        }
    }
    public static void Copy(string sourcePath, string destinationPath)
    {
        Copy(sourcePath, destinationPath, overwrite: false);
    }

    public static void Move(string sourcePath, string destinationPath, bool overwrite)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(destinationPath)!);
            File.Move(sourcePath, destinationPath, overwrite: overwrite);
        }
        catch (Exception ex)
        {
            throw new Exception($"Failed to move file from \"{sourcePath}\" to \"{destinationPath}\": {ex.Message}", ex);
        }
    }
    public static void Move(string sourcePath, string destinationPath)
    {
        Move(sourcePath, destinationPath, overwrite: false);
    }

    public static void Rename(string sourcePath, string newFileName, bool overwrite)
    {
        string folderPath = Path.GetDirectoryName(sourcePath) ?? throw new Exception($"Source path \"{sourcePath}\" does not have a valid directory.");
        string destinationPath = Path.Combine(folderPath, newFileName);
        Move(sourcePath, destinationPath, overwrite: overwrite);
    }
    public static void Rename(string sourcePath, string newFileName)
    {
        Rename(sourcePath, newFileName, overwrite: false);
    }

    public static void Delete(string filePath)
    {
        try
        {
            File.Delete(filePath);
        }
        catch (Exception ex)
        {
            throw new Exception($"Failed to delete file \"{filePath}\": {ex.Message}", ex);
        }
    }
}