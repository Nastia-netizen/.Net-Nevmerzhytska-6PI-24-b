using System;
using System.Collections.Generic;

class NegativeWeightException : Exception
{
    public NegativeWeightException(string message) : base(message) { }
}

abstract class DeliveryMethod : IComparable<DeliveryMethod>
{
    private string _name = string.Empty;
    private double _ratePerKg;

    public string Name
    {
        get => _name;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException("Назва не може бути порожньою.");
            _name = value;
        }
    }

    public double RatePerKg
    {
        get => _ratePerKg;
        set
        {
            if (value < 0)
                throw new ArgumentException("Ставка за кг не може бути від'ємною.");
            _ratePerKg = value;
        }
    }

    public double ReferenceCost => CalculateCost(1);

    protected DeliveryMethod(string name, double ratePerKg)
    {
        Name = name;
        RatePerKg = ratePerKg;
    }

    protected void ValidateWeight(double weightKg)
    {
        if (weightKg < 0)
        {
            throw new NegativeWeightException("Вага посилки не може бути від'ємною.");
        }
    }

    public abstract double CalculateCost(double weightKg);

    public virtual void PrintInfo() =>
        Console.WriteLine($"- {Name}: Ставка = {RatePerKg:F2} грн/кг | Контрольна вартість (1 кг) = {ReferenceCost:F2} грн");

    public int CompareTo(DeliveryMethod? other)
    {
        if (other == null) return 1;
        return ReferenceCost.CompareTo(other.ReferenceCost);
    }
}

class StandardDelivery : DeliveryMethod
{
    public StandardDelivery(string name, double ratePerKg) : base(name, ratePerKg) { }

    public override double CalculateCost(double weightKg)
    {
        ValidateWeight(weightKg);
        return weightKg * RatePerKg;
    }
}

class ExpressDelivery : DeliveryMethod
{
    public double SpeedMultiplier { get; }
    public double Surcharge { get; }

    public ExpressDelivery(string name, double ratePerKg, double speedMultiplier, double surcharge)
        : base(name, ratePerKg)
    {
        SpeedMultiplier = speedMultiplier;
        Surcharge = surcharge;
    }

    public override double CalculateCost(double weightKg)
    {
        ValidateWeight(weightKg);
        return weightKg * RatePerKg * SpeedMultiplier + Surcharge;
    }

    public override void PrintInfo() =>
        Console.WriteLine($"- {Name} [Експрес]: Ставка = {RatePerKg:F2} грн/кг, Множник = {SpeedMultiplier}, Надбавка = {Surcharge:F2} грн | Контрольна вартість (1 кг) = {ReferenceCost:F2} грн");
}

class Program
{
    static void Main()
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        Console.InputEncoding = System.Text.Encoding.UTF8;

        List<DeliveryMethod> methods = new()
        {
            new StandardDelivery("Укрпошта Стандарт", 15.0),
            new ExpressDelivery("Нова Пошта Експрес", 25.0, 1.5, 50.0)
        };

        bool isRunning = true;

        while (isRunning)
        {
            Console.WriteLine("\n=== Довідник способів доставки ===");
            Console.WriteLine("0. Вихід");
            Console.WriteLine("1. Додати спосіб доставки");
            Console.WriteLine("2. Розрахувати вартість доставки");
            Console.WriteLine("3. Показати всі способи");
            Console.WriteLine("4. Відсортувати від найдешевшого до найдорожчого");

            int choice = ReadInt("Ваш вибір: ", 0, 4);

            isRunning = choice switch
            {
                1 => HandleAddMethod(methods),
                2 => HandleCalculateCost(methods),
                3 => HandleShowAll(methods),
                4 => HandleSort(methods),
                0 => false,
                _ => true
            };
        }

        Console.WriteLine("Роботу завершено.");
    }

    static bool HandleAddMethod(List<DeliveryMethod> methods)
    {
        Console.WriteLine("\nОберіть тип доставки:");
        Console.WriteLine("1. Стандартна (без надбавок)");
        Console.WriteLine("2. Експрес (з множником швидкості та фіксованою надбавкою)");
        int type = ReadInt("Тип: ", 1, 2);

        Console.Write("Введіть назву: ");
        string name = Console.ReadLine() ?? string.Empty;

        double rate = ReadDouble("Ставка за 1 кг (грн): ", 0);

        try
        {
            if (type == 1)
            {
                methods.Add(new StandardDelivery(name, rate));
                Console.WriteLine("Стандартну доставку додано.");
            }
            else
            {
                double multiplier = ReadDouble("Множник швидкості (наприклад, 1,5): ", 0);
                double surcharge = ReadDouble("Фіксована надбавка (грн): ", 0);
                methods.Add(new ExpressDelivery(name, rate, multiplier, surcharge));
                Console.WriteLine("Експрес-доставку додано.");
            }
        }
        catch (ArgumentException ex)
        {
            Console.WriteLine($"\nПомилка: {ex.Message} Спробуйте ще раз.");
        }

        return true;
    }

    static bool HandleCalculateCost(List<DeliveryMethod> methods)
    {
        if (methods.Count == 0)
        {
            Console.WriteLine("Довідник порожній. Додайте способи доставки.");
            return true;
        }

        Console.WriteLine("\nДоступні способи доставки:");
        for (int i = 0; i < methods.Count; i++)
        {
            Console.WriteLine($"{i + 1}. {methods[i].Name}");
        }

        int index = ReadInt("Оберіть номер способу: ", 1, methods.Count) - 1;

        double weight = ReadDouble("Введіть вагу посилки (кг): ");

        try
        {
            double cost = methods[index].CalculateCost(weight);
            Console.WriteLine($"\nВартість доставки ({weight} кг): {cost:F2} грн");
        }
        catch (NegativeWeightException ex)
        {
            Console.WriteLine($"\nПомилка розрахунку: {ex.Message}");
        }

        return true;
    }

    static bool HandleShowAll(List<DeliveryMethod> methods)
    {
        if (methods.Count == 0)
        {
            Console.WriteLine("\nНемає даних.");
            return true;
        }

        Console.WriteLine("\nДовідник способів доставки:");
        foreach (DeliveryMethod method in methods)
        {
            method.PrintInfo();
        }

        return true;
    }

    static bool HandleSort(List<DeliveryMethod> methods)
    {
        methods.Sort();
        Console.WriteLine("\nДовідник успішно відсортовано за вартістю (за 1 кг).");
        HandleShowAll(methods);
        return true;
    }

    static double ReadDouble(string prompt, double min = double.MinValue)
    {
        while (true)
        {
            Console.Write(prompt);
            string? input = Console.ReadLine();

            if (double.TryParse(input, out double value) && value >= min)
            {
                return value;
            }

            Console.WriteLine(min > double.MinValue
                ? $"Некоректне значення. Введіть число не менше {min}."
                : "Некоректне значення. Введіть число.");
        }
    }

    static int ReadInt(string prompt, int min = int.MinValue, int max = int.MaxValue)
    {
        while (true)
        {
            Console.Write(prompt);
            string? input = Console.ReadLine();

            if (int.TryParse(input, out int value) && value >= min && value <= max)
            {
                return value;
            }

            Console.WriteLine($"Некоректне значення. Введіть ціле число від {min} до {max}.");
        }
    }
}