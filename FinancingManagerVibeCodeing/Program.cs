using System.Text.Json;

internal static class Program
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
    private static readonly string DataFile = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "NovaPoshtaManager",
        "shipments.json");

    private static int Main()
    {
        var shipments = LoadShipments();

        while (true)
        {
            ShowBanner();
            Console.WriteLine("  1. Створити посилку");
            Console.WriteLine("  2. Переглянути всі посилки");
            Console.WriteLine("  3. Активні посилки");
            Console.WriteLine("  4. Доставлені посилки");
            Console.WriteLine("  5. Позначити доставленою");
            Console.WriteLine("  6. Видалити посилку");
            Console.WriteLine("  7. Статистика");
            Console.WriteLine("  0. Вийти");
            Console.Write("\nВаш вибір: ");

            switch (Console.ReadLine()?.Trim())
            {
                case "1":
                    CreateShipment(shipments);
                    break;
                case "2":
                    ShowShipments(shipments, "ВСІ ПОСИЛКИ", null);
                    break;
                case "3":
                    ShowShipments(shipments, "АКТИВНІ ПОСИЛКИ", ShipmentStatus.Active);
                    break;
                case "4":
                    ShowShipments(shipments, "ДОСТАВЛЕНІ ПОСИЛКИ", ShipmentStatus.Delivered);
                    break;
                case "5":
                    MarkDelivered(shipments);
                    break;
                case "6":
                    DeleteShipment(shipments);
                    break;
                case "7":
                    ShowStatistics(shipments);
                    break;
                case "0":
                    Console.WriteLine("До зустрічі!");
                    return 0;
                default:
                    Console.WriteLine("Оберіть пункт від 0 до 7.");
                    Pause();
                    break;
            }
        }
    }

    private static List<Shipment> LoadShipments()
    {
        try
        {
            if (!File.Exists(DataFile))
                return [];

            return JsonSerializer.Deserialize<List<Shipment>>(File.ReadAllText(DataFile)) ?? [];
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            Console.WriteLine($"Не вдалося завантажити дані: {ex.Message}");
            Pause();
            return [];
        }
    }

    private static bool SaveShipments(List<Shipment> shipments)
    {
        try
        {
            var directory = Path.GetDirectoryName(DataFile);
            if (string.IsNullOrWhiteSpace(directory))
                throw new InvalidOperationException("Не вдалося визначити каталог збереження.");

            Directory.CreateDirectory(directory);
            var temporaryFile = DataFile + ".tmp";
            File.WriteAllText(temporaryFile, JsonSerializer.Serialize(shipments, JsonOptions));
            File.Move(temporaryFile, DataFile, overwrite: true);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Console.WriteLine($"Помилка збереження даних: {ex.Message}");
            return false;
        }
    }

    private static void CreateShipment(List<Shipment> shipments)
    {
        ShowBanner();
        Console.WriteLine("НОВА ПОСИЛКА");

        Console.Write("Номер телефону отримувача: ");
        var phone = Console.ReadLine()?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(phone))
        {
            Invalid("Номер телефону не може бути порожнім.");
            return;
        }

        Console.Write("Місто отримання: ");
        var city = Console.ReadLine()?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(city))
        {
            Invalid("Місто не може бути порожнім.");
            return;
        }

        Console.Write("Послуга (1 — Стандартна, 2 — Експрес, 3 — Кур'єр): ");
        var service = Console.ReadLine()?.Trim() switch
        {
            "1" => "Стандартна",
            "2" => "Експрес",
            "3" => "Кур'єр",
            _ => string.Empty
        };
        if (string.IsNullOrEmpty(service))
        {
            Invalid("Оберіть послугу від 1 до 3.");
            return;
        }

        Console.Write("Коментар або опис посилки: ");
        var description = Console.ReadLine()?.Trim();

        var shipment = new Shipment
        {
            TrackingNumber = GenerateTrackingNumber(shipments),
            Phone = phone,
            City = city,
            Service = service,
            Description = string.IsNullOrWhiteSpace(description) ? "Без опису" : description,
            Status = ShipmentStatus.Active,
            CreatedAt = DateTime.Now
        };

        shipments.Add(shipment);
        if (!SaveShipments(shipments))
        {
            shipments.Remove(shipment);
        }
        else
        {
            Console.WriteLine("Посилку успішно створено!");
            Console.WriteLine($"Номер для відстеження: {shipment.TrackingNumber}");
        }
        Pause();
    }

    private static string GenerateTrackingNumber(List<Shipment> shipments)
    {
        while (true)
        {
            var number = Random.Shared.NextInt64(1_000_000_0000, 9_999_999_9999).ToString();
            if (shipments.All(item => item.TrackingNumber != number))
                return number;
        }
    }

    private static void ShowShipments(List<Shipment> shipments, string title, ShipmentStatus? status)
    {
        ShowBanner();
        Console.WriteLine(title);

        var filtered = shipments
            .Where(item => status is null || item.Status == status)
            .OrderByDescending(item => item.CreatedAt)
            .ToList();

        if (filtered.Count == 0)
        {
            Console.WriteLine("Посилок не знайдено.");
            Pause();
            return;
        }

        foreach (var shipment in filtered)
            PrintShipment(shipment);

        Console.WriteLine($"\nПоказано посилок: {filtered.Count}");
        Pause();
    }

    private static void PrintShipment(Shipment shipment)
    {
        var status = shipment.Status == ShipmentStatus.Active ? "АКТИВНА" : "ДОСТАВЛЕНА";
        Console.WriteLine("+------------------------------------------------------+");
        Console.WriteLine($"| № {shipment.TrackingNumber,-48}|");
        Console.WriteLine($"| Статус: {status,-44}|");
        Console.WriteLine($"| Послуга: {shipment.Service,-43}|");
        Console.WriteLine($"| Телефон: {shipment.Phone,-43}|");
        Console.WriteLine($"| Місто: {shipment.City,-45}|");
        Console.WriteLine($"| Опис: {shipment.Description,-46}|");
        Console.WriteLine($"| Створено: {shipment.CreatedAt:dd.MM.yyyy HH:mm,-41}|");
        Console.WriteLine("+------------------------------------------------------+");
    }

    private static void MarkDelivered(List<Shipment> shipments)
    {
        ShowBanner();
        Console.WriteLine("ПОЗНАЧИТИ ДОСТАВЛЕНОЮ");
        Console.Write("Введіть номер для відстеження: ");
        var number = Console.ReadLine()?.Trim() ?? string.Empty;
        var shipment = shipments.FirstOrDefault(item => item.TrackingNumber == number);

        if (shipment is null)
        {
            Invalid("Посилку з таким номером не знайдено.");
            return;
        }

        if (shipment.Status == ShipmentStatus.Delivered)
        {
            Invalid("Ця посилка вже доставлена.");
            return;
        }

        shipment.Status = ShipmentStatus.Delivered;
        shipment.DeliveredAt = DateTime.Now;
        if (!SaveShipments(shipments))
            shipment.Status = ShipmentStatus.Active;
        else
            Console.WriteLine("Посилку позначено доставленою.");
        Pause();
    }

    private static void DeleteShipment(List<Shipment> shipments)
    {
        ShowBanner();
        Console.WriteLine("ВИДАЛЕННЯ ПОСИЛКИ");
        Console.Write("Введіть номер для відстеження: ");
        var number = Console.ReadLine()?.Trim() ?? string.Empty;
        var shipment = shipments.FirstOrDefault(item => item.TrackingNumber == number);

        if (shipment is null)
        {
            Invalid("Посилку з таким номером не знайдено.");
            return;
        }

        Console.Write("Підтвердьте видалення (так/ні): ");
        if (!string.Equals(Console.ReadLine()?.Trim(), "так", StringComparison.OrdinalIgnoreCase))
        {
            Console.WriteLine("Видалення скасовано.");
            Pause();
            return;
        }

        shipments.Remove(shipment);
        if (!SaveShipments(shipments))
            shipments.Add(shipment);
        else
            Console.WriteLine($"Посилку {number} видалено.");
        Pause();
    }

    private static void ShowStatistics(List<Shipment> shipments)
    {
        ShowBanner();
        var active = shipments.Count(item => item.Status == ShipmentStatus.Active);
        var delivered = shipments.Count(item => item.Status == ShipmentStatus.Delivered);

        Console.WriteLine("СТАТИСТИКА ПОСИЛОК");
        Console.WriteLine("+----------------------------+");
        Console.WriteLine($"| Усього посилок: {shipments.Count,-12}|");
        Console.WriteLine($"| Активних: {active,-19}|");
        Console.WriteLine($"| Доставлених: {delivered,-16}|");
        Console.WriteLine("+----------------------------+");

        Console.WriteLine("\nЗа послугами:");
        foreach (var service in new[] { "Стандартна", "Експрес", "Кур'єр" })
        {
            var total = shipments.Count(item => item.Service == service);
            var serviceActive = shipments.Count(item => item.Service == service && item.Status == ShipmentStatus.Active);
            var serviceDelivered = shipments.Count(item => item.Service == service && item.Status == ShipmentStatus.Delivered);
            Console.WriteLine($"  {service}: усього {total}, активних {serviceActive}, доставлених {serviceDelivered}");
        }

        Pause();
    }

    private static void Invalid(string message)
    {
        Console.WriteLine(message);
        Pause();
    }

    private static void ShowBanner()
    {
        if (!Console.IsOutputRedirected)
            Console.Clear();
        Console.WriteLine("+======================================================+");
        Console.WriteLine("|                    НОВА ПОШТА                        |");
        Console.WriteLine("|              Менеджер посилок та послуг              |");
        Console.WriteLine("+======================================================+");
    }

    private static void Pause()
    {
        Console.WriteLine("\nНатисніть Enter, щоб продовжити...");
        Console.ReadLine();
    }
}

internal sealed class Shipment
{
    public string TrackingNumber { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string Service { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public ShipmentStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? DeliveredAt { get; set; }
}

internal enum ShipmentStatus
{
    Active = 1,
    Delivered = 2
}
