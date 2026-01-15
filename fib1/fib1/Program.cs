using System;
using System.CommandLine;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;

// ------------------- 1. הגדרת אפשרויות לפקודת bundle -------------------
var bundleOption = new Option<FileInfo>("--output", "File path and name");
bundleOption.AddAlias("-o");

var bundleLanguages = new Option<List<string>>(
    name: "--language",
    description: "List of programming languages to include")
{
    IsRequired = true
};
bundleLanguages.AddAlias("-l");

var bundleNote = new Option<string>("--note", "Add code source as note");
bundleNote.AddAlias("-n");

var bundleRemove = new Option<string>("--remove-empty-lines", "Remove empty lines");
bundleRemove.AddAlias("-rl");

var bundleAuthor = new Option<string>("--author", "Name of the author");
bundleAuthor.AddAlias("-au");

// ------------------- 2. פקודת bundle -------------------
var bundleCommand = new Command("bundle", "Bundle code files to a single file");

bundleCommand.AddOption(bundleOption);
bundleCommand.AddOption(bundleLanguages);
bundleCommand.AddOption(bundleNote);
bundleCommand.AddOption(bundleRemove);
bundleCommand.AddOption(bundleAuthor);

bundleCommand.SetHandler(async (FileInfo output, List<string> languages, string note, string remove, string author) =>
{
    try
    {
        // 1️⃣ תיקיה נוכחית
        string currentDir = Directory.GetCurrentDirectory();

        // 2️⃣ כל הקבצים בתיקייה ובתתי-תיקיות (ללא bin/debug)
        var allFiles = Directory.GetFiles(currentDir, "*.*", SearchOption.AllDirectories)
            .Where(f =>
                !f.Contains("\\bin\\", StringComparison.OrdinalIgnoreCase) &&
                !f.Contains("\\debug\\", StringComparison.OrdinalIgnoreCase))
            .ToArray();

        // 3️⃣ סינון לפי שפות
        string[] validExtensions = { ".cs", ".cpp", ".c", ".java", ".js", ".ts", ".py", ".html", ".css" };
        var filteredFiles = languages.Contains("all", StringComparer.OrdinalIgnoreCase)
            ? allFiles
            : allFiles.Where(f =>
                languages.Contains(Path.GetExtension(f).TrimStart('.'), StringComparer.OrdinalIgnoreCase))
              .ToArray();

        if (filteredFiles.Length == 0)
        {
            Console.WriteLine("⚠️ לא נמצאו קבצים תואמים לשפות שצוינו.");
            return;
        }

        // 4️⃣ כתיבה לקובץ ה־bundle
        using var writer = new StreamWriter(output.FullName, false);

        // כותרת עם שם המחבר
        if (!string.IsNullOrWhiteSpace(author))
        {
            await writer.WriteLineAsync($"// Bundle created by: {author}");
            await writer.WriteLineAsync($"// Date: {DateTime.Now}");
            await writer.WriteLineAsync(new string('-', 50));
        }

        // 5️⃣ מעבר על כל קובץ
        foreach (var file in filteredFiles.OrderBy(f => f))
        {
            var relativePath = Path.GetRelativePath(currentDir, file);

            if (!string.IsNullOrWhiteSpace(note))
                await writer.WriteLineAsync($"// Source: {relativePath}");

            var lines = await File.ReadAllLinesAsync(file);

            // הסרת שורות ריקות אם המשתמש ביקש
            if (!string.IsNullOrWhiteSpace(remove))
                lines = lines.Where(l => !string.IsNullOrWhiteSpace(l)).ToArray();

            foreach (var line in lines)
                await writer.WriteLineAsync(line);

            await writer.WriteLineAsync(Environment.NewLine + new string('/', 50));
            await writer.WriteLineAsync(); // רווח בין קבצים
        }

        Console.WriteLine($"✅ נוצר קובץ bundle בהצלחה: {output.FullName}");
    }
    catch (DirectoryNotFoundException)
    {
        Console.WriteLine("❌ הנתיב שצוין אינו קיים.");
    }
    catch (UnauthorizedAccessException)
    {
        Console.WriteLine("❌ אין הרשאה לשמור את הקובץ בנתיב זה.");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"❌ שגיאה כללית: {ex.Message}");
    }
}, bundleOption, bundleLanguages, bundleNote, bundleRemove, bundleAuthor);

// ------------------- 3. פקודת create-rsp -------------------
var createRspCommand = new Command("create-rsp", "Create a response file for the bundle command");

createRspCommand.SetHandler(() =>
{
    try
    {
        Console.WriteLine("📦 Creating a Response File for the bundle command");
        Console.WriteLine("------------------------------------------");

        // User prompts
        Console.Write("Which languages to include (e.g., all or cs,js,html): ");
        string languages = Console.ReadLine()?.Trim() ?? "all";

        Console.Write("Output file name (e.g., bundle.txt): ");
        string output = Console.ReadLine()?.Trim() ?? "bundle.txt";

        Console.Write("Include source file notes? (y/n): ");
        string note = Console.ReadLine()?.Trim().ToLower() == "y" ? "--note \"true\"" : "";

        Console.Write("Remove empty lines? (y/n): ");
        string remove = Console.ReadLine()?.Trim().ToLower() == "y" ? "--remove-empty-lines \"true\"" : "";

        Console.Write("Author name: ");
        string author = Console.ReadLine()?.Trim();
        string authorOption = !string.IsNullOrWhiteSpace(author) ? $"--author \"{author}\"" : "";

        // Construct the full command
        string fullCommand = $"bundle -l {languages} -o \"{output}\" {note} {remove} {authorOption}".Trim();

        // Response file name
        string rspFile = "bundle.rsp";
        File.WriteAllText(rspFile, fullCommand);

        Console.WriteLine($"\n✅ Response file created successfully: {rspFile}");
        Console.WriteLine($"To run the command, use:\n fib1 @{rspFile}");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"❌ Error creating the response file: {ex.Message}");
    }
});

// ------------------- 4. Root Command -------------------
var rootCommand = new RootCommand("Root command for File Bundler CLI");
rootCommand.AddCommand(bundleCommand);
rootCommand.AddCommand(createRspCommand);

// ------------------- 5. הפעלת ה־CLI -------------------
await rootCommand.InvokeAsync(args);
