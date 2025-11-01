using System.Collections.Concurrent;
using System.CommandLine;
using System.Linq.Expressions;
using System.Runtime.Serialization;
using System.Xml.Linq;


string[] allLanguages = { "c", "c#", "c++", "java", "javascript", "word", "txt" };
string[] allExtensions = { ".c", ".cs", ".cpp", ".java", ".js", ".docx", ".txt" };

List<string> allFiles = Directory.GetFiles(Directory.GetCurrentDirectory(), "", SearchOption.AllDirectories).Where(file => !file.Contains("bin") && !file.Contains("Debug")).ToList();

//options
var outputOption = new Option<FileInfo>("--output", "file path and name");
var languageOption = new Option<String>("--language", "code language to be bundled");
var noteOption = new Option<bool>("--note", "add name and route of the source file");
var sortOption = new Option<string>("--sort", "sort the file alphabeticaly or by type");
var removeEmptyLinesOption = new Option<bool>("--remove-empty-lines", "remove empty lines");
var authorOption = new Option<string>("--author", "add the author name to the file");

//aliases
outputOption.AddAlias("-o");
languageOption.AddAlias("-l");
noteOption.AddAlias("-n");
sortOption.AddAlias("-s");
removeEmptyLinesOption.AddAlias("-r");
authorOption.AddAlias("-a");

//required fields
outputOption.IsRequired = true;
languageOption.IsRequired = true;
noteOption.IsRequired = false;
sortOption.IsRequired = false;
removeEmptyLinesOption.IsRequired = false;
authorOption.IsRequired = false;

//default values
noteOption.SetDefaultValue(false);
sortOption.SetDefaultValue("ABC");
removeEmptyLinesOption.SetDefaultValue(false);

//command
var bundleCommand = new Command("bundle", "Bundle code files to single file");
var createRspCommand = new Command("create-rsp", "Create response file for bundle command");

//add options to the bundle command
bundleCommand.AddOption(outputOption);
bundleCommand.AddOption(languageOption);
bundleCommand.AddOption(noteOption);
bundleCommand.AddOption(sortOption);
bundleCommand.AddOption(authorOption);
bundleCommand.AddOption(removeEmptyLinesOption);

createRspCommand.SetHandler(() =>
{
    string output, language, sort, author, note, remove;
    using StreamWriter sw = new StreamWriter("RspFile.txt");

    sw.Write("bundle ");

    Console.Write("Enter name for the new file: ");
    output = Console.ReadLine()?.Trim();

    while (string.IsNullOrWhiteSpace(output))
    {
        Console.Write("This field is required! Enter name for the new file: ");
        output = Console.ReadLine()?.Trim();
    }
    Console.Write("Enter the languages to include in the bundled file (or 'all' for all languages): ");
    language = Console.ReadLine()?.Trim();
    while (string.IsNullOrWhiteSpace(language))
    {
        Console.Write("This field is required! Enter the languages to include in the bundled file: ");
        language = Console.ReadLine()?.Trim();
    }
    if (language.Equals("all", StringComparison.OrdinalIgnoreCase))
        language = string.Join(" ", allLanguages);

    Console.Write("Which sort do you want? Alphabetically or by Type? Write ABC or Type (press enter to skip): ");
    sort = Console.ReadLine()?.Trim();

    Console.Write("Enter the name of the author (press enter to skip): ");
    author = Console.ReadLine()?.Trim();

    Console.Write("Do you want to write the file's source as comment? (y/n, press enter to skip): ");
    note = Console.ReadLine()?.Trim();

    Console.Write("Remove empty lines? (y/n, press enter to skip): ");
    remove = Console.ReadLine()?.Trim();

    sw.Write("-o " + output + " ");
    sw.Write("-l \"" + language + "\" ");

    if (!string.IsNullOrWhiteSpace(sort))
        sw.Write("-s " + sort + " ");

    if (!string.IsNullOrWhiteSpace(author))
        sw.Write("-a " + author + " ");  
    
    if (!string.IsNullOrWhiteSpace(note) &&
        (note.Equals("y", StringComparison.OrdinalIgnoreCase) || note.Equals("yes", StringComparison.OrdinalIgnoreCase))) sw.Write("-n ");                    

    if (!string.IsNullOrWhiteSpace(remove) && (remove.Equals("y", StringComparison.OrdinalIgnoreCase) || remove.Equals("yes", StringComparison.OrdinalIgnoreCase)))
        sw.Write("-r ");

    sw.WriteLine(); 
    Console.WriteLine("RspFile.txt created successfully!");
});

bundleCommand.SetHandler((output, language, note, sort, removeEmptyLines, author) =>
{
    string[] languagesToCopy = GetLanguages(language, allExtensions, allLanguages);
    List<string> filesToCopy = allFiles.Where(file => languagesToCopy.Contains(Path.GetExtension(file))).ToList();
    if (!sort.Equals("ABC") && !sort.Equals("Type"))
    {
        sort = "ABC";
        Console.WriteLine("you entered invalid input for --sort(-s)");
        Console.WriteLine("the file will be ordered by alphabetic order");
    }
    Sort(filesToCopy, sort);
    try
    {
        StreamWriter sw = new StreamWriter(output.FullName);
        if (author != null)
            sw.WriteLine("//author:" + author);
        string folderPath = Directory.GetCurrentDirectory();
        if (note)
            sw.WriteLine("//folder name:" + Path.GetFileName(folderPath) + "\n//folder path:" + folderPath);
        for (int i = 0; i < filesToCopy.Count; i++)
        {
            StreamReader sr = new StreamReader(filesToCopy[i]);
            sw.WriteLine("========" + Path.GetFileName(filesToCopy[i]) + "=========");
            while (!sr.EndOfStream)
            {
                string line = sr.ReadLine();
                if (line.Length > 0 && removeEmptyLines || !removeEmptyLines)
                    sw.WriteLine(line);
            }
            sr.Close();
        }
        sw.Close();
    }
    catch (DirectoryNotFoundException ex)
    {
        Console.WriteLine("error! path is invalid");
    }
    catch (IOException)
    {
        Console.WriteLine("==========io exception=============");
    }
}, outputOption, languageOption, noteOption, sortOption, removeEmptyLinesOption, authorOption);
var rootCommand = new RootCommand("Root command for bundler CLI");
rootCommand.AddCommand(createRspCommand);
rootCommand.AddCommand(bundleCommand);
rootCommand.InvokeAsync(args);
static string[] GetLanguages(string language, string[] allExtensions, string[] allLanguages)
{
    if (language.Equals("all"))
        return allExtensions;
    string[] languages = language.Split(" ");
    for (int i = 0; i < languages.Length; i++)
    {
        for (int j = 0; j < allLanguages.Length; j++)
        {
            if (allLanguages[j].Equals(languages[i]))
            {
                languages[i] = allExtensions[j];
                break;
            }
        }
    }
    return languages;
}
static void Sort(List<string> allFiles, string sortType)
{
    for (int i = 0; i < allFiles.Count; i++)
    {
        for (int j = 0; j < allFiles.Count - i - 1; j++)
        {
            if (sortType.Equals("ABC") && Path.GetFileName(allFiles[j]).CompareTo(Path.GetFileName(allFiles[j + 1])) > 0
                || sortType.Equals("Type") && Path.GetExtension(allFiles[j]).CompareTo(Path.GetExtension(allFiles[j + 1])) > 0)
            {
                string temp = allFiles[j];
                allFiles[j] = allFiles[j + 1];
                allFiles[j + 1] = temp;
            }
        }
    }
}


