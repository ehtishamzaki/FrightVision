namespace Frightvision.InitialiseApp
{
    internal class Program
    {
        private static void Main(string[] args)
        {
            Console.WriteLine("Frightvision Initialisation App");
            Console.WriteLine($"Called with args: {string.Join(", ", args)}");

            if (args.Contains("db"))
            {
                Console.WriteLine("Initialising Database");

                try
                {
                    Database.Init();
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Database Init failed: {ex}");
                }
                
            }

            if (args.Contains("deskey"))
            {
                Console.WriteLine("Initialising License Credentials");

                try
                {
                    License.Init();
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"License Init failed: {ex}");
                }
            }

            Console.WriteLine("System Initialisation Finished\r\n");

            Console.ReadKey();
        }
    }
}