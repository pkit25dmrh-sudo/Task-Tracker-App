namespace TaskTracker.App.UI
{
    /// <summary>
    /// Centralises all colour-coded console output so colour usage is
    /// consistent everywhere instead of scattered Console.ForegroundColor
    /// calls across the UI. Note: the built-in ConsoleColor enum has no
    /// literal "Pink" entry - Magenta is the closest available colour and
    /// is what's used for errors here.
    /// </summary>
    public static class ConsoleUI
    {
        public static void WriteError(string message)
        {
            Console.ForegroundColor = ConsoleColor.Magenta;
            Console.WriteLine(message);
            Console.ResetColor();
        }

        public static void WriteSuccess(string message)
        {
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine(message);
            Console.ResetColor();
        }

        public static void WriteWarning(string message)
        {
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine(message);
            Console.ResetColor();
        }

        public static void WriteInfo(string message)
        {
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine(message);
            Console.ResetColor();
        }

        public static void WriteOverdue(string message)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine(message);
            Console.ResetColor();
        }

        /// <summary>Used for page titles and section dividers instead of the default white.</summary>
        public static void WriteHeading(string message)
        {
            Console.ForegroundColor = ConsoleColor.DarkCyan;
            Console.WriteLine(message);
            Console.ResetColor();
        }

        /// <summary>Reads a password character-by-character, masking input with '*'. Shared by LoginScreen and ConsoleMenu (e.g. when Admin sets a new team member's password).</summary>
        public static string ReadMaskedPassword(string prompt)
        {
            Console.Write(prompt);
            var password = new System.Text.StringBuilder();
            ConsoleKeyInfo key;

            do
            {
                key = Console.ReadKey(intercept: true);

                if (key.Key == ConsoleKey.Backspace && password.Length > 0)
                {
                    password.Length--;
                    Console.Write("\b \b");
                }
                else if (!char.IsControl(key.KeyChar))
                {
                    password.Append(key.KeyChar);
                    Console.Write("*");
                }
            }
            while (key.Key != ConsoleKey.Enter);

            Console.WriteLine();
            return password.ToString();
        }
    }
}
