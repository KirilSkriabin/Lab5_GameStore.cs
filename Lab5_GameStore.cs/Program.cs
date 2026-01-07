using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Security.Cryptography;
using System.Collections.Generic;

namespace ComputerGamesStore
{
    class Program
    {
        const string GamesFile = "games.csv";
        const string UsersFile = "users.csv";

        static void Main()
        {
            Console.OutputEncoding = Encoding.UTF8;
            EnsureFiles();

            if (!AuthMenu())
                return;

            MainMenu();
        }

        // ================= FILE INIT =================
        static void EnsureFiles()
        {
            if (!File.Exists(GamesFile))
                File.WriteAllText(GamesFile, "Id,Name,Genre,Price,Quantity\n");

            if (!File.Exists(UsersFile))
                File.WriteAllText(UsersFile, "Id,Email,PasswordHash\n");
        }

        // ================= AUTH =================
        static bool AuthMenu()
        {
            while (true)
            {
                Console.Clear();
                Console.WriteLine("1. Вхід");
                Console.WriteLine("2. Реєстрація");
                Console.WriteLine("0. Вихід");
                Console.Write("Вибір: ");

                switch (Console.ReadLine())
                {
                    case "1": return Login();
                    case "2": Register(); break;
                    case "0": return false;
                }
            }
        }

        static bool Login()
        {
            Console.Write("Email: ");
            string email = Console.ReadLine();
            Console.Write("Пароль: ");
            string pass = ReadPassword();
            string hash = Hash(pass);

            foreach (var line in File.ReadAllLines(UsersFile).Skip(1))
            {
                var p = line.Split(',');
                if (p.Length != 3) continue;
                if (p[1] == email && p[2] == hash)
                    return true;
            }

            Console.WriteLine("❌ Невірні дані");
            Console.ReadKey();
            return false;
        }

        static void Register()
        {
            Console.Write("Email: ");
            string email = Console.ReadLine();

            if (File.ReadAllLines(UsersFile).Any(l => l.Split(',').Length == 3 && l.Split(',')[1] == email))
            {
                Console.WriteLine("❌ Email вже існує");
                Console.ReadKey();
                return;
            }

            Console.Write("Пароль: ");
            string pass = ReadPassword();
            int id = GenerateId(UsersFile);

            File.AppendAllText(UsersFile, $"{id},{email},{Hash(pass)}\n");
            Console.WriteLine("✅ Реєстрація успішна");
            Console.ReadKey();
        }

        // ================= MAIN MENU =================
        static void MainMenu()
        {
            while (true)
            {
                Console.Clear();
                Console.WriteLine("1. Додати гру");
                Console.WriteLine("2. Показати ігри");
                Console.WriteLine("3. Видалити гру");
                Console.WriteLine("4. Статистика");
                Console.WriteLine("5. Купити ігри (кошик з рандомною знижкою)");
                Console.WriteLine("6. Редагувати гру");
                Console.WriteLine("0. Вихід");
                Console.Write("Вибір: ");

                switch (Console.ReadLine())
                {
                    case "1": AddGame(); break;
                    case "2": ShowGames(); break;
                    case "3": DeleteGame(); break;
                    case "4": Stats(); break;
                    case "5": BuyGames(); break;
                    case "6": EditGame(); break;
                    case "0": return;
                }
            }
        }

        // ================= GAMES =================
        static void AddGame()
        {
            Console.Write("Назва: ");
            string name = Console.ReadLine();
            Console.Write("Жанр: ");
            string genre = Console.ReadLine();
            Console.Write("Ціна: ");
            if (!double.TryParse(Console.ReadLine(), out double price)) return;
            Console.Write("Кількість: ");
            if (!int.TryParse(Console.ReadLine(), out int qty)) return;

            int id = GenerateId(GamesFile);
            File.AppendAllText(GamesFile, $"{id},{name},{genre},{price},{qty}\n");
        }

        static void ShowGames()
        {
            Console.Clear();

            // Шапка таблиці
            Console.WriteLine("ID | Назва                | Жанр       | Ціна   | Кількість");
            Console.WriteLine(new string('-', 55));

            // Дані ігор
            foreach (var line in File.ReadAllLines(GamesFile).Skip(1))
            {
                var p = line.Split(',');
                if (p.Length != 5) continue;
                Console.WriteLine($"{p[0],2} | {p[1],-20} | {p[2],-10} | {p[3],6} | {p[4],8}");
            }

            Console.ReadKey();
        }

        static void DeleteGame()
        {
            Console.Write("ID: ");
            if (!int.TryParse(Console.ReadLine(), out int id)) return;

            var lines = File.ReadAllLines(GamesFile)
                .Where(l => !(l.StartsWith(id + ",")))
                .ToArray();

            File.WriteAllLines(GamesFile, lines);
        }

        static void Stats()
        {
            var data = File.ReadAllLines(GamesFile).Skip(1)
                .Select(l => l.Split(','))
                .Where(p => p.Length == 5 && double.TryParse(p[3], out _) && int.TryParse(p[4], out _))
                .ToList();

            if (data.Count == 0) return;

            double min = data.Min(p => double.Parse(p[3]));
            double max = data.Max(p => double.Parse(p[3]));
            double avg = data.Average(p => double.Parse(p[3]));
            double sum = data.Sum(p => double.Parse(p[3]) * int.Parse(p[4]));

            Console.WriteLine($"Мінімальна вартість: {min}");
            Console.WriteLine($"Максимальна вартість: {max}");
            Console.WriteLine($"Середня вартість: {avg}");
            Console.WriteLine($"Сума на складі: {sum}");
            Console.ReadKey();
        }

        // ================= Кошик з рандомною знижкою =================
        static void BuyGames()
        {
            Console.Clear();
            Console.WriteLine("=== КУПІВЛЯ ІГОР ===");

            var gamesList = File.ReadAllLines(GamesFile).Skip(1)
                .Select(l => l.Split(','))
                .Where(p => p.Length == 5)
                .Select(p => new { Id = int.Parse(p[0]), Name = p[1], Price = double.Parse(p[3]), Quantity = int.Parse(p[4]) })
                .ToList();

            if (gamesList.Count == 0)
            {
                Console.WriteLine("Магазин порожній. Додайте ігри через меню.");
                Console.ReadKey();
                return;
            }

            Dictionary<int, int> cart = new Dictionary<int, int>();

            while (true)
            {
                Console.Write("Введіть ID гри для покупки (0 - завершити): ");
                if (!int.TryParse(Console.ReadLine(), out int id))
                {
                    Console.WriteLine("Невірний ID. Спробуйте ще раз.");
                    continue;
                }
                if (id == 0) break;

                var game = gamesList.FirstOrDefault(g => g.Id == id);
                if (game == null)
                {
                    Console.WriteLine("Гра з таким ID не знайдена.");
                    continue;
                }

                Console.Write($"Вкажіть кількість для '{game.Name}': ");
                if (!int.TryParse(Console.ReadLine(), out int qty) || qty <= 0)
                {
                    Console.WriteLine("Невірна кількість. Пропускаємо.");
                    continue;
                }

                if (qty > game.Quantity)
                {
                    Console.WriteLine($"На складі лише {game.Quantity} шт. Придбати можна менше.");
                    continue;
                }

                if (cart.ContainsKey(id))
                    cart[id] += qty;
                else
                    cart[id] = qty;

                Console.WriteLine("Додано до кошика.");
            }

            if (cart.Count == 0)
            {
                Console.WriteLine("Кошик порожній.");
                Console.ReadKey();
                return;
            }

            double total = 0;
            Console.WriteLine("\n=== Вміст кошика ===");
            foreach (var kvp in cart)
            {
                var g = gamesList.First(x => x.Id == kvp.Key);
                int q = kvp.Value;
                double line = g.Price * q;
                Console.WriteLine($"{g.Name} x{q} = {line:F2} грн");
                total += line;
            }

            double discountPercent = 0;

            // якщо куплено 3 або більше різних ігор, даємо рандомну знижку 5-25%
            if (cart.Count >= 3)
            {
                discountPercent = new Random().Next(5, 26);
                double discountAmount = Math.Round(total * discountPercent / 100.0, 2);
                total = Math.Round(total - discountAmount, 2);
                Console.WriteLine($"\n🎉 Ви отримали знижку {discountPercent}% (-{discountAmount:F2} грн)!");
            }

            Console.WriteLine($"\nЗагальна сума до сплати: {total:F2} грн");
            Console.WriteLine("Дякуємо за покупку!");
            Console.ReadKey();
        }

        // ================= Редагування гри =================
        static void EditGame()
        {
            Console.Clear();
            Console.WriteLine("=== Редагування гри ===");
            ShowGames();

            Console.Write("\nВведіть ID гри, яку хочете редагувати: ");
            if (!int.TryParse(Console.ReadLine(), out int id))
            {
                Console.WriteLine("Невірний ID");
                Console.ReadKey();
                return;
            }

            var lines = File.ReadAllLines(GamesFile).ToList();
            int index = lines.FindIndex(l => l.StartsWith(id + ","));
            if (index == -1)
            {
                Console.WriteLine("Гра з таким ID не знайдена");
                Console.ReadKey();
                return;
            }

            var parts = lines[index].Split(',');
            if (parts.Length != 5)
            {
                Console.WriteLine("Некоректний рядок у файлі");
                Console.ReadKey();
                return;
            }

            string oldName = parts[1];
            string oldGenre = parts[2];
            string oldPrice = parts[3];
            string oldQty = parts[4];

            Console.WriteLine("Залиште поле порожнім, якщо не хочете його змінювати.");

            Console.Write($"Назва [{oldName}]: ");
            string name = Console.ReadLine();
            if (string.IsNullOrWhiteSpace(name)) name = oldName;

            Console.Write($"Жанр [{oldGenre}]: ");
            string genre = Console.ReadLine();
            if (string.IsNullOrWhiteSpace(genre)) genre = oldGenre;

            Console.Write($"Ціна [{oldPrice}]: ");
            string priceInput = Console.ReadLine();
            double price;
            if (string.IsNullOrWhiteSpace(priceInput)) price = double.Parse(oldPrice);
            else if (!double.TryParse(priceInput, out price))
            {
                Console.WriteLine("Невірна ціна. Використовується стара.");
                price = double.Parse(oldPrice);
            }

            Console.Write($"Кількість [{oldQty}]: ");
            string qtyInput = Console.ReadLine();
            int qty;
            if (string.IsNullOrWhiteSpace(qtyInput)) qty = int.Parse(oldQty);
            else if (!int.TryParse(qtyInput, out qty))
            {
                Console.WriteLine("Невірна кількість. Використовується стара.");
                qty = int.Parse(oldQty);
            }

            // Оновлюємо рядок
            lines[index] = $"{id},{name},{genre},{price},{qty}";
            File.WriteAllLines(GamesFile, lines);

            Console.WriteLine("Гру успішно відредаговано!");
            Console.ReadKey();
        }

        // ================= HELPERS =================
        static int GenerateId(string path)
        {
            int max = 0;
            foreach (var line in File.ReadAllLines(path).Skip(1))
            {
                var p = line.Split(',');
                if (p.Length > 0 && int.TryParse(p[0], out int id))
                    if (id > max) max = id;
            }
            return max + 1;
        }

        static string Hash(string s)
        {
            using (var sha = SHA256.Create())
            {
                return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(s))).Replace("-", "").ToLower();
            }
        }

        static string ReadPassword()
        {
            string p = "";
            ConsoleKeyInfo k;
            while ((k = Console.ReadKey(true)).Key != ConsoleKey.Enter)
            {
                if (k.Key == ConsoleKey.Backspace && p.Length > 0)
                {
                    p = p.Substring(0, p.Length - 1);
                    Console.Write("\b \b");
                }
                else if (!char.IsControl(k.KeyChar))
                {
                    p += k.KeyChar;
                    Console.Write("*");
                }
            }
            Console.WriteLine();
            return p;
        }
    }
}
