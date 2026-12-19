using KokoroNui;
return Command.Run(args);

namespace KokoroNui
{
    public static class Command
    {
        public static int Run(string[] args)
        {
            if (args is not ["version"]) return 2;
            Console.WriteLine("KokoroNui 0.1");
            return 0;
        }
    }
}
