using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using ProgramovaciTrener.Models;

namespace ProgramovaciTrener.Data;

public static class DbSeeder
{
    public static async Task SeedIfEmptyAsync(AppDbContext db)
    {
        var existingLanguages = await db.Tasks
            .Select(t => t.Language)
            .Distinct()
            .ToListAsync();

        var toAdd = new List<ProgrammingTask>();

        if (!existingLanguages.Contains("C#"))
        {
            toAdd.Add(new ProgrammingTask
            {
                Title = "Nájsť maximum poľa",
                Description = "Načítajte N a následne N celých čísel. Vypíšte najväčšie z nich.\n\n" +
                              "Vstupné dáta:\nN — veľkosť poľa,\nN čísel.\n\nVýstupné dáta:\nMaximálny prvok.",
                Topic = "Polia",
                Difficulty = 1,
                Language = "C#",
                StarterCode =
                    "using System;\n\nclass Program\n{\n    static void Main()\n    {\n        int n = int.Parse(Console.ReadLine()!);\n        int[] a = new int[n];\n        var parts = Console.ReadLine()!.Split(' ');\n        for (int i = 0; i < n; i++) a[i] = int.Parse(parts[i]);\n\n        // TODO: nájdite a vypíšte maximum\n    }\n}\n",
                TestCases =
                {
                    new TestCase { InputData = "5\n1 4 9 2 3\n", ExpectedOutput = "9" },
                    new TestCase { InputData = "3\n-1 -5 -2\n", ExpectedOutput = "-1" },
                    new TestCase { InputData = "1\n42\n", ExpectedOutput = "42", IsHidden = true }
                }
            });

            toAdd.Add(new ProgrammingTask
            {
                Title = "Súčet čísel",
                Description = "Načítajte N a následne N celých čísel. Vypíšte ich súčet.",
                Topic = "Polia",
                Difficulty = 1,
                Language = "C#",
                StarterCode =
                    "using System;\n\nclass Program\n{\n    static void Main()\n    {\n        int n = int.Parse(Console.ReadLine()!);\n        var parts = Console.ReadLine()!.Split(' ');\n        long sum = 0;\n        // TODO: spočítajte súčet a vypíšte ho\n    }\n}\n",
                TestCases =
                {
                    new TestCase { InputData = "3\n1 2 3\n", ExpectedOutput = "6" },
                    new TestCase { InputData = "4\n-2 5 0 7\n", ExpectedOutput = "10" }
                }
            });

            toAdd.Add(new ProgrammingTask
            {
                Title = "Obrátenie reťazca",
                Description = "Načítajte reťazec zo vstupu a vypíšte ho v obrátenom poradí.",
                Topic = "Reťazce",
                Difficulty = 2,
                Language = "C#",
                StarterCode =
                    "using System;\n\nclass Program\n{\n    static void Main()\n    {\n        string s = Console.ReadLine()!;\n        // TODO: vypíšte reťazec odzadu\n    }\n}\n",
                TestCases =
                {
                    new TestCase { InputData = "ahoj\n", ExpectedOutput = "joha" },
                    new TestCase { InputData = "programovanie\n", ExpectedOutput = "einavomargorp" }
                }
            });
        }

        if (!existingLanguages.Contains("C"))
        {
            toAdd.Add(new ProgrammingTask
            {
                Title = "Nájsť maximum poľa (C)",
                Description = "Načítajte N a následne N celých čísel. Vypíšte najväčšie z nich.",
                Topic = "Polia",
                Difficulty = 1,
                Language = "C",
                StarterCode =
                    "#include <stdio.h>\n\nint main(void) {\n    int n;\n    if (scanf(\"%d\", &n) != 1) return 0;\n    int x, maxVal;\n    scanf(\"%d\", &maxVal);\n    // TODO: načítajte zvyšných n - 1 čísel a vypíšte maximum\n\n    return 0;\n}\n",
                TestCases =
                {
                    new TestCase { InputData = "5\n1 4 9 2 3\n", ExpectedOutput = "9" },
                    new TestCase { InputData = "3\n-1 -5 -2\n", ExpectedOutput = "-1" },
                    new TestCase { InputData = "1\n42\n", ExpectedOutput = "42", IsHidden = true }
                }
            });

            toAdd.Add(new ProgrammingTask
            {
                Title = "Súčet čísel (C)",
                Description = "Načítajte N a následne N celých čísel. Vypíšte ich súčet.",
                Topic = "Cykly",
                Difficulty = 1,
                Language = "C",
                StarterCode =
                    "#include <stdio.h>\n\nint main(void) {\n    int n;\n    if (scanf(\"%d\", &n) != 1) return 0;\n    long long sum = 0;\n    // TODO: načítajte N čísel a vypíšte ich súčet\n\n    return 0;\n}\n",
                TestCases =
                {
                    new TestCase { InputData = "3\n1 2 3\n", ExpectedOutput = "6" },
                    new TestCase { InputData = "4\n-2 5 0 7\n", ExpectedOutput = "10" }
                }
            });
        }

        if (!existingLanguages.Contains("C++"))
        {
            toAdd.Add(new ProgrammingTask
            {
                Title = "Nájsť maximum poľa (C++)",
                Description = "Načítajte N a následne N celých čísel. Vypíšte najväčšie z nich.",
                Topic = "Polia",
                Difficulty = 1,
                Language = "C++",
                StarterCode =
                    "#include <iostream>\n#include <vector>\n#include <algorithm>\nusing namespace std;\n\nint main() {\n    int n;\n    if (!(cin >> n)) return 0;\n    vector<int> a(n);\n    for (int i = 0; i < n; ++i) cin >> a[i];\n\n    // TODO: vypíšte maximálny prvok vektora a\n    return 0;\n}\n",
                TestCases =
                {
                    new TestCase { InputData = "5\n1 4 9 2 3\n", ExpectedOutput = "9" },
                    new TestCase { InputData = "3\n-1 -5 -2\n", ExpectedOutput = "-1" },
                    new TestCase { InputData = "1\n42\n", ExpectedOutput = "42", IsHidden = true }
                }
            });

            toAdd.Add(new ProgrammingTask
            {
                Title = "Obrátenie reťazca (C++)",
                Description = "Načítajte reťazec zo vstupu a vypíšte ho v obrátenom poradí.",
                Topic = "Reťazce",
                Difficulty = 2,
                Language = "C++",
                StarterCode =
                    "#include <iostream>\n#include <string>\n#include <algorithm>\nusing namespace std;\n\nint main() {\n    string s;\n    getline(cin, s);\n    // TODO: obráťte reťazec s a vypíšte ho\n    return 0;\n}\n",
                TestCases =
                {
                    new TestCase { InputData = "ahoj\n", ExpectedOutput = "joha" },
                    new TestCase { InputData = "programovanie\n", ExpectedOutput = "einavomargorp" }
                }
            });
        }

        if (!existingLanguages.Contains("Python"))
        {
            toAdd.Add(new ProgrammingTask
            {
                Title = "Nájsť maximum poľa (Python)",
                Description = "Načítajte N a následne N celých čísel. Vypíšte najväčšie z nich.",
                Topic = "Polia",
                Difficulty = 1,
                Language = "Python",
                StarterCode =
                    "n = int(input())\narr = list(map(int, input().split()))\n# TODO: vypíšte najväčšie číslo zo zoznamu arr\n",
                TestCases =
                {
                    new TestCase { InputData = "5\n1 4 9 2 3\n", ExpectedOutput = "9" },
                    new TestCase { InputData = "3\n-1 -5 -2\n", ExpectedOutput = "-1" },
                    new TestCase { InputData = "1\n42\n", ExpectedOutput = "42", IsHidden = true }
                }
            });

            toAdd.Add(new ProgrammingTask
            {
                Title = "Súčet čísel (Python)",
                Description = "Načítajte N a následne N celých čísel. Vypíšte ich súčet.",
                Topic = "Cykly",
                Difficulty = 1,
                Language = "Python",
                StarterCode =
                    "n = int(input())\narr = list(map(int, input().split()))\n# TODO: vypíšte súčet čísel\n",
                TestCases =
                {
                    new TestCase { InputData = "3\n1 2 3\n", ExpectedOutput = "6" },
                    new TestCase { InputData = "4\n-2 5 0 7\n", ExpectedOutput = "10" }
                }
            });

            toAdd.Add(new ProgrammingTask
            {
                Title = "Obrátenie reťazca (Python)",
                Description = "Načítajte reťazec zo vstupu a vypíšte ho v obrátenom poradí.",
                Topic = "Reťazce",
                Difficulty = 2,
                Language = "Python",
                StarterCode =
                    "s = input()\n# TODO: vypíšte reťazec odzadu\n",
                TestCases =
                {
                    new TestCase { InputData = "ahoj\n", ExpectedOutput = "joha" },
                    new TestCase { InputData = "programovanie\n", ExpectedOutput = "einavomargorp" }
                }
            });
        }

        if (toAdd.Count > 0)
        {
            db.Tasks.AddRange(toAdd);
            await db.SaveChangesAsync();
        }
    }
}
