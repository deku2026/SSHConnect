using System.Diagnostics;
using System.Text;

Console.InputEncoding = Encoding.UTF8;
Console.OutputEncoding = Encoding.UTF8;

const string DefaultRoot = @"C:\MyFile\dev";

string root = PromptForRoot(DefaultRoot);
if (string.IsNullOrWhiteSpace(root))
{
    Console.WriteLine("未提供有效目录，退出。");
    return;
}

if (!Directory.Exists(root))
{
    Console.WriteLine($"目录不存在: {root}");
    return;
}

List<VpsEntry> entries = ScanVpsEntries(root);
if (entries.Count == 0)
{
    Console.WriteLine("未找到符合结构的VPS目录。");
    return;
}

while (true)
{
    Console.WriteLine();
    Console.WriteLine("发现以下VPS目录：");
    for (int i = 0; i < entries.Count; i++)
    {
        VpsEntry e = entries[i];
        Console.WriteLine($"{i + 1}. {e.Name}  {e.User}@{e.Ip}");
    }
    Console.WriteLine("输入编号连接，或输入 q 退出：");

    string? input = Console.ReadLine();
    if (string.Equals(input, "q", StringComparison.OrdinalIgnoreCase))
        return;

    if (!int.TryParse(input, out int index) || index < 1 || index > entries.Count)
    {
        Console.WriteLine("输入无效，请重试。");
        continue;
    }

    VpsEntry selected = entries[index - 1];
    ConnectSsh(selected);
}

static string PromptForRoot(string defaultRoot)
{
    Console.WriteLine($"默认目录: {defaultRoot}");
    Console.Write("输入目录（回车使用默认）：");
    string? input = Console.ReadLine();
    return string.IsNullOrWhiteSpace(input) ? defaultRoot : input.Trim();
}

static List<VpsEntry> ScanVpsEntries(string root)
{
    List<VpsEntry> results = new();
    IEnumerable<string> dirs;

    try
    {
        dirs = Directory.EnumerateDirectories(root, "*", SearchOption.AllDirectories);
    }
    catch (Exception ex)
    {
        Console.WriteLine($"遍历目录失败: {ex.Message}");
        return results;
    }

    foreach (string dir in dirs)
    {
        string ipPath = Path.Combine(dir, "ip.txt");
        string userPath = Path.Combine(dir, "user.txt");

        if (!File.Exists(ipPath) || !File.Exists(userPath))
            continue;

        string? keyPath = FindPrivateKey(dir);
        if (string.IsNullOrEmpty(keyPath))
            continue;

        string ip = SafeReadFirstLine(ipPath);
        string user = SafeReadFirstLine(userPath);

        if (string.IsNullOrWhiteSpace(ip) || string.IsNullOrWhiteSpace(user))
            continue;

        results.Add(new VpsEntry(Path.GetFileName(dir), dir, ip, user, keyPath));
    }

    return results;
}

static string? FindPrivateKey(string dir)
{
    try
    {
        foreach (string file in Directory.EnumerateFiles(dir))
        {
            string ext = Path.GetExtension(file);
            string name = Path.GetFileName(file);

            if (name.EndsWith(".pub", StringComparison.OrdinalIgnoreCase))
                continue;

            if (string.IsNullOrEmpty(ext) || ext.Equals(".pem", StringComparison.OrdinalIgnoreCase))
                return file;
        }
    }
    catch
    {
        return null;
    }

    return null;
}

static string SafeReadFirstLine(string path)
{
    try
    {
        using StreamReader reader = new(path);
        return reader.ReadLine()?.Trim() ?? string.Empty;
    }
    catch
    {
        return string.Empty;
    }
}

static void ConnectSsh(VpsEntry entry)
{
    Console.WriteLine($"正在连接: {entry.User}@{entry.Ip}  key={entry.KeyPath}");

    ProcessStartInfo psi = new()
    {
        FileName = "ssh",
        Arguments = $"-i \"{entry.KeyPath}\" {entry.User}@{entry.Ip}",
        UseShellExecute = false
    };

    try
    {
        using Process? proc = Process.Start(psi);
        if (proc == null)
        {
            Console.WriteLine("启动ssh失败。");
            return;
        }
        proc.WaitForExit();
    }
    catch (Exception ex)
    {
        Console.WriteLine($"启动ssh失败: {ex.Message}");
    }
}

record VpsEntry(string Name, string Dir, string Ip, string User, string KeyPath);
