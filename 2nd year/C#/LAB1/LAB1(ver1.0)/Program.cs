using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
// разница декодирования и кодирования -> отличие str(3ABC) и search(2ABC)  - и не будет работать тк коэффиценты разные
namespace LAB1;

public struct GeneticData
{
    public string Protein;
    public string Organism;
    public string AminoAcids;

    public GeneticData(string protein, string organism, string aminoAcids)
    {
        Protein = protein;
        Organism = organism;
        AminoAcids = aminoAcids;
    }
}

// решение const
public static class GeneticsConstants
{
    public const string aminoOrder = "ACDEFGHIKLMNPQRSTVWY";
};

// решение файловой системы
public class FileConfig
{
    public string SequencesFile { get; }
    public string CommandsFile { get; }
    public string OutputFile { get; }

    private FileConfig(string sequences, string commands, string output)
    {
        SequencesFile = sequences;
        CommandsFile = commands;
        OutputFile = output;
    }

    
    public static FileConfig Detect(string[] args)
    {
       
        if (args.Length >= 3)
            return new FileConfig(args[0], args[1], args[2]); // представление директории файла в виде коробки-аргументов 


        string dir = args.FirstOrDefault() ?? "."; // "." - условная запись бери файлы из рабочей директории проекта

        string seqFile = FindSingle(dir, "sequences*.txt");
        string cmdFile = FindSingle(dir, "commands*.txt");

        
        string outFile = Path.Combine(dir, "genedata.txt");

        return new FileConfig(seqFile, cmdFile, outFile);
    }

    private static string FindSingle(string dir, string pattern)
    {
        string file = Directory.GetFiles(dir, pattern).FirstOrDefault();

        if (file == null)
            throw new FileNotFoundException(
                $"В папке '{Path.GetFullPath(dir)}' нет файла '{pattern}'");

        return file;
    }
}

public class Program
{
    public static List<GeneticData> sequences = new List<GeneticData>();

    public static void Main(string[] args)
    {
        var config = FileConfig.Detect(args); 

        ReadSequences(config.SequencesFile);
        ExecuteCommands(config.CommandsFile, config.OutputFile);
    }

    public static void ResetSequences()
    {
        sequences.Clear();
    }

    public static void AddSequenceForTest(GeneticData data)
    {
        sequences.Add(data);
    }

    public static void ReadSequences(string path)
    {
        foreach (string line in File.ReadLines(path))
        {
            if (string.IsNullOrWhiteSpace(line)) continue;

            string[] parts = line.Split('\t');
            if (parts.Length < 3) continue;

            string protein = parts[0].Trim();
            string organism = parts[1].Trim();
            string amino = parts[2].Trim();

            amino = RLDecoding(amino);

            sequences.Add(new GeneticData(protein, organism, amino));
        }
    }

    public static void ExecuteCommands(string commandsPath, string outputPath)
    {
        using (StreamWriter sw = new StreamWriter(outputPath))
        {
            sw.WriteLine("Nikita Krupskij");
            sw.WriteLine("Genetic Searching");
            sw.WriteLine(new string('-', 74));

            int opNumber = 0;

            foreach (string line in File.ReadLines(commandsPath))
            {
                if (string.IsNullOrWhiteSpace(line)) continue;

                opNumber++;
                string[] parts = line.Split('\t');
                string op = parts[0].Trim().ToLower();

                if (op == "search")
                {
                    string query = parts[1].Trim();
                    query = RLDecoding(query);

                    sw.WriteLine($"{opNumber:D3}   search   {query} ");
                    sw.WriteLine("organism\t\t\t\tprotein");

                    bool found = false;
                    foreach (var seq in sequences)
                    {
                        if (seq.AminoAcids.Contains(query))
                        {
                            sw.WriteLine($"{seq.Organism}\t\t{seq.Protein}");
                            found = true;
                        }
                    }

                    if (!found)
                        sw.WriteLine("NOT FOUND");
                }
                else if (op == "diff")
                {
                    string p1 = parts[1].Trim();
                    string p2 = parts[2].Trim();

                    sw.WriteLine($"{opNumber:D3}   diff   {p1}   {p2} ");
                    sw.WriteLine("amino-acids difference: ");

                    GeneticData d1, d2;
                    bool f1 = TryFindProtein(p1, out d1);
                    bool f2 = TryFindProtein(p2, out d2);

                    if (!f1 || !f2)
                    {
                        List<string> missing = new List<string>();
                        if (!f1) missing.Add(p1);
                        if (!f2) missing.Add(p2);

                        sw.WriteLine("MISSING: " + string.Join(" ", missing));
                    }
                    else
                    {
                        int diff = ComputeDifference(d1.AminoAcids, d2.AminoAcids);
                        sw.WriteLine(diff);
                    }
                }
                else if (op == "mode")
                {
                    string p = parts[1].Trim();

                    sw.WriteLine($"{opNumber:D3}   mode   {p}  ");
                    sw.WriteLine("amino-acid occurs: ");

                    GeneticData d;
                    if (!TryFindProtein(p, out d))
                    {
                        sw.WriteLine("MISSING: " + p);
                    }
                    else
                    {
                        char aa;
                        int count;
                        MostFrequent(d.AminoAcids, out aa, out count);
                        sw.WriteLine($"{aa}\t\t{count}");
                    }
                }
                else
                {
                    sw.WriteLine($"{opNumber:D3}   unknown operation");
                }

                sw.WriteLine(new string('-', 74));
            }
        }
    }

    public static bool TryFindProtein(string name, out GeneticData data)
    {
        foreach (var seq in sequences)
        {
            if (seq.Protein == name)
            {
                data = seq;
                return true;
            }
        }

        data = default(GeneticData);
        return false;
    }

    public static int ComputeDifference(string s1, string s2)
    {
        int min = Math.Min(s1.Length, s2.Length);
        int diff = Math.Abs(s1.Length - s2.Length);

        for (int i = 0; i < min; i++)
        {
            if (s1[i] != s2[i]) diff++;
        }

        return diff;
    }

    public static void MostFrequent(string s, out char amino, out int count)
    {
        Dictionary<char, int> freq = new Dictionary<char, int>();

        foreach (char c in s)
        {
            if (freq.ContainsKey(c)) freq[c]++;
            else freq[c] = 1;
        }

        amino = 'A';
        count = -1;

        foreach (char c in GeneticsConstants.aminoOrder)
        {
            int cnt;
            if (freq.TryGetValue(c, out cnt))
            {
                if (cnt > count)
                {
                    count = cnt;
                    amino = c;
                }
            }
        }
    }

    public static string RLDecoding(string s)
    {
        StringBuilder sb = new StringBuilder();
        int i = 0;

        while (i < s.Length)
        {
            if (char.IsDigit(s[i]))
            {
                int num = 0;

                while (i < s.Length && char.IsDigit(s[i]))
                {
                    num = num * 10 + (s[i] - '0');
                    i++;
                }

                if (i < s.Length)
                {
                    char c = s[i];
                    sb.Append(c, num);
                    i++;
                }
                else
                {
                    sb.Append(num);
                }
            }
            else
            {
                sb.Append(s[i]);
                i++;
            }
        }

        return sb.ToString();
    }
}