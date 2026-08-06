using System.Diagnostics;
using System.IO;
using System.Text.RegularExpressions;

namespace PM_QuanLyNhanSu.Services;

public static class ContractFileStorage
{
    private static readonly Regex UnsafeFileNameCharacters =
        new(@"[^a-z0-9_-]+", RegexOptions.Compiled);

    public static StoredContractFile CopyPdfToStorage(
        string sourcePath,
        string employeeCode,
        string contractCode)
    {
        if (string.IsNullOrWhiteSpace(sourcePath)
            || !File.Exists(sourcePath))
        {
            throw new FileNotFoundException(
                "Không tìm thấy file PDF đã chọn.",
                sourcePath);
        }

        string extension = Path.GetExtension(sourcePath);

        if (!string.Equals(
                extension,
                ".pdf",
                StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                "Hợp đồng chỉ hỗ trợ file PDF.");
        }

        string safeEmployeeCode = MakeSafeName(employeeCode);
        string safeContractCode = MakeSafeName(contractCode);

        string relativePath = Path.Combine(
                "contracts",
                safeEmployeeCode,
                $"{safeContractCode}-{Guid.NewGuid():N}.pdf")
            .Replace('\\', '/');

        string absolutePath = ResolveAbsolutePath(relativePath);
        string? directory = Path.GetDirectoryName(absolutePath);

        if (string.IsNullOrWhiteSpace(directory))
        {
            throw new InvalidOperationException(
                "Không xác định được thư mục lưu hợp đồng.");
        }

        Directory.CreateDirectory(directory);
        File.Copy(sourcePath, absolutePath, overwrite: false);

        return new StoredContractFile(relativePath, absolutePath);
    }

    public static string ResolveAbsolutePath(
        string relativeOrAbsolutePath)
    {
        if (string.IsNullOrWhiteSpace(relativeOrAbsolutePath))
        {
            return string.Empty;
        }

        if (Path.IsPathRooted(relativeOrAbsolutePath))
        {
            return Path.GetFullPath(relativeOrAbsolutePath);
        }

        string normalized = relativeOrAbsolutePath
            .Replace('/', Path.DirectorySeparatorChar)
            .Replace('\\', Path.DirectorySeparatorChar);

        return Path.GetFullPath(
            Path.Combine(AppContext.BaseDirectory, normalized));
    }

    public static bool Exists(string? relativeOrAbsolutePath)
    {
        return !string.IsNullOrWhiteSpace(relativeOrAbsolutePath)
               && File.Exists(ResolveAbsolutePath(relativeOrAbsolutePath));
    }

    public static void OpenPdf(string relativeOrAbsolutePath)
    {
        string absolutePath = RequireExistingPdf(relativeOrAbsolutePath);

        Process.Start(new ProcessStartInfo
        {
            FileName = absolutePath,
            UseShellExecute = true
        });
    }

    public static void PrintPdf(string relativeOrAbsolutePath)
    {
        string absolutePath = RequireExistingPdf(relativeOrAbsolutePath);

        Process.Start(new ProcessStartInfo
        {
            FileName = absolutePath,
            Verb = "print",
            UseShellExecute = true,
            CreateNoWindow = true
        });
    }

    public static void TryDelete(string? relativeOrAbsolutePath)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(relativeOrAbsolutePath))
            {
                return;
            }

            string absolutePath = ResolveAbsolutePath(relativeOrAbsolutePath);

            if (File.Exists(absolutePath))
            {
                File.Delete(absolutePath);
            }
        }
        catch
        {
            // Không làm hỏng giao dịch dữ liệu chỉ vì không xóa được file cũ.
        }
    }

    private static string RequireExistingPdf(string path)
    {
        string absolutePath = ResolveAbsolutePath(path);

        if (!File.Exists(absolutePath))
        {
            throw new FileNotFoundException(
                "Không tìm thấy file PDF hợp đồng.",
                absolutePath);
        }

        return absolutePath;
    }

    private static string MakeSafeName(string value)
    {
        string normalized = UnsafeFileNameCharacters
            .Replace(value.Trim().ToLowerInvariant(), "-")
            .Trim('-');

        return string.IsNullOrWhiteSpace(normalized)
            ? "contract"
            : normalized;
    }
}

public sealed record StoredContractFile(
    string RelativePath,
    string AbsolutePath);