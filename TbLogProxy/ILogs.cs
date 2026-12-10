namespace Chiimiko.Thunderbolt.PnP.LogProxy;

public interface ILogs
{
    public static void IOutput(string message, string OutType, params string[]? Type)
    {
        const ConsoleColor color = ConsoleColor.DarkYellow;
        Console.ForegroundColor = color;

        Console.Write(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss:ff") + " ");
        Console.ForegroundColor = OutType switch
        {
            "Warning" => ConsoleColor.Yellow,
            "Error" => ConsoleColor.Red,
            _ => color
        };
        if (Type is not null && Type.Length > 0)
        {
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.Write($"{Type[0]} ");

            if (Type.Length > 1 && Type[1] is not null)
            {
                Console.ForegroundColor = ConsoleColor.Green;
                Console.Write($"{Type[1]} ");
            }

            if (Type.Length > 2 && Type[2] is not null)
            {
                Console.ForegroundColor = ConsoleColor.DarkMagenta;
                Console.Write($"{Type[2]} ");
            }

            Console.ForegroundColor = color;
        }

        Console.Write($": {message}\r\n");
    }

    public static void Info(string message, params string[]? Type)
        => IOutput(message, "Info", Type);

    public static void Warning(string message, params string[]? Type)
        => IOutput(message, "Warning", Type);

    public static void Error(string message, params string[]? Type)
        => IOutput(message, "Error", Type);
}